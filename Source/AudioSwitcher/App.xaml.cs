using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Tka.AudioSwitcher;

public partial class App : Application
{
    private Mutex? mutex, installerMarker;
    private EventWaitHandle? activation;
    private CancellationTokenSource? cancel;
    private Task? activationTask;
    private Forms.NotifyIcon? tray;
    private System.Drawing.Icon? icon;
    private IAudioService? audio;
    private MainWindow? popup;
    public SettingsStore Store { get; private set; } = null!;
    protected override void OnStartup(StartupEventArgs e)
    {
        void Trace(string step) { try { if (File.Exists(Path.Combine(AppPaths.DataRoot, ".diagnostics"))) File.AppendAllText(Path.Combine(AppPaths.DataRoot, "startup-checkpoints.log"), DateTimeOffset.Now.ToString("o") + " " + step + Environment.NewLine); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } }
        Trace("Startup entered");
        base.OnStartup(e);
        DispatcherUnhandledException += (_, error) =>
        {
            error.Handled = true;
            AppLog.Error(error.Exception);
            if (popup is not null) { popup.Error(error.Exception); if (!popup.IsVisible) popup.OpenAtTray(); } else MessageBox.Show(error.Exception.Message, "tka-AudioSwitcher");
        };
        if (e.Args.Contains("--verify"))
        {
            _ = Dispatcher.InvokeAsync(async () => { var code = await Verification.Run(e.Args); Shutdown(code); });
            return;
        }
        // Update helper started by the previous version from the downloaded copy (see Updates): no tray, no mutex, no window.
        if (e.Args.Contains("--apply-update")) { Shutdown(Updates.Apply(e.Args)); return; }
        if (e.Args.Contains("--apply-setup")) { Shutdown(Updates.ApplySetup(e.Args)); return; }
        int previewIndex = Array.IndexOf(e.Args, "--preview");
        if (previewIndex >= 0)
        {
            var folder = Path.GetFullPath(e.Args[previewIndex+1]); Directory.CreateDirectory(folder);
            Store = new SettingsStore(Path.Combine(folder, "preview.json")); Store.Value.KeepOpen = true; Theme.Apply(Store.Value);
            audio = new FakeAudio(true);
            popup = new MainWindow(audio, Store, new StartupService(Path.Combine(folder, "Isolated startup"), Environment.ProcessPath)) { VerificationMode = true, ShowInTaskbar = true, Title = "AudioSwitcher · Testdaten", Left = 100, Top = 100 };
            MainWindow = popup; popup.Show(); return;
        }
        Trace("Before identity");
        var identity = "Local\\tka.AudioSwitcher." + WindowsIdentity.GetCurrent().User?.Value;
        var lifecycleIndex = Array.IndexOf(e.Args, "--verify-lifecycle");
        string? lifecycleFolder = lifecycleIndex >= 0 ? Path.GetFullPath(e.Args[lifecycleIndex + 1]) : null;
        if (lifecycleFolder is not null) identity += ".test." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(lifecycleFolder)))[..16];
        mutex = new Mutex(true, identity, out bool first);
        Trace("Mutex first=" + first);
        // Fixed name without the user SID so the x64 installer (Inno Setup AppMutex) can ask the user to close the app; it never kills it.
        if (first && lifecycleFolder is null) installerMarker = new Mutex(false, "Local\\tka.AudioSwitcher.Running");
        if (!first)
        {
            if (!e.Args.Contains("--autostart"))
                try { using var existing = EventWaitHandle.OpenExisting(identity + ".activate"); existing.Set(); } catch (WaitHandleCannotBeOpenedException) { }
            Shutdown(); return;
        }
        // Local diagnostic log in the data folder: beside the EXE (portable) or %LOCALAPPDATA%\tka-AudioSwitcher (installed, see AppPaths).
        bool tookOver = false; string? dataProblem = null;
        if (lifecycleFolder is null && AppPaths.Installed)
            try { tookOver = AppPaths.PrepareInstalledData(AppPaths.DataRoot, AppPaths.FormerPerUserInstall, AppPaths.ProgramRoot); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { dataProblem = error.Message; }
        string dataRoot = lifecycleFolder ?? AppPaths.DataRoot;
        AppLog.Initialize(Path.Combine(dataRoot, AppPaths.LogFile), Theme.Version);
        if (tookOver) AppLog.Write("Start", "Einstellungen der früheren Installation übernommen: " + AppPaths.FormerPerUserInstall);
        if (dataProblem is not null) AppLog.Write("Fehler", "Datenordner: " + dataProblem);
        AppLog.Write("Start", $"Windows {Environment.OSVersion.Version}, {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}");
        AppDomain.CurrentDomain.UnhandledException += (_, args) => { if (args.ExceptionObject is Exception error) AppLog.Error(error); };
        TaskScheduler.UnobservedTaskException += (_, args) => { AppLog.Error(args.Exception); args.SetObserved(); };
        activation = new EventWaitHandle(false, EventResetMode.AutoReset, identity + ".activate");
        Trace("Activation created");
        cancel = new CancellationTokenSource();
        activationTask = Task.Run(() =>
        {
            while (!cancel.IsCancellationRequested)
                if (activation.WaitOne(500)) Dispatcher.BeginInvoke(() => popup?.OpenAtTray());
        });
        Store = new SettingsStore(Path.Combine(dataRoot, AppPaths.SettingsFile));
        if (lifecycleFolder is not null) Store.Value.KeepOpen = true;
        Trace("Settings loaded");
        Theme.Apply(Store.Value); Loc.Current = Store.Value.Language;
        Trace("Theme applied");
        try { audio = new CoreAudio(); }
        catch (Exception error) { MessageBox.Show(error.Message, Loc.T("Audio nicht verfügbar", "Audio not available")); Shutdown(1); return; }
        popup = new MainWindow(audio, Store) { AllowUpdateChecks = lifecycleFolder is null };
        if (lifecycleFolder is null) Updates.CleanUpLater();
        Trace("Window constructed");
        MainWindow = popup;
        tray = new Forms.NotifyIcon { Text = "tka-AudioSwitcher", Visible = false };
        UpdateTray();
        Trace("Tray configured");
        tray.MouseClick += (_, args) => { if (args.Button == Forms.MouseButtons.Left) Dispatcher.BeginInvoke(() => { if (popup.IsVisible) popup.Hide(); else popup.OpenAtTray(); }); };
        tray.Visible = true;
        Trace("Tray shown");
        if (!e.Args.Contains("--autostart")) { popup.OpenAtTray(); Trace("Popup shown"); }
        else Trace("Autostart: tray only");
        if (lifecycleFolder is not null)
            _ = Dispatcher.InvokeAsync(async () => { int result = await Verification.Lifecycle(popup, lifecycleFolder, () => tray.Visible, e.Args.Contains("--autostart")); Shutdown(result); });
    }
    public void UpdateTray()
    {
        if (tray is null) return;
        var previous = icon;
        using (var stream = Theme.Resource("Assets/App-" + Store.Value.Variant + ".ico")) icon = new System.Drawing.Icon(stream);
        tray.Icon = icon;
        previous?.Dispose();
        var menu = new Forms.ContextMenuStrip();
        string language = Loc.Current = Store.Value.Language; string L(string de, string en) => Loc.T(language, de, en);
        menu.Items.Add(L("AudioSwitcher öffnen", "Open AudioSwitcher"), null, (_, _) => Dispatcher.BeginInvoke(() => popup?.OpenAtTray()));
        menu.Items.Add(L("Einstellungen", "Settings"), null, (_, _) => Dispatcher.BeginInvoke(() => { popup?.OpenAtTray(); popup?.ShowSettings(); }));
        menu.Items.Add(L("Handbuch", "Manual"), null, (_, _) => Dispatcher.BeginInvoke(() => popup?.OpenManual()));
        menu.Items.Add(L("Nach Updates suchen", "Check for updates"), null, (_, _) => Dispatcher.BeginInvoke(() => popup?.CheckForUpdatesFromTray()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(L("App beenden", "Exit app"), null, (_, _) => Dispatcher.BeginInvoke(() => Shutdown()));
        var oldMenu = tray.ContextMenuStrip; tray.ContextMenuStrip = menu; oldMenu?.Dispose();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        cancel?.Cancel();
        activation?.Set();
        activationTask?.Wait(1200);
        popup?.Stop();
        if (tray is not null) { tray.Visible = false; tray.ContextMenuStrip?.Dispose(); tray.Dispose(); }
        icon?.Dispose(); audio?.Dispose();
        activation?.Dispose(); mutex?.Dispose(); installerMarker?.Dispose();
        base.OnExit(e);
    }
}
