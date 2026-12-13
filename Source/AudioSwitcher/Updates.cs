using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Tka.AudioSwitcher;

/// <summary>A newer release on GitHub with its in-app update package.</summary>
public sealed record UpdateInfo(string Version, string Tag, string PageUrl, string AssetName, string AssetUrl, long Bytes, string? Sha256, string? ShaUrl);

/// <summary>
/// Updates from GitHub Releases (user request 2026-12-12, same procedure as tka-Scribe):
///  1. ask the GitHub API for the latest stable release of <see cref="Repository"/> (only this request leaves the PC);
///  2. on the user's click download the asset tka-AudioSwitcher-&lt;version&gt;-Portable-x64.zip (older releases: &lt;stem&gt;-Update.zip;
///     both hold the Portable program files, never settings or log)
///     and check it against the SHA-256 that GitHub publishes for the asset (or a &lt;asset&gt;.sha256 file);
///  3. extract it to %TEMP%\tka-AudioSwitcher-update\&lt;version&gt; and start the NEW program from there with --apply-update;
///     the running app then ends normally (nothing is killed);
///  4. the helper waits for the old process, moves every program file it replaces to Portable\.update-previous, copies the new files in
///     and starts the AudioSwitcher again; on any failure the previous files are put back;
///  5. the new version removes .update-previous and the download two minutes after it started.
/// Personal files beside the EXE (tka-AudioSwitcher.json, the log, the startup shortcut) are never part of the package and stay untouched.
/// </summary>
public static class Updates
{
    public const string Repository = "7081k472/tka-AudioSwitcher";
    /// <summary>Since 0.3.17 the update is the normal portable download tka-AudioSwitcher-&lt;version&gt;-Portable-x64.zip (user request 2026-12-13:
    /// the release lists only Setup and Portable). Releases up to 0.3.17 also carried &lt;stem&gt;-Update.zip, still accepted as a fallback.</summary>
    public const string PortableSuffix = "-Portable-x64.zip";
    public const string AssetSuffix = "-Update.zip";
    public const string PreviousFolder = ".update-previous";
    internal static string ApiBase = "https://api.github.com";
    /// <summary>Files the user owns; an update package that contains one of them is refused.</summary>
    public static readonly string[] PersonalFiles = { "tka-AudioSwitcher.json", "tka-AudioSwitcher.log", "tka-AudioSwitcher.log.1", "startup-checkpoints.log", ".diagnostics" };
    public static string StagingRoot => Path.Combine(Path.GetTempPath(), "tka-AudioSwitcher-update");
    public static string PortableRoot => AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    /// <summary>"v0.3.16.0" is newer than "0.3.15.0"; anything that is not a plain version number is never newer.</summary>
    public static bool Newer(string candidate, string current) =>
        System.Version.TryParse(candidate.TrimStart('v', 'V'), out var a) && System.Version.TryParse(current.TrimStart('v', 'V'), out var b) && a > b;

