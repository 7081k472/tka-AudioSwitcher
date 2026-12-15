using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Tka.AudioSwitcher;

public sealed partial class MainWindow : Window
{
    private readonly IAudioService audio;
    private readonly SettingsStore store;
    private readonly DockPanel shell = new();
    private Button? logoButton;
    /// <summary>Header logo 36 (spec 1.6.8; before 48, compact 40).</summary>
    internal const double LogoSize = 36;
    /// <summary>Empty band above and below the speaker ink in the logo square (curve extremes y ≈ 16.5…239.5 of 256 in App-*.svg).</summary>
    internal const double LogoInkInset = 16.5 / 256;
    private readonly StackPanel body = new();
    private readonly TextBlock status = new() { Margin = new Thickness(12, 5, 12, 4), FontSize = 12 };
    private readonly TextBlock configWarning = new() { Margin = new Thickness(12, 5, 12, 4), FontSize = 12, Visibility = Visibility.Collapsed };
    private readonly TextBlock build = new() { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0), FontSize = 12 };
    private readonly StartupService startup;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private readonly DispatcherTimer meterTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly List<MeterBinding> meters = new();
    private readonly Dictionary<string, bool> mutedEndpoints = new();
    private sealed class MeterBinding
    {
        public required PeakMeter Meter; public required string Id;
        public DateTimeOffset RetryAfter;
    }
    private readonly Dictionary<Flow, bool> expanded = new() { [Flow.Output] = false, [Flow.Input] = false };
    private readonly List<(Slider Slider, Button Mute, TextBlock Percent, string Id, Flow Flow)> levels = new();
    private string signature = "";
    private bool updating, stopped, positionOnSize, recentExpanded;
    internal const int RecentVisibleLines = 4;
    // Settings open in their own window beside the popup (user decision 2026-12-08); changes apply live.
    private Window? settingsWindow;
    // Fresh elements for every settings window (a WPF element can only belong to one window).
    private StackPanel settingsPanel = new();
    private Grid settingsRoot = new();
    internal Window? SettingsView => settingsWindow;
    private bool persistentError;
    private readonly SwitchWatch switchWatch = new();
    private readonly MuteGuard muteGuard = new();
    // Runs independently of popup visibility (calls usually happen while only the tray icon is shown).
    private readonly DispatcherTimer guardTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly AutoPriority autoPriority = new();
    // Cheap watch every 1.5 s (Bluetooth connection flags, pending retries); the full check runs on
    // CoreAudio device notifications, on a Bluetooth flag change and otherwise every 60 s as a fallback.
    private readonly DispatcherTimer autoTimer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private readonly DispatcherTimer deviceDebounce = new() { Interval = TimeSpan.FromMilliseconds(300) };
    // Only a safety net: connects/disconnects arrive as notifications or Bluetooth flag changes.
    // A full check costs ~20 ms of COM/property-store work, so it is kept rare (measured idle load).
    public static readonly TimeSpan FullCheckInterval = TimeSpan.FromSeconds(60);
    private string? lastBluetoothState;
    private DateTimeOffset nextFullCheck, settleUntil;
    private bool lastTickFailed;
    public static readonly TimeSpan SettleWindow = TimeSpan.FromSeconds(20);
    private bool Compact => Config.Density == "compact";
    private ManualWindow? manual;
    private ChangelogWindow? changelog;
    private Window? editor;
    public bool VerificationMode { get; set; }
    /// <summary>Only the real app asks GitHub; self-tests, previews and lifecycle checks stay offline.</summary>
    public bool AllowUpdateChecks { get; set; }
    private readonly Button versionButton, updateButton;
    private readonly TextBlock updateText = new() { FontSize = 12 };
    private UpdateInfo? updateAvailable;
    private string updateState = "idle"; // idle, checking, current, available, downloading, failed
    private string updateDetail = "";
    private Settings Config => store.Value;
    public string T(string de, string en) => Loc.T(Config.Language, de, en);
    private string F(string de, string en, params object[] values) => Loc.F(Config.Language, de, en, values);
    public MainWindow(IAudioService audio, SettingsStore store, StartupService? startup = null)
    {
        this.audio = audio; this.store = store;
        this.startup = startup ?? new StartupService();
        Title = "tka-AudioSwitcher"; Width = 380; MinWidth = 320; SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false;
        Theme.Prepare(this);
        // Popup surface: 1 border-default like dialogs and menus (spec 5).
        BorderThickness = new Thickness(1); SetResourceReference(BorderBrushProperty, "border-default");
        var footer = new StackPanel(); footer.Children.Add(configWarning); footer.Children.Add(status);
        configWarning.SetResourceReference(TextBlock.ForegroundProperty, "error-text");
        AutomationProperties.SetName(configWarning, "Configuration warning");
        AutomationProperties.SetLiveSetting(configWarning, AutomationLiveSetting.Polite);
        // Build identity bottom right is the changelog button (spec 1.6.20/1.6.21, 13.1/4): UI font 12, height 24, hover grey ToolHover.
        versionButton = Button(build, T("Version und Builddatum – Versionsverlauf anzeigen", "Version and build date – view changelog"), OpenChangelog, "BuildButton");
        versionButton.ToolTip = T("Versionsverlauf anzeigen", "View changelog");
        // GitHub updates (user request 2026-12-12): "Check for updates" left of the build identity, same quiet style.
        updateButton = Button(updateText, "", () => _ = UpdateClicked(), "BuildButton");
        var versionRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 6, 6) };
        updateButton.Margin = new Thickness(0, 0, 4, 0); versionButton.Margin = new Thickness(0);
        versionRow.Children.Add(updateButton); versionRow.Children.Add(versionButton);
        footer.Children.Add(versionRow); ShowUpdateState();
        DockPanel.SetDock(footer, Dock.Bottom); shell.Children.Add(footer);
        var scroll = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxHeight = Math.Max(200, SystemParameters.WorkArea.Height - 160) };
        shell.Children.Add(scroll); Content = shell;
        build.Text = Theme.BuildId;
        status.SetResourceReference(TextBlock.ForegroundProperty, "text-muted");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { Hide(); e.Handled = true; }
            if (e.Key == Key.F5) { Refresh(true); e.Handled = true; }
            if (e.Key == Key.F1) { OpenManual(); e.Handled = true; }
        };
        Deactivated += (_, _) =>
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            { if (!IsActive && !(manual?.IsActive ?? false) && !(changelog?.IsActive ?? false) && !(editor?.IsActive ?? false) && !(settingsWindow?.IsActive ?? false) && !deviceMenuOpen && !dragging && !Config.KeepOpen && !VerificationMode) Hide(); }));
        };
        Closing += (_, e) => { if (!stopped) { e.Cancel = true; Hide(); } };
        SizeChanged += (_, _) => { if (positionOnSize && companionDepth == 0 && !VerificationMode) Position(); };
        timer.Tick += (_, _) => { if (IsVisible && companionDepth == 0 && !IsInteracting()) Refresh(); };
        meterTimer.Tick += (_, _) => RefreshMeters();
        guardTimer.Tick += (_, _) => GuardTick();
        UpdateGuard();
        autoTimer.Tick += (_, _) => AutoWatch(DateTimeOffset.UtcNow);
        deviceDebounce.Tick += (_, _) => DevicesSettled();
        audio.DevicesChanged += OnDevicesChanged;
        UpdateAutoPriority();
        IsVisibleChanged += (_, _) => { if (IsVisible && !stopped) meterTimer.Start(); else { meterTimer.Stop(); audio.ReleaseMeters(); } };
        SystemEvents.UserPreferenceChanged += SystemPreferenceChanged;
        SystemParameters.StaticPropertyChanged += AccessibilityChanged;
        ApplyScale(); ShowDevices(); timer.Start();
        if (store.LoadError is not null) Error(new InvalidOperationException(T("Einstellungen nicht geladen. Die Originaldatei bleibt unverändert.", "Settings could not be loaded. The original file remains unchanged.")));
    }
    private bool IsInteracting() => Mouse.LeftButton == MouseButtonState.Pressed || dragging || deviceMenuOpen || editor is { IsVisible: true } || levels.Any(x => x.Slider.IsKeyboardFocusWithin);
    private void SystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) => Dispatcher.BeginInvoke(() => Restyle());
    private void AccessibilityChanged(object? sender, PropertyChangedEventArgs e) => Dispatcher.BeginInvoke(() => Restyle());
    private void Restyle()
    {
        if (stopped) return;
        Theme.Apply(Config);
        // Dynamic resources update in place, preserving keyboard focus and edits.
        ApplyScale();
        (Application.Current as App)?.UpdateTray();
    }
    private void ApplyScale()
    {
        double windowsScale = 1;
        using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Accessibility"))
            if (key?.GetValue("TextScaleFactor") is int percent) windowsScale = Math.Clamp(percent / 100.0, 1, 3);
        shell.LayoutTransform = new ScaleTransform(Config.TextScale * windowsScale, Config.TextScale * windowsScale);
        Width = Math.Clamp(380 * Math.Min(Config.TextScale * windowsScale, 1.8), 320, SystemParameters.WorkArea.Width);
        settingsRoot.LayoutTransform = shell.LayoutTransform;
        if (settingsWindow is not null) settingsWindow.Width = Math.Clamp(420 * Math.Min(Config.TextScale * windowsScale, 1.8), 340, SystemParameters.WorkArea.Width);
    }
    public void Stop()
    {
        stopped = true; timer.Stop(); meterTimer.Stop(); guardTimer.Stop(); autoTimer.Stop(); deviceDebounce.Stop(); audio.ReleaseMeters();
        audio.DevicesChanged -= OnDevicesChanged;
        SystemEvents.UserPreferenceChanged -= SystemPreferenceChanged;
        SystemParameters.StaticPropertyChanged -= AccessibilityChanged;
        manual?.Close();
        changelog?.Close(); editor?.Close();
    }
    private Button Button(object content, string name, Action action, string? style = null)
    {
        var button = new Button { Content = content, ToolTip = name, Margin = new Thickness(Compact ? 0.5 : 2), VerticalContentAlignment = VerticalAlignment.Center };
        if (style is not null) button.Style = (Style)FindResource(style);
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => { try { action(); } catch (Exception error) { Error(error); } };
        return button;
    }
    /// <summary>Related icon buttons in one tinted bar: radius 8, inner padding 2, 4 between buttons, no border (spec 7.3).</summary>
    private static Border ToolGroup(string tint, params Button[] buttons)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < buttons.Length; i++) { buttons[i].Margin = new Thickness(0, 0, i < buttons.Length - 1 ? 4 : 0, 0); row.Children.Add(buttons[i]); }
        var group = new Border { Child = row, CornerRadius = new CornerRadius(8), Padding = new Thickness(2), VerticalAlignment = VerticalAlignment.Center };
        group.SetResourceReference(Border.BackgroundProperty, tint);
        return group;
    }
    private TextBlock Text(string text, double size = 14, string color = "text-primary")
    {
        var block = new TextBlock { Text = text, FontSize = size, VerticalAlignment = VerticalAlignment.Center };
        block.SetResourceReference(TextBlock.ForegroundProperty, color); return block;
    }
    private void Header()
    {
        body.Children.Clear(); levels.Clear(); meters.Clear(); mutedEndpoints.Clear(); audio.ReleaseMeters();
        // Header 48 with logo 36, logo left/bottom aligned (spec 1.6.8 6.1; compact 44); neutral in A and B with a line below.
        var header = new DockPanel { Height = Compact ? 44 : 48, LastChildFill = true };
        header.SetResourceReference(Panel.BackgroundProperty, "header-bg");
        var tools = new List<Button>();
        Button HeaderTool(string icon, string name, Action action) => Button(Theme.Icon(icon, "HeaderInk", 20), name, action, "HeaderIconButton");
        {
            // Toggle: on = accent-muted + accent-text (spec 7.2), also on the header bar.
            var pin = Config.KeepOpen
                ? Button(Theme.Icon("pin", "accent-text", 20, filled: true), T("Offenhalten ausschalten", "Stop keeping open"), () => { Config.KeepOpen = false; Save(); ShowDevices(); }, "HeaderIconButton")
                : HeaderTool("pin", T("Popup offenhalten", "Keep popup open"), () => { Config.KeepOpen = true; Save(); ShowDevices(); });
            if (Config.KeepOpen) pin.SetResourceReference(Control.BackgroundProperty, "accent-muted");
            pin.ToolTip = Config.KeepOpen ? T("Offenhalten · an\nDas Popup bleibt sichtbar, auch wenn ein anderes Fenster aktiv wird. Klicken schaltet es aus.", "Keep open · on\nThe popup stays visible when another window is active. Click to turn off.")
                                          : T("Popup offenhalten\nDas Popup schließt sonst, sobald ein anderes Fenster aktiv wird.", "Keep popup open\nOtherwise the popup closes as soon as another window is active.");
            AutomationProperties.SetItemStatus(pin, Config.KeepOpen ? T("Angeheftet", "Pinned") : T("Nicht angeheftet", "Unpinned"));
            tools.Add(pin);
            tools.Add(HeaderTool("settings", T("Einstellungen", "Settings"), ShowSettings));
            var exit = HeaderTool("power-exit", T("App vollständig beenden", "Exit app completely"), () => Application.Current.Shutdown());
            exit.ToolTip = T("App vollständig beenden\nEntfernt auch das Symbol im Infobereich. Einstellungen sind bereits gespeichert.", "Exit app completely\nAlso removes the notification-area icon. Settings are already saved.");
            tools.Add(exit);
        }
        // Tools sit low in the bar with a small gap to the header line (user decision 2026-12-08), not vertically centered.
        var actions = ToolGroup("HeaderGroup", tools.ToArray()); actions.Margin = new Thickness(0, 0, 10, 5); actions.VerticalAlignment = VerticalAlignment.Bottom;
        DockPanel.SetDock(actions, Dock.Right); header.Children.Add(actions);
        // Logo with the same visible gap to the top frame, the header line and the left frame (user decision 2026-12-08):
        // the speaker ink leaves LogoInkInset free above and below inside its square, none at the left.
        double headerHeight = Compact ? 44 : 48, inset = LogoSize * LogoInkInset, gap = (headerHeight - (LogoSize - 2 * inset)) / 2;
        var brand = new DockPanel { VerticalAlignment = VerticalAlignment.Top };
        var logo = Button(Theme.Logo(Config.Variant, LogoSize), T("Handbuch öffnen", "Open manual"), OpenManual, "LogoButton"); logo.HorizontalAlignment = HorizontalAlignment.Left; logo.VerticalAlignment = VerticalAlignment.Top;
        logo.Margin = new Thickness(gap, gap - inset, 0, gap - inset);
        logo.ToolTip = T("Handbuch öffnen · Kurzvorstellung & Anleitung (F1)", "Open manual · introduction & manual (F1)");
        logoButton = logo;
        brand.Children.Add(logo);
        header.Children.Add(brand);
        var headerFrame = new Border { Child = header, BorderThickness = new Thickness(0, 0, 0, 1), Margin = new Thickness(0, 0, 0, Compact ? 1 : 4) };
        headerFrame.SetResourceReference(Border.BorderBrushProperty, "HeaderLine");
        body.Children.Add(headerFrame);
    }
    public void ShowDevices()
    {
        ApplyScale(); Header(); ShowUpdateState(); signature = ""; Refresh(true);
        if (IsVisible && !stopped) meterTimer.Start();
    }
    public void Refresh(bool force = false)
    {
        if (stopped) return;
        try
        {
            var devices = audio.Enumerate();
            var defaults = Enum.GetValues<Flow>().ToDictionary(f => f, f => audio.Default(f, Role.Multimedia));
            var communications = Enum.GetValues<Flow>().ToDictionary(f => f, f => audio.Default(f, Role.Communications));
            string next = JsonSerializer.Serialize(new { devices, defaults, communications, Config.Favorites, Config.DeviceOrder, Config.Aliases, expanded });
            if (force || signature != next)
            {
                signature = next;
                var focusedName = Keyboard.FocusedElement is DependencyObject focus ? AutomationProperties.GetName(focus) : null;
                Header();
                foreach (var flow in Enum.GetValues<Flow>()) Section(flow, devices.Where(x => x.Flow == flow).ToList(), defaults[flow], communications[flow]);
                if (!string.IsNullOrEmpty(focusedName)) FocusByName(body, focusedName);
            }
            RefreshLevels();
            UpdateConfigWarning();
            if (switchWatch.WasOverridden(audio, DateTimeOffset.UtcNow))
                Error(new InvalidOperationException(T("Der Windows-Audiostandard wurde nach dem Wechsel erneut geändert. Bitte Geräteauswahl in Teams/anderen Apps und Windows prüfen.", "The Windows audio default changed again after switching. Check device selections in Teams/other apps and Windows.")));
            if (!persistentError) status.Text = T("Bereit · lokal auf diesem PC", "Ready · local to this PC");
        }
        catch (Exception error) { Error(error); }
    }
    private static bool FocusByName(DependencyObject parent, string name)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is UIElement element && element.Focusable && AutomationProperties.GetName(child) == name) { element.Focus(); return true; }
            if (FocusByName(child, name)) return true;
        }
        return false;
    }
    private void Section(Flow flow, List<Endpoint> devices, string? active, string? communications)
    {
        var panel = new StackPanel { Margin = new Thickness(12, Compact ? 3 : 6, 12, Compact ? 2 : 4) };
        var header = new Grid { Margin = new Thickness(0, 0, 0, Compact ? 2 : 6), MinHeight = 20 };
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = Theme.Section(flow == Flow.Output ? T("Lautsprecher", "Speakers") : T("Mikrofon", "Microphone"));
        AutomationProperties.SetName(title, flow == Flow.Output ? T("Lautsprecher", "Speakers") : T("Mikrofon", "Microphone")); header.Children.Add(title); panel.Children.Add(header);
        if (active is not null && devices.Any(d => d.Id == active))
        {
            var indicator = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            indicator.Children.Add(Text(T("Pegel", "Level"), 12, "text-muted"));
            // No separate signal caption: the meter itself dims while there is no signal.
            var meter = PeakMeter.Create(bars: false); meter.Margin = new Thickness(6, 0, 2, 0); meter.Opacity = 0.4;
            AutomationProperties.SetName(meter, flow == Flow.Input ? T("Mikrofonpegel", "Microphone level") : T("Systempegel", "System level"));
            indicator.Children.Add(meter); Grid.SetColumn(indicator, 1); header.Children.Add(indicator);
            meters.Add(new MeterBinding { Meter = meter, Id = active });
        }
        var favorites = Config.Favorites.Where(f => f.Flow == flow).ToList();
        var all = devices.Concat(favorites.Where(f => devices.All(d => d.Id != f.Id)).Select(f => new Endpoint(f.Id, f.Name, flow))).ToList();
        var ordered = DeviceArrangement.Ordered(Config, all, flow);
        // Current and communications devices always remain visible even with favorite filtering.
        var visible = ordered.Where(d => favorites.Count == 0 || expanded[flow] || d.Id == active || d.Id == communications || favorites.Any(f => f.Id == d.Id)).ToList();
        var match = AutoPriority.Match.None;
        try { match = AutoPriority.Classify(audio, Config, devices, flow, active, flow == Flow.Output ? active : audio.Default(Flow.Output, Role.Multimedia)); } catch { /* highlight only */ }
        bool mixed = MixedBluetoothNow();
        foreach (var device in visible) DeviceRow(panel, device, device.Id == active, device.Id == communications, devices.Any(d => d.Id == device.Id), all, device.Id == active ? match : AutoPriority.Match.None, mixed);
        if (devices.Count == 0)
        {
            var empty = Text(T("Kein aktives Gerät verbunden.", "No active device connected."), 14, "text-muted"); empty.Margin = new Thickness(4, 8, 4, 8); panel.Children.Add(empty);
        }
        int hidden = ordered.Count - visible.Count;
        if (favorites.Count > 0 && (hidden > 0 || expanded[flow]))
        {
            string label = expanded[flow] ? T("Weniger Geräte", "Fewer devices") : F("Weitere Geräte ({0})", "More devices ({0})", hidden);
            var more = Button(label, label, () => { expanded[flow] = !expanded[flow]; Refresh(true); }); more.HorizontalAlignment = HorizontalAlignment.Stretch;
            more.ToolTip = expanded[flow] ? T("Nur Favoriten und aktive Geräte zeigen", "Show only favorites and active devices") : T("Auch Geräte zeigen, die kein Favorit sind", "Also show devices that are not favorites"); panel.Children.Add(more);
        }
        if (active is not null && devices.Any(d => d.Id == active)) VolumeRow(panel, active, flow);
        // Flat sections with a dividing line (user decision 2026-12-07, proposal 2).
        var border = new Border { Child = panel, BorderThickness = new Thickness(0, 0, 0, 1) }; border.SetResourceReference(Border.BorderBrushProperty, "border-default"); body.Children.Add(border);
    }
    private void VolumeRow(StackPanel panel, string id, Flow flow)
    {
        var row = new Grid { Margin = new Thickness(0, Compact ? 3 : 7, 0, Compact ? 0 : 2) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "Choice" }); Grid.SetIsSharedSizeScope(panel, true); row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
        var mute = Button("", "", () => { var current = audio.GetLevel(id); muteGuard.NoteUserMute(id, !current.Muted); audio.SetMute(id, !current.Muted); RefreshLevels(); }, "IconButton"); mute.Margin = new Thickness(0);
        var slider = new Slider { Minimum = 0, Maximum = 100, SmallChange = 1, LargeChange = 10, TickFrequency = 1, MinHeight = 30, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0), IsMoveToPointEnabled = true };
        AutomationProperties.SetName(slider, flow == Flow.Output ? T("Lautsprecherlautstärke", "Speaker volume") : T("Mikrofonlautstärke", "Microphone volume"));
        slider.ValueChanged += (_, _) => { if (!updating) { try { audio.SetVolume(id, (float)slider.Value / 100); RefreshLevels(); } catch (Exception error) { Error(error); } } };
        var percent = Text("", 12, "text-muted"); percent.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(slider, 1); Grid.SetColumn(percent, 2); row.Children.Add(mute); row.Children.Add(slider); row.Children.Add(percent); panel.Children.Add(row);
        levels.Add((slider, mute, percent, id, flow));
    }
    private void RefreshLevels()
    {
        updating = true;
        try
        {
            foreach (var (slider, mute, percent, id, flow) in levels)
            {
                var level = audio.GetLevel(id); slider.Value = Math.Round(level.Volume * 100);
                bool changed = !mutedEndpoints.TryGetValue(id, out var wasMuted) || wasMuted != level.Muted || mute.Content is null or string;
                mutedEndpoints[id] = level.Muted;
                percent.Text = $"{Math.Round(level.Volume * 100)} %";
                if (changed)
                    mute.Content = flow == Flow.Input
                        ? Theme.Icon(level.Muted ? "microphone-muted" : "microphone", level.Muted ? "attention-text" : "text-muted", 20, filled: level.Muted)
                        : Theme.Icon(level.Muted ? "volume-muted" : "volume", level.Muted ? "attention-text" : "text-muted", 20, filled: level.Muted);
                string action = level.Muted ? T("Stummschaltung aufheben", "Unmute") : T("Stummschalten", "Mute");
                mute.ToolTip = action; AutomationProperties.SetName(mute, action + " · " + AutomationProperties.GetName(slider));
                if (level.Muted) mute.SetResourceReference(Control.BackgroundProperty, "attention-muted"); else mute.Background = Brushes.Transparent;
            }
        }
        finally { updating = false; }
    }
    internal void RefreshMeters()
    {
        if (stopped || !IsVisible) return;
        var now = DateTimeOffset.UtcNow;
        foreach (var binding in meters)
        {
            float? peak = null;
            if (now >= binding.RetryAfter)
                try { peak = audio.GetPeak(binding.Id); } catch { binding.RetryAfter = now.AddSeconds(1.5); }
            binding.Meter.Update(peak, mutedEndpoints.GetValueOrDefault(binding.Id), now);
            string text = binding.Meter.State switch { SignalState.Muted => T("Stumm", "Muted"), SignalState.Unavailable => T("Nicht verfügbar", "Unavailable"), SignalState.Signal => T("Signal", "Signal"), _ => T("Kein Signal", "No signal") };
            binding.Meter.Opacity = binding.Meter.State == SignalState.Signal ? 1 : 0.4;
            AutomationProperties.SetItemStatus(binding.Meter, text);
            binding.Meter.ToolTip = peak > 0 ? $"{20 * Math.Log10(peak.Value):0.0} dBFS · " + text : text;
        }
    }
    private void UpdateGuard()
    {
        muteGuard.Reset();
        if (Config.GuardMicMute && !stopped && !VerificationMode) guardTimer.Start(); else guardTimer.Stop();
    }
    internal void GuardTick()
    {
        if (stopped) return;
        try
        {
            var events = muteGuard.Tick(audio, DateTimeOffset.UtcNow);
            if (events.Count == 0) return;
            bool paused = events.Any(e => e.Event == GuardEvent.Paused);
            foreach (var item in events)
                AppLog.Write("Stummschutz", (item.Event == GuardEvent.Paused ? T("Pausiert (wiederholte Stummschaltung): ", "Paused (repeated mute): ") : T("Stummschaltung aufgehoben: ", "Mute undone: ")) + DeviceName(item.Id, Flow.Input));
            status.SetResourceReference(TextBlock.ForegroundProperty, paused ? "attention-text" : "text-muted");
            status.Text = paused
                ? T("Mikrofon wird wiederholt von einer anderen App stummgeschaltet. Schutz für 60 s pausiert.", "Another app keeps muting the microphone. Protection paused for 60 s.")
                : T("Mikrofon-Stummschaltung einer anderen App aufgehoben.", "Microphone mute by another app was undone.");
            if (IsVisible) RefreshLevels();
        }
        catch { }
    }
    private void UpdateAutoPriority()
    {
        autoPriority.Reset(); lastBluetoothState = null; nextFullCheck = default; settleUntil = default;
        if (Config.AutoPriority && !stopped && !VerificationMode) autoTimer.Start(); else autoTimer.Stop();
    }
    private string DeviceName(string id, Flow flow)
    {
        try { if (audio.Enumerate().FirstOrDefault(d => d.Id == id && d.Flow == flow) is Endpoint device) return DeviceArrangement.Name(Config, device); } catch { }
        return Config.Favorites.FirstOrDefault(f => f.Id == id && f.Flow == flow)?.Name ?? id;
    }
    /// <summary>CoreAudio notification (any thread): settle briefly, then check once on the UI thread.</summary>
    private void OnDevicesChanged()
    {
        try { Dispatcher.BeginInvoke(() => { if (stopped) return; deviceDebounce.Stop(); deviceDebounce.Start(); }); }
        catch (InvalidOperationException) { } // dispatcher already shut down
    }
    internal void DevicesSettled()
    {
        deviceDebounce.Stop();
        if (stopped) return;
        AppLog.Write("Ereignis", "Windows meldet eine Geräteänderung");
        if (Config.AutoPriority && !VerificationMode) AutoWatch(DateTimeOffset.UtcNow, force: true);
        if (IsVisible && companionDepth == 0 && !IsInteracting()) Refresh();
    }
    /// <summary>
    /// Runs the full priority check only when needed: forced (device notification), a Bluetooth
    /// headset connected/disconnected, a retry is open, or the fallback interval elapsed.
    /// </summary>
    internal bool AutoWatch(DateTimeOffset now, bool force = false)
    {
        if (stopped) return false;
        string? bluetooth = null;
        try { bluetooth = audio.BluetoothConnectionState(); } catch { }
        bool bluetoothChanged = bluetooth is not null && lastBluetoothState is not null && bluetooth != lastBluetoothState;
        if (bluetoothChanged) AppLog.Write("Ereignis", "Bluetooth: " + bluetooth);
        // Headsets come up in stages (speaker first, microphone and profiles a few seconds later) and
        // Windows does not always send a notification for every stage: after any change, keep checking
        // fully every tick for a short settling period.
        if (force || bluetoothChanged) settleUntil = now + SettleWindow;
        bool due = force || bluetoothChanged || lastBluetoothState is null || lastTickFailed || autoPriority.HasPending || now < settleUntil || now >= nextFullCheck;
        if (!due) return false;
        AutoTick();
        // Read again: the full check may have discovered new Bluetooth headsets to watch.
        try { lastBluetoothState = audio.BluetoothConnectionState(); } catch { lastBluetoothState = bluetooth; }
        nextFullCheck = now + FullCheckInterval;
        return true;
    }
    private string ReasonText(AutoPriority.Reason reason) => reason switch
    {
        AutoPriority.Reason.Arrival => T("höher eingestufter Favorit verbunden", "higher-ranked favorite connected"),
        AutoPriority.Reason.Departure => T("aktives Gerät getrennt", "active device disconnected"),
        AutoPriority.Reason.FollowOutput => T("Mikrofon folgt dem Headset der Ausgabe", "microphone follows the output headset"),
        AutoPriority.Reason.Compatible => T("passt jetzt zum Headset der Ausgabe", "now matches the output headset"),
        _ => T("erneuter Versuch", "retry"),
    };
    /// <summary>After the priorities change (reorder, star, reassignment, enabling): use the top favorite now.</summary>
    internal void ApplyPriorityNow()
    {
        if (!Config.AutoPriority || stopped || VerificationMode) return;
        foreach (var flow in Enum.GetValues<Flow>())
        {
            try
            {
                if (AutoPriority.Best(audio, Config, flow) is not Endpoint target) continue;
                DeviceSwitch.Apply(audio, target, Config.LinkCommunications); persistentError = false;
                switchWatch.Track(target, Config.LinkCommunications, DateTimeOffset.UtcNow);
                if (Config.MoveRunningApps) try { DeviceSwitch.MoveRunningApps(audio, target, Config.LinkCommunications); } catch { }
                status.SetResourceReference(TextBlock.ForegroundProperty, "text-muted");
                status.Text = T("Gewechselt nach Reihenfolge: ", "Switched by order: ") + DeviceArrangement.Name(Config, target);
                AppLog.Write("Automatik", FlowName(flow) + " → " + DeviceArrangement.Name(Config, target) + " (" + T("Reihenfolge geändert", "order changed") + ")");
            }
            catch (Exception error) { Error(error); AppLog.Write("Automatik", FlowName(flow) + ": " + T("Wechsel fehlgeschlagen – ", "switch failed – ") + error.Message); }
        }
        autoPriority.Reset(); // re-baseline so the change is not seen as a later arrival/removal
        if (IsVisible) Refresh(true);
    }
    internal void AutoTick()
    {
        if (stopped || dragging || deviceMenuOpen) return;
        IReadOnlyList<Endpoint> targets;
        try { targets = autoPriority.Tick(audio, Config, DateTimeOffset.UtcNow); lastTickFailed = false; }
        catch (Exception error)
        {
            // Usually a Bluetooth endpoint in the middle of being set up; the next check repeats it.
            lastTickFailed = true;
            AppLog.Write("Ereignis", T("Prüfung unterbrochen: ", "Check interrupted: ") + error.Message);
            return;
        }
        foreach (var (flow, id) in autoPriority.Arrivals)
        try
        {
            string active = audio.Default(flow, Role.Multimedia) is string current ? DeviceName(current, flow) : "–";
            AppLog.Write("Ereignis", FlowName(flow) + T(": Favorit verfügbar: ", ": favorite available: ") + DeviceName(id, flow) + T(" · aktiv: ", " · active: ") + active
                + (targets.Any(t => t.Flow == flow) ? "" : T(" · kein Wechsel (aktives Gerät gleich oder höher eingestuft)", " · no switch (active device ranks the same or higher)")));
        }
        catch { /* diagnostics only */ }
        foreach (var target in targets)
        {
            // Each direction independently: a failed speaker switch must not skip the microphone.
            // Failures are retried by AutoPriority for a few seconds, so they are not reported yet.
            string reason = ReasonText(autoPriority.Reasons.GetValueOrDefault(target.Flow));
            try { DeviceSwitch.Apply(audio, target, Config.LinkCommunications); }
            catch (Exception error)
            {
                if (autoPriority.IsLastAttempt(target.Flow, DateTimeOffset.UtcNow, autoTimer.Interval))
                { Error(error); AppLog.Write("Automatik", FlowName(target.Flow) + " → " + DeviceArrangement.Name(Config, target) + ": " + T("fehlgeschlagen – ", "failed – ") + error.Message); }
                continue;
            }
            AppLog.Write("Automatik", FlowName(target.Flow) + " → " + DeviceArrangement.Name(Config, target) + " (" + reason + ")");
            autoPriority.Succeeded(target.Flow); persistentError = false;
            switchWatch.Track(target, Config.LinkCommunications, DateTimeOffset.UtcNow);
            if (Config.MoveRunningApps) try { DeviceSwitch.MoveRunningApps(audio, target, Config.LinkCommunications); } catch { }
            if (IsVisible) Refresh(true);
            status.SetResourceReference(TextBlock.ForegroundProperty, "text-muted");
            status.Text = T("Automatisch gewechselt (Favorit): ", "Switched automatically (favorite): ") + DeviceArrangement.Name(Config, target);
        }
    }
    private string FlowName(Flow flow) => flow == Flow.Output ? T("Lautsprecher", "Speakers") : T("Mikrofon", "Microphone");
    private void Save()
    {
        try { store.Save(); UpdateConfigWarning(); persistentError = false; status.SetResourceReference(TextBlock.ForegroundProperty, "text-muted"); status.Text = T("Einstellungen gespeichert.", "Settings saved."); } catch (Exception error) { Error(error); }
    }
    private void UpdateConfigWarning()
    {
        configWarning.Text = store.PersistenceError is not null
            ? T("Einstellungen nicht verfügbar. Datei und Schreibrechte prüfen; bei externen Änderungen die App neu starten.", "Settings unavailable. Check the file and write permission; restart the app after external changes.") : "";
        configWarning.Visibility = store.PersistenceError is null ? Visibility.Collapsed : Visibility.Visible;
        configWarning.ToolTip = store.Path + "\n" + store.PersistenceError;
        AutomationProperties.SetHelpText(configWarning, store.PersistenceError ?? "");
    }
    /// <summary>Opens the settings in their own window beside the popup, or rebuilds and activates an open one.
    /// Every option applies and saves immediately; the window closes with X, Escape or "Übernehmen".</summary>
    public void ShowSettings()
    {
        if (settingsWindow is { IsLoaded: true }) { BuildSettings(); ApplyScale(); settingsWindow.Activate(); return; }
        settingsPanel = new StackPanel(); settingsRoot = new Grid(); settingsRoot.SetResourceReference(Panel.BackgroundProperty, "bg-base"); settingsHint = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        var window = new Window { Width = 420, MinWidth = 340, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.CanMinimize, ShowInTaskbar = true, ShowActivated = !VerificationMode, Owner = this,
            MaxHeight = Math.Max(320, SystemParameters.WorkArea.Height - 40), Content = settingsRoot };
        Theme.Prepare(window);
        settingsRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); settingsRoot.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var scroll = new ScrollViewer { Content = settingsPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        settingsRoot.Children.Add(scroll);
        // Footer: hint left, primary "Übernehmen" right (closes; the values are already live and saved).
        var footer = new DockPanel { Margin = new Thickness(14, 10, 14, 12), LastChildFill = true };
        var apply = Button(T("Übernehmen", "Apply"), T("Übernehmen und schließen", "Apply and close"), () => settingsWindow?.Close(), "PrimaryButton");
        apply.IsDefault = true; apply.MinWidth = 96; apply.Margin = new Thickness(8, 0, 0, 0);
        apply.ToolTip = T("Übernehmen und schließen\nAlle Änderungen wirken bereits sofort und sind gespeichert.", "Apply and close\nAll changes already apply immediately and are saved.");
        DockPanel.SetDock(apply, Dock.Right); footer.Children.Add(apply);
        settingsHint.Text = T("Änderungen wirken sofort und werden gespeichert.", "Changes apply immediately and are saved."); settingsHint.TextWrapping = TextWrapping.Wrap;
        footer.Children.Add(settingsHint);
        var footerFrame = new Border { Child = footer, BorderThickness = new Thickness(0, 1, 0, 0) }; footerFrame.SetResourceReference(Border.BorderBrushProperty, "border-default");
        Grid.SetRow(footerFrame, 1); settingsRoot.Children.Add(footerFrame);
        window.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { window.Close(); e.Handled = true; } if (e.Key == Key.F1) { OpenManual(); e.Handled = true; } };
        AttachCompanion(window, "settings", remember: false);
        settingsWindow = window;
        window.Closed += (_, _) => { if (ReferenceEquals(settingsWindow, window)) { settingsWindow = null; } if (IsVisible && !stopped) Refresh(true); };
        BuildSettings(); ApplyScale(); window.Show();
    }
    private TextBlock settingsHint = new();
    public void CloseSettings() => settingsWindow?.Close();
    private void BuildSettings()
    {
        if (settingsWindow is not null) settingsWindow.Title = T("Einstellungen · tka-AudioSwitcher", "Settings · tka-AudioSwitcher");
        settingsHint.SetResourceReference(TextBlock.ForegroundProperty, "text-muted");
        var panel = settingsPanel; panel.Children.Clear(); panel.Margin = new Thickness(14, Compact ? 2 : 6, 14, Compact ? 6 : 12);
        double gap = Compact ? 8 : 14;
        // The build identity stays in the popup footer (EXCEPTIONS EX-03).
        void Heading(string title) { var block = Theme.Section(title); block.Margin = new Thickness(0, gap, 0, 6); panel.Children.Add(block); }
        void Explain(string text) { var block = Text(text, 12, "text-muted"); block.Margin = new Thickness(0, 2, 0, Compact ? 4 : 8); panel.Children.Add(block); }
        // Option row: capital label left, drop-down (30) right; the default value carries "(Standard)".
        void Select(string title, string[] labels, string[] values, string current, Action<string> changed)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, Compact ? 4 : 6), MinHeight = 30 };
            // Choice column at least 216, wider for longer translations (fr/pt/es) so the default marker stays readable.
            row.ColumnDefinitions.Add(new ColumnDefinition { MinWidth = 96 }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "Choice" }); Grid.SetIsSharedSizeScope(panel, true);
            // Option label 14 regular (spec 1.6.21, 4: no capitals); section titles stay 14 SemiBold.
            var label = Text(title); label.TextWrapping = TextWrapping.Wrap; label.Margin = new Thickness(0, 0, 8, 0); row.Children.Add(label);
            var combo = new ComboBox { ItemsSource = labels, SelectedIndex = Array.IndexOf(values, current), MinWidth = 216, MaxWidth = 272 };
            AutomationProperties.SetName(combo, title); Grid.SetColumn(combo, 1); row.Children.Add(combo);
            combo.SelectionChanged += (_, _) => { if (combo.SelectedIndex >= 0) { changed(values[combo.SelectedIndex]); Save(); Theme.Apply(Config); ApplyScale(); if (logoButton is not null) logoButton.Content = Theme.Logo(Config.Variant, LogoSize); (Application.Current as App)?.UpdateTray(); if (IsVisible) ShowDevices(); } };
            panel.Children.Add(row);
        }
        CheckBox Switch(string label, bool value, Action<bool> changed)
        {
            var check = new CheckBox { Content = label, IsChecked = value };
            AutomationProperties.SetName(check, label);
            check.Click += (_, _) => changed(check.IsChecked == true); panel.Children.Add(check);
            return check;
        }
        string Default(string label) => label + T(" (Standard)", " (default)");
        Heading(T("Oberfläche", "Interface"));
        Select(T("Farbschema", "Color scheme"), new[] { Default(T("A · Orange / Blau", "A · Orange / Blue")), "B · Petrol / Amber" }, new[] { "classic", "quiet" }, Config.Variant, value => Config.Variant = value);
        Select(T("Erscheinung", "Appearance"), new[] { Default(T("Wie Windows", "Windows setting")), T("Hell", "Light"), T("Dunkel", "Dark") }, new[] { "system", "light", "dark" }, Config.Theme, value => Config.Theme = value);
        // Spec 5.1: "Abstände" Normal/Kompakt right after color scheme and appearance.
        Select(T("Abstände", "Spacing"), new[] { Default(T("Normal", "Normal")), T("Kompakt", "Compact") }, new[] { "standard", "compact" }, Config.Density, value => { Config.Density = value; Dispatcher.BeginInvoke(() => ShowSettings()); });
        // Seven UI languages (user decision 2026-12-12); each language shows its own name.
        Select(T("Sprache", "Language"), Loc.Languages.Select(l => l.Code == "de" ? Default(l.Name) : l.Name).ToArray(), Loc.Codes.ToArray(), Config.Language, value => { Config.Language = value; Loc.Current = value; Dispatcher.BeginInvoke(() => ShowSettings()); });
        Select(T("Textgröße", "Text size"), new[] { Default("100 %"), "125 %", "150 %", "200 %" }, new[] { "1", "1.25", "1.5", "2" }, Config.TextScale.ToString(System.Globalization.CultureInfo.InvariantCulture), value => Config.TextScale = double.Parse(value, System.Globalization.CultureInfo.InvariantCulture));
        Explain(T("Farbschema und Erscheinung wirken sofort in allen Fenstern; „Wie Windows“ folgt dem hellen oder dunklen Modus von Windows. Die Textgröße kommt zur Windows-Textskalierung hinzu. Kompakt verringert nur Abstände.",
                  "Color scheme and appearance apply immediately in all windows; \"Windows setting\" follows the light or dark mode of Windows. The text size adds to the Windows text scaling. Compact only reduces spacing."));
        Heading(T("Gerätewechsel", "Switching"));
        Switch(T("Kommunikationsgerät mitwechseln", "Switch communications device too"), Config.LinkCommunications, on => { Config.LinkCommunications = on; Save(); });
        Explain(T("Setzt neben dem Standardgerät auch das Gerät für Telefonie-Apps (Standard: an).", "Also sets the device used by calling apps besides the default device (default: on)."));
        Switch(T("Laufende Apps mitnehmen", "Move running apps too"), Config.MoveRunningApps, on => { Config.MoveRunningApps = on; Save(); });
        Explain(T("Für Teams mit einschalten (Standard: an). Teams kann Lautsprecher und Mikrofon selbst auswählen; eine feste App-Auswahl bitte dort prüfen. Kurzfristige Änderungen des Windows-Standards nach einem Wechsel werden gemeldet.",
                  "Enable for Teams too (default: on). Teams can select its own speaker and microphone; check any fixed device selection there. Changes to the Windows default shortly after switching are reported."));
        Heading(T("Automatik", "Automation"));
        Switch(T("Favoriten automatisch nach Reihenfolge verwenden", "Use favorites automatically by order"), Config.AutoPriority, on => { Config.AutoPriority = on; Save(); UpdateAutoPriority(); ApplyPriorityNow(); });
        Explain(T("Wird ein Favorit verbunden, der in der Liste weiter oben steht als das aktuelle Gerät, wechselt der AudioSwitcher automatisch darauf. Weiter unten stehende Favoriten und andere Geräte ändern nichts. Wird das aktive Gerät getrennt, wird der oberste verbundene Favorit verwendet. Reihenfolge über den Griff ⋮⋮ festlegen (Standard: aus).",
                  "If a favorite connects that is listed above the current device, the AudioSwitcher switches to it automatically. Favorites further down and other devices change nothing. If the active device disconnects, the top connected favorite is used. Set the order with the grip ⋮⋮ (default: off)."));
        Switch(T("Fremde Mikrofon-Stummschaltung aufheben", "Undo microphone mute by other apps"), Config.GuardMicMute, on => { Config.GuardMicMute = on; Save(); UpdateGuard(); });
        Explain(T("Schaltet z. B. Teams beim Stummschalten über das Headset das Mikrofon für alle Apps stumm, hebt der AudioSwitcher das sofort wieder auf und stellt die Lautstärke zurück. Teams selbst bleibt stumm. Gilt auch für Stummschaltungen über Windows; nur Stummschalten im AudioSwitcher bleibt bestehen. Die Mute-Anzeige am Headset kann dann abweichen (Standard: aus).",
                  "If e.g. Teams mutes the microphone for all apps via the headset, the AudioSwitcher immediately undoes it and restores the volume. Teams itself stays muted. Also applies to mutes made in Windows; only muting in the AudioSwitcher is kept. The headset's mute indicator may then differ (default: off)."));
        // Recent automatic actions in an always visible box: at most four one-line entries, the toggle
        // shows all of them wrapped plus the log path (user request 2026-12-13; state kept while the app runs).
        var entries = AppLog.Recent().Take(AppLog.RecentCount).ToList();
        string recentTitle = T("Letzte automatische Aktionen", "Recent automatic actions");
        var recentHead = new Grid(); recentHead.ColumnDefinitions.Add(new ColumnDefinition()); recentHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); recentHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        recentHead.Children.Add(Theme.Section(recentTitle));
        var recentCount = Text(entries.Count.ToString(), 12, "text-muted"); recentCount.Margin = new Thickness(8, 0, 10, 0); Grid.SetColumn(recentCount, 1); recentHead.Children.Add(recentCount);
        var chevron = new System.Windows.Shapes.Path { Data = Geometry.Parse("M 0 0 L 4 4 L 8 0"), StrokeThickness = 1.75, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Width = 8, Height = 4, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(.5, .5), RenderTransform = new RotateTransform(recentExpanded ? 180 : 0) };
        chevron.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "text-muted"); Grid.SetColumn(chevron, 2); recentHead.Children.Add(chevron);
        var recentBody = new StackPanel();
        var recentLines = new List<TextBlock>(); TextBlock? recentLog = null;
        var recentToggle = Button(recentHead, recentTitle, () => { }, "GhostButton");
        recentToggle.HorizontalContentAlignment = HorizontalAlignment.Stretch; recentToggle.Padding = new Thickness(0, 4, 6, 4); recentToggle.Margin = new Thickness(0, gap - 4, 0, 0); recentToggle.MinHeight = 30;
        void ShowRecentState()
        {
            AutomationProperties.SetItemStatus(recentToggle, recentExpanded ? T("Ausgeklappt", "Expanded") : T("Eingeklappt", "Collapsed"));
            recentToggle.ToolTip = recentExpanded ? F("{0} · einklappen", "{0} · collapse", recentTitle) : F("{0} · alle anzeigen\n{1} Einträge aus dem Protokoll.", "{0} · show all\n{1} entries from the log.", recentTitle, entries.Count);
            for (int i = 0; i < recentLines.Count; i++)
            {
                recentLines[i].Visibility = recentExpanded || i < RecentVisibleLines ? Visibility.Visible : Visibility.Collapsed;
                recentLines[i].TextWrapping = recentExpanded ? TextWrapping.Wrap : TextWrapping.NoWrap;
                recentLines[i].TextTrimming = recentExpanded ? TextTrimming.None : TextTrimming.CharacterEllipsis;
            }
            if (recentLog is not null) recentLog.Visibility = recentExpanded ? Visibility.Visible : Visibility.Collapsed;
        }
        recentToggle.Click += (_, _) => { recentExpanded = !recentExpanded; ((RotateTransform)chevron.RenderTransform).Angle = recentExpanded ? 180 : 0; ShowRecentState(); };
        panel.Children.Add(recentToggle);
        if (entries.Count == 0) recentBody.Children.Add(Text(T("Noch keine.", "None yet."), 12, "text-muted"));
        foreach (var entry in entries)
        {
            var line = Text($"{entry.Time.ToLocalTime():dd.MM. HH:mm} · {entry.Message}", 12, "text-muted");
            line.Margin = new Thickness(0, 1, 0, 1); line.ToolTip = line.Text; recentLines.Add(line); recentBody.Children.Add(line);
        }
        if (AppLog.FilePath is string logPath) { recentLog = Text(T("Protokoll: ", "Log: ") + logPath, 12, "text-muted"); recentLog.TextWrapping = TextWrapping.Wrap; recentLog.Margin = new Thickness(0, 4, 0, 0); recentBody.Children.Add(recentLog); }
        ShowRecentState();
        var recentBox = new Border { Child = recentBody, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 2, 0, Compact ? 4 : 8) };
        recentBox.SetResourceReference(Border.BorderBrushProperty, "border-default"); recentBox.SetResourceReference(Border.BackgroundProperty, "bg-surface");
        AutomationProperties.SetName(recentBox, recentTitle);
        panel.Children.Add(recentBox);
        Heading(T("Start und Daten", "Startup and data"));
        StartupOptions(panel, Switch, Explain);
        if (AppPaths.Installed && !VerificationMode)
            Explain(F("Installierte Version: Einstellungen und Protokoll liegen in {0}. Kein Autostart ohne eigene Einrichtung.", "Installed version: settings and log are stored in {0}. Startup is enabled only if you set it up yourself.", AppPaths.DataRoot));
        else
            Explain(T("Einstellungen werden neben der EXE gespeichert. Keine Installation, kein Autostart ohne eigene Einrichtung.", "Settings are stored beside the EXE. No installation; startup is enabled only if you set it up yourself."));
        Switch(T("Automatisch nach Updates suchen", "Check for updates automatically"), Config.CheckUpdates, on => { Config.CheckUpdates = on; Save(); });
        Explain(T("Fragt höchstens einmal am Tag beim Öffnen GitHub nach einer neueren Version; es werden keine persönlichen Daten gesendet. Installiert wird nur auf Klick neben der Versionsnummer; Einstellungen bleiben erhalten (Standard: an).",
                  "Asks GitHub for a newer version at most once a day when the popup opens; no personal data is sent. An update is installed only when you click it beside the version number; settings are kept (default: on)."));
        Heading(T("Gerätelisten und Hilfe", "Device lists and help"));
        var reset = Button(T("Reihenfolge zurücksetzen …", "Reset device order …"), T("Reihenfolge zurücksetzen", "Reset device order"), ResetOrder);
        reset.ToolTip = T("Reihenfolge zurücksetzen\nStellt die alphabetische Reihenfolge wieder her. Favoriten und eigene Namen bleiben erhalten.", "Reset device order\nRestores alphabetical order. Favorites and custom names are kept.");
        var manualButton = Button(T("Handbuch öffnen", "Open manual"), T("Handbuch öffnen", "Open manual"), OpenManual);
        manualButton.ToolTip = T("Handbuch öffnen · Kurzvorstellung & Anleitung (F1)", "Open manual · introduction & manual (F1)");
        // The changelog opens from the build identity in the footer; no separate button here (user decision 2026-12-07).
        var buttons = new WrapPanel { Margin = new Thickness(-2, 0, 0, 0) };
        foreach (var button in new[] { reset, manualButton }) { button.Margin = new Thickness(2, 2, 6, 2); buttons.Children.Add(button); }
        panel.Children.Add(buttons);
    }
    public void Error(Exception error)
    {
        UpdateConfigWarning();
        persistentError = true; status.SetResourceReference(TextBlock.ForegroundProperty, "error-text");
        AppLog.Write("Fehler", error.GetType().Name + ": " + error.Message + (error.InnerException is Exception inner ? " ← " + inner.Message : ""));
        status.Text = error is SwitchFailure failure
            ? failure.Restored ? T("Wechsel fehlgeschlagen. Vorheriger Zustand wiederhergestellt.", "Switch failed. Previous state restored.") : T("Wechsel unvollständig. Bitte Windows-Audiogeräte prüfen.", "Switch incomplete. Please check Windows audio devices.")
            : T("Nicht abgeschlossen: ", "Could not complete: ") + error.Message;
        status.ToolTip = error.ToString();
    }
    public void OpenManual()
    {
        if (manual is { IsLoaded: true }) { manual.Activate(); return; }
        var window = new ManualWindow(Config.Language) { Owner = this };
        AttachCompanion(window, "manual");
        manual = window; window.Closed += (_, _) => { if (ReferenceEquals(manual, window)) manual = null; }; window.Show();
    }
    public void OpenChangelog()
    {
        if (changelog is { IsLoaded: true }) { changelog.Activate(); return; }
        var window = new ChangelogWindow(Config.Language) { Owner = this };
        AttachCompanion(window, "changelog");
        changelog = window; window.Closed += (_, _) => { if (ReferenceEquals(changelog, window)) changelog = null; }; window.Show();
    }
    public void OpenAtTray()
    {
        GetCursorPos(out var point); anchorMonitor = MonitorFromPoint(point, 2);
        positionOnSize = true;
        MaxHeight = Math.Max(240, SystemParameters.WorkArea.Height - 16);
        Topmost = true;
        Refresh();
        Show(); Position(); Activate();
        if (DueForUpdateCheck(DateTimeOffset.UtcNow)) _ = CheckForUpdate(automatic: true);
    }
    /// <summary>Automatic check at most once a day, only if switched on and only in the real app.</summary>
    public bool DueForUpdateCheck(DateTimeOffset now) => AllowUpdateChecks && Config.CheckUpdates && updateState is "idle" or "current" or "failed"
        && (Config.LastUpdateCheck is not { } last || now - last >= TimeSpan.FromDays(1) || last > now);
    /// <summary>Text, colour and tooltip of the update button for the current state and language.</summary>
    public void ShowUpdateState()
    {
        updateText.SetResourceReference(TextBlock.ForegroundProperty, updateState is "available" ? "accent-text" : updateState is "failed" ? "error-text" : "text-muted");
        updateText.Text = updateState switch
        {
            "checking" => T("Suche Updates …", "Checking for updates …"),
            "current" => T("Aktuell", "Up to date"),
            "available" => F("Update auf v{0}", "Update to v{0}", updateAvailable!.Version),
            "downloading" => updateDetail,
            "failed" => T("Update-Prüfung fehlgeschlagen", "Update check failed"),
            _ => T("Nach Updates suchen", "Check for updates"),
        };
        string tip = updateState switch
        {
            "current" => T("Keine neuere Version auf GitHub. Klicken prüft erneut.", "No newer version on GitHub. Click to check again."),
            "available" => F("Version {0} ist auf GitHub verfügbar.\nKlicken lädt sie, prüft die SHA-256-Prüfsumme, installiert sie und startet den AudioSwitcher neu. Einstellungen bleiben erhalten.", "Version {0} is available on GitHub.\nClick to download it, check its SHA-256 checksum, install it and restart the AudioSwitcher. Settings are kept.", updateAvailable!.Version),
            "failed" => T("GitHub war nicht erreichbar oder das Update war ungültig. Klicken versucht es erneut.", "GitHub could not be reached or the update was invalid. Click to try again.") + (updateDetail.Length > 0 ? "\n" + updateDetail : ""),
            _ => T("Fragt GitHub nach einer neueren Version. Es werden keine persönlichen Daten gesendet.", "Asks GitHub for a newer version. No personal data is sent."),
        };
        updateButton.ToolTip = tip; AutomationProperties.SetName(updateButton, updateText.Text);
        updateButton.IsEnabled = updateState is not ("checking" or "downloading");
        versionButton.ToolTip = T("Versionsverlauf anzeigen", "View changelog"); AutomationProperties.SetName(versionButton, T("Version und Builddatum – Versionsverlauf anzeigen", "Version and build date – view changelog"));
    }
    /// <summary>Tray menu "Check for updates": opens the popup so the result shows beside the version and checks now.
    /// Installing still needs a click on the update button.</summary>
    public void CheckForUpdatesFromTray()
    {
        OpenAtTray();
        if (updateState is not ("checking" or "downloading" or "available")) _ = CheckForUpdate(automatic: false);
    }
    private async Task UpdateClicked()
    {
        if (updateState == "available" && updateAvailable is { } info) await InstallUpdate(info);
        else await CheckForUpdate(automatic: false);
    }
    private async Task CheckForUpdate(bool automatic)
    {
        if (VerificationMode && !AllowUpdateChecks) return;
        updateState = "checking"; updateDetail = ""; ShowUpdateState();
        try
        {
            updateAvailable = await Updates.Latest(CancellationToken.None);
            updateState = updateAvailable is null ? "current" : "available";
            Config.LastUpdateCheck = DateTimeOffset.UtcNow; try { store.Save(); } catch (IOException) { }
            if (updateAvailable is not null) AppLog.Write("Update", "Verfügbar: v" + updateAvailable.Version);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or IOException or System.Text.Json.JsonException or InvalidOperationException or KeyNotFoundException)
        {
            updateState = "failed"; updateDetail = error.Message;
            if (automatic) updateState = "idle"; // a failed background check stays quiet
        }
        ShowUpdateState();
    }
    private async Task InstallUpdate(UpdateInfo info)
    {
        // Before installing, show what is new (spec 5.5): the changelog block of the release (English, from the GitHub release text).
        string changes = info.Changes.Count == 0 ? "" : "\n\n" + T("Neu in dieser Version:", "What's new:") + "\n" + string.Join("\n", info.Changes.Take(12).Select(c => "• " + c)) + (info.Changes.Count > 12 ? "\n• …" : "");
        string how = info.IsSetup
            ? T("Die Datei wird mit ihrer SHA-256-Prüfsumme geprüft. Danach beendet sich der AudioSwitcher, Setup aktualisiert die Installation (Windows fragt nach Administratorrechten) und er startet neu. Einstellungen, Favoriten, Namen und Protokoll bleiben erhalten.",
                "The file is checked against its SHA-256 checksum. Then the AudioSwitcher exits, Setup updates the installation (Windows asks for administrator rights) and it starts again. Settings, favorites, names and log are kept.")
            : T("Die Datei wird mit ihrer SHA-256-Prüfsumme geprüft. Danach beendet sich der AudioSwitcher, die Programmdateien werden ersetzt und er startet neu. Einstellungen, Favoriten, Namen und Protokoll bleiben erhalten.",
                "The file is checked against its SHA-256 checksum. Then the AudioSwitcher exits, its program files are replaced and it starts again. Settings, favorites, names and log are kept.");
        var answer = MessageBox.Show(this, F("tka-AudioSwitcher v{0} von GitHub laden und installieren?", "Download and install tka-AudioSwitcher v{0} from GitHub?", info.Version) + "\n\n" + how + changes,
            T("Update installieren", "Install update"), MessageBoxButton.OKCancel, MessageBoxImage.Question);
        if (answer != MessageBoxResult.OK) return;
        updateState = "downloading"; updateDetail = T("Lade Update …", "Downloading update …"); ShowUpdateState();
        try
        {
            string staged = await Updates.Prepare(info, (done, total) => Dispatcher.BeginInvoke(() =>
            {
                updateDetail = total > 0 ? F("Lade Update … {0} %", "Downloading update … {0} %", done * 100 / total) : T("Lade Update …", "Downloading update …"); ShowUpdateState();
            }), CancellationToken.None);
            AppLog.Write("Update", "Installation von v" + info.Version + " gestartet");
            Updates.StartInstall(staged);
            Application.Current.Shutdown(); // the helper waits for this process to end normally
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or IOException or InvalidDataException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or System.Text.Json.JsonException or KeyNotFoundException)
        {
            updateState = "failed"; updateDetail = error.Message; ShowUpdateState();
            AppLog.Write("Fehler", "Update: " + error.Message);
        }
    }
    private void Position()
    {
        // Native cursor/monitor values are physical pixels; convert through this HWND's DPI.
        if (anchorMonitor == IntPtr.Zero) { GetCursorPos(out var point); anchorMonitor = MonitorFromPoint(point, 2); }
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(anchorMonitor, ref info)) return;
        var source = PresentationSource.FromVisual(this); var transform = source?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        var corner = transform.Transform(new Point(info.Work.Right, info.Work.Bottom));
        var start = transform.Transform(new Point(info.Work.Left, info.Work.Top));
        MaxHeight = Math.Max(180, corner.Y - start.Y - 16);
        Left = Math.Max(start.X + 8, corner.X - ActualWidth - 8);
        Top = Math.Max(start.Y + 8, corner.Y - ActualHeight - 8);
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