    private static HttpClient Client() => new(new SocketsHttpHandler { AllowAutoRedirect = true, MaxAutomaticRedirections = 5, ConnectTimeout = TimeSpan.FromSeconds(20) }) { Timeout = Timeout.InfiniteTimeSpan };
    private static HttpRequestMessage Request(string url, bool json)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("tka-AudioSwitcher-update-check");
        if (json) request.Headers.Accept.ParseAdd("application/vnd.github+json");
        return request;
    }

    /// <summary>The latest published release (GitHub leaves out drafts and pre-releases), or null when it is not newer than this build.</summary>
    public static async Task<UpdateInfo?> Latest(CancellationToken token)
    {
        using var http = Client(); http.Timeout = TimeSpan.FromSeconds(30);
        using var response = await http.SendAsync(Request($"{ApiBase}/repos/{Repository}/releases/latest", true), token);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null; // no release published yet
        response.EnsureSuccessStatusCode();
        var info = Parse(await response.Content.ReadAsStringAsync(token));
        return info is not null && Newer(info.Version, Theme.Version) ? info : null;
    }

    public static UpdateInfo? Parse(string json)
    {
        using var document = JsonDocument.Parse(json); var root = document.RootElement;
        string tag = root.GetProperty("tag_name").GetString() ?? ""; string version = tag.TrimStart('v', 'V');
        if (!System.Version.TryParse(version, out _)) return null;
        string page = root.TryGetProperty("html_url", out var html) ? html.GetString() ?? "" : "";
        JsonElement? asset = null, legacy = null; string? shaUrl = null;
        foreach (var a in root.GetProperty("assets").EnumerateArray())
        {
            string name = a.GetProperty("name").GetString() ?? "";
            if (name.Equals($"tka-AudioSwitcher-{version}{PortableSuffix}", StringComparison.OrdinalIgnoreCase)) asset = a;
            else if (name.EndsWith(AssetSuffix, StringComparison.OrdinalIgnoreCase) && name.Contains("v" + version + "-", StringComparison.OrdinalIgnoreCase)) legacy = a;
        }
        asset ??= legacy;
        if (asset is not { } chosen) return null;
        string assetName = chosen.GetProperty("name").GetString()!;
        foreach (var a in root.GetProperty("assets").EnumerateArray())
            if (a.GetProperty("name").GetString() == assetName + ".sha256") shaUrl = a.GetProperty("browser_download_url").GetString();
        string? sha = chosen.TryGetProperty("digest", out var digest) && digest.GetString() is { } d && d.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? d[7..].ToLowerInvariant() : null;
        return new(version, tag, page, assetName, chosen.GetProperty("browser_download_url").GetString()!, chosen.GetProperty("size").GetInt64(), sha, shaUrl);
    }

    /// <summary>Downloads and checks the update; returns the staging folder with Portable\ and update.json.</summary>
    public static async Task<string> Prepare(UpdateInfo info, Action<long, long>? progress, CancellationToken token)
    {
        using var http = Client();
        string? expected = info.Sha256;
        if (expected is null && info.ShaUrl is not null)
        {
            using var r = await http.SendAsync(Request(info.ShaUrl, false), token); r.EnsureSuccessStatusCode();
            expected = (await r.Content.ReadAsStringAsync(token)).Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToLowerInvariant();
        }
        if (expected is not { Length: 64 }) throw new InvalidDataException(Loc.T("Die Veröffentlichung nennt keine SHA-256-Prüfsumme; das Update wird nicht installiert.", "The release publishes no SHA-256 checksum, so the update is not installed."));
        string folder = Path.Combine(StagingRoot, info.Version); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder);
        string zip = Path.Combine(StagingRoot, info.AssetName);
        try
        {
            using (var response = await http.SendAsync(Request(info.AssetUrl, false), HttpCompletionOption.ResponseHeadersRead, token))
            {
                response.EnsureSuccessStatusCode(); long total = response.Content.Headers.ContentLength ?? info.Bytes;
                await using var input = await response.Content.ReadAsStreamAsync(token);
                await using var output = new FileStream(zip, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, true);
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var buffer = new byte[1 << 20]; long done = 0; int read;
                while ((read = await input.ReadAsync(buffer, token)) > 0) { await output.WriteAsync(buffer.AsMemory(0, read), token); hash.AppendData(buffer, 0, read); done += read; progress?.Invoke(done, total); }
                if (Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant() != expected)
                    throw new InvalidDataException(Loc.T("Das geladene Update passt nicht zur veröffentlichten Prüfsumme und wird nicht installiert.", "The downloaded update does not match its published checksum and is not installed."));
            }
            ZipFile.ExtractToDirectory(zip, folder); // refuses entries that would land outside the folder
            Check(folder, info.Version);
            return folder;
        }
        catch { try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } throw; }
        finally { try { File.Delete(zip); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    /// <summary>The package holds this version's program and no personal file.</summary>
    public static void Check(string folder, string version)
    {
        string program = Path.Combine(folder, "Portable");
        if (!File.Exists(Path.Combine(program, "tka-AudioSwitcher.exe"))) throw new InvalidDataException(Loc.T("Das Update-Paket ist unvollständig.", "The update package is incomplete."));
        if (PackageVersion(folder) != version) throw new InvalidDataException(Loc.T("Das Update-Paket enthält eine andere Version als die Veröffentlichung.", "The update package holds another version than the release."));
        if (Directory.EnumerateFiles(program, "*", SearchOption.AllDirectories).Any(f => PersonalFiles.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)))
            throw new InvalidDataException(Loc.T("Das Update-Paket enthält persönliche Dateien und wird nicht installiert.", "The update package contains personal files and is not installed."));
    }

    /// <summary>Version of the package: update.json of the old -Update.zip, otherwise the file version of the packaged EXE (Portable ZIP).</summary>
    public static string? PackageVersion(string folder)
    {
        string manifest = Path.Combine(folder, "update.json");
        if (File.Exists(manifest)) { using var document = JsonDocument.Parse(File.ReadAllText(manifest)); return document.RootElement.GetProperty("version").GetString(); }
        string exe = Path.Combine(folder, "Portable", "tka-AudioSwitcher.exe");
        return File.Exists(exe) && System.Version.TryParse(FileVersionInfo.GetVersionInfo(exe).FileVersion, out var v) ? v.ToString() : null;
    }

    /// <summary>Starts the new program as the installer; the caller then ends normally. The helper waits until this process has ended.</summary>
    public static void StartInstall(string staged)
    {
        var info = new ProcessStartInfo(Path.Combine(staged, "Portable", "tka-AudioSwitcher.exe")) { UseShellExecute = false, WorkingDirectory = staged };
        foreach (string arg in new[] { "--apply-update", Environment.ProcessId.ToString(), staged, PortableRoot }) info.ArgumentList.Add(arg);
        Process.Start(info)?.Dispose();
    }

    /// <summary>--apply-update &lt;pid&gt; &lt;staged folder&gt; &lt;portable folder&gt;: runs from the staged copy, without tray or window.</summary>
    public static int Apply(string[] args)
    {
        int at = Array.IndexOf(args, "--apply-update");
        string staged = args[at + 2], portable = args[at + 3], log = Path.Combine(staged, "update.log");
        Loc.Current = LanguageOf(portable);
        void Log(string text) { try { File.AppendAllText(log, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}\n"); } catch (IOException) { } }
        try
        {
            Log("waiting for the running app (process " + args[at + 1] + ")");
            try { using var old = Process.GetProcessById(int.Parse(args[at + 1])); if (!old.WaitForExit(TimeSpan.FromMinutes(2))) throw new TimeoutException(Loc.T("Der AudioSwitcher wurde nicht innerhalb von zwei Minuten beendet.", "The AudioSwitcher did not end within two minutes.")); }
            catch (ArgumentException) { } // already ended
            ApplyFiles(Path.Combine(staged, "Portable"), portable); Log("installed");
            try { if (UpdateInstalledVersion(portable, PackageVersion(staged))) Log("installer entry updated"); }
            catch (Exception fault) { Log("installer entry not updated: " + fault.Message); }
            if (Environment.GetEnvironmentVariable("TKA_AUDIOSWITCHER_UPDATE_NO_RESTART") != "1")
                Process.Start(new ProcessStartInfo(Path.Combine(portable, "tka-AudioSwitcher.exe")) { UseShellExecute = false, WorkingDirectory = portable })?.Dispose();
            return 0;
        }
        catch (Exception fault)
        {
            Log("failed: " + fault);
            System.Windows.MessageBox.Show(Loc.F(Loc.Current, "Das Update konnte nicht installiert werden:\n{0}\n\nDie bisherige Version bleibt erhalten und startet wieder.", "The update could not be installed:\n{0}\n\nThe previous version is kept and starts again.", fault.Message),
                "tka-AudioSwitcher", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            try { Process.Start(new ProcessStartInfo(Path.Combine(portable, "tka-AudioSwitcher.exe")) { UseShellExecute = false, WorkingDirectory = portable })?.Dispose(); } catch (Exception) { }
            return 1;
        }
    }

    /// <summary>Uninstall entry of the x64 installer (Installer/tka-AudioSwitcher.iss, per user, AppId below).</summary>
    public const string InstallerKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\tka-AudioSwitcher_is1";

    /// <summary>If this folder was installed with the x64 installer, "Installed apps" shows the new version after an in-app update.</summary>
    public static bool UpdateInstalledVersion(string portable, string? version, string key = InstallerKey)
    {
        if (string.IsNullOrEmpty(version)) return false;
        using var entry = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(key, writable: true);
        if (entry?.GetValue("InstallLocation") is not string location) return false;
        if (!string.Equals(Path.GetFullPath(location).TrimEnd('\\'), Path.GetFullPath(portable).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return false;
        entry.SetValue("DisplayVersion", version); return true;
    }

    private static string LanguageOf(string portable)
    {
        try { using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(portable, "tka-AudioSwitcher.json"))); return Loc.Normalize(document.RootElement.GetProperty("Language").GetString()); }
        catch (Exception) { return "de"; }
    }

    /// <summary>Replaces the program files in <paramref name="portable"/> with those in <paramref name="incoming"/>.
    /// Replaced files go to .update-previous; on any failure they are put back. Files not in the package (settings, log) stay.</summary>
    public static void ApplyFiles(string incoming, string portable)
    {
        if (!Directory.Exists(incoming)) throw new InvalidDataException(Loc.T("Das Update-Paket ist unvollständig.", "The update package is incomplete."));
        string previous = Path.Combine(portable, PreviousFolder);
        if (Directory.Exists(previous)) Directory.Delete(previous, true);
        var files = Directory.GetFiles(incoming, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(incoming, f)).ToList();
        if (files.Any(f => PersonalFiles.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))) throw new InvalidDataException(Loc.T("Das Update-Paket enthält persönliche Dateien und wird nicht installiert.", "The update package contains personal files and is not installed."));
        var moved = new System.Collections.Generic.List<string>(); var added = new System.Collections.Generic.List<string>();
        try
        {
            foreach (string relative in files)
            {
                string target = Path.Combine(portable, relative), backup = Path.Combine(previous, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (File.Exists(target)) { Directory.CreateDirectory(Path.GetDirectoryName(backup)!); Retry(() => File.Move(target, backup)); moved.Add(relative); } // the old process may need a moment to release its files
                else added.Add(relative);
                File.Copy(Path.Combine(incoming, relative), target, false);
            }
        }
        catch
        {
            foreach (string relative in added) try { File.Delete(Path.Combine(portable, relative)); } catch (Exception) { }
            foreach (string relative in moved) try { string target = Path.Combine(portable, relative); if (File.Exists(target)) File.Delete(target); File.Move(Path.Combine(previous, relative), target); } catch (Exception) { }
            throw;
        }
    }

    private static void Retry(Action action) { for (int i = 0; ; i++) { try { action(); return; } catch (Exception) when (i < 20) { Thread.Sleep(500); } } }

    /// <summary>After a successful start of the new version: remove the replaced files and the download.</summary>
    public static void CleanUpLater()
    {
        string previous = Path.Combine(PortableRoot, PreviousFolder);
        if (!Directory.Exists(previous)) return; // only right after an update
        AppLog.Write("Update", "Installiert: v" + Theme.Version);
        Task.Delay(TimeSpan.FromMinutes(2)).ContinueWith(_ =>
        {
            foreach (string folder in new[] { previous, StagingRoot })
                try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch (Exception fault) when (fault is IOException or UnauthorizedAccessException) { }
        }, TaskScheduler.Default);
    }

    public static bool IsRepository(string value) => Regex.IsMatch(value, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$");
}
