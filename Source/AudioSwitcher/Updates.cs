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

/// <summary>A newer release on GitHub with the file this copy updates from, and the release's change list.</summary>
public sealed record UpdateInfo(string Version, string Tag, string PageUrl, string AssetName, string AssetUrl, long Bytes, string? Sha256, bool IsSetup, System.Collections.Generic.IReadOnlyList<string> Changes);

/// <summary>
/// Incremental in-app update from GitHub Releases (tka Build &amp; Release Spec 1.2, 5.5). It uses only the two files of the release itself:
///  1. ask the GitHub API for the latest stable release of <see cref="Repository"/> (only this request leaves the PC);
///  2. on the user's click (after showing the release's changes) download
///     - the portable copy: tka-AudioSwitcher-v&lt;version&gt;-Portable-x64.zip (Portable\ with program and Manual\, never settings or log),
///     - the installed copy (marker file, see <see cref="AppPaths"/>): tka-AudioSwitcher-v&lt;version&gt;-Setup-x64.exe,
///     and check it against the SHA-256 that GitHub publishes for the asset; a broken or foreign file is refused, the old version stays;
///  3. portable: extract to %TEMP%\tka-AudioSwitcher-update\&lt;version&gt; and start the NEW program from there with --apply-update;
///     installed: start a copy of the current program from %TEMP% with --apply-setup; the running app then ends normally (nothing is killed);
///  4. portable: the helper waits for the old process, moves every program file it replaces or that no longer belongs to the program to
///     Portable\.update-previous, copies the new files in and starts the AudioSwitcher again; on any failure the previous files are put back.
///     installed: the helper waits for the old process, runs the Setup silently (Windows asks for administrator rights) and starts the app again;
///  5. the new version removes .update-previous and the download two minutes after it started.
/// Personal files (tka-AudioSwitcher.json, the log, the startup shortcut) are never part of a package and stay untouched.
/// </summary>
public static class Updates
{
    public const string Repository = "7081k472/tka-AudioSwitcher";
    /// <summary>GitHub file names carry only the version (spec 7): tka-AudioSwitcher-v&lt;version&gt;-Portable-x64.zip / -Setup-x64.exe.</summary>
    public const string PortableSuffix = "-Portable-x64.zip";
    public const string SetupSuffix = "-Setup-x64.exe";
    public static string PortableAsset(string version) => $"tka-AudioSwitcher-v{version}{PortableSuffix}";
    public static string SetupAsset(string version) => $"tka-AudioSwitcher-v{version}{SetupSuffix}";
    public const string PreviousFolder = ".update-previous";
    internal static string ApiBase = "https://api.github.com";
    /// <summary>Files the user owns; an update package that contains one of them is refused.</summary>
    /// The installer's marker is listed too: a portable package must never switch a copy to the installed layout.
    public static readonly string[] PersonalFiles = { "tka-AudioSwitcher.json", "tka-AudioSwitcher.log", "tka-AudioSwitcher.log.1", "startup-checkpoints.log", ".diagnostics", AppPaths.InstalledMarker };
    public static string StagingRoot => Path.Combine(Path.GetTempPath(), "tka-AudioSwitcher-update");
    public static string PortableRoot => AppPaths.ProgramRoot;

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
        var info = Parse(await response.Content.ReadAsStringAsync(token), AppPaths.Installed);
        return info is not null && Newer(info.Version, Theme.Version) ? info : null;
    }

    /// <summary>Reads a GitHub release: the Setup for an installed copy, otherwise the Portable ZIP; null if that file is missing.</summary>
    public static UpdateInfo? Parse(string json, bool installed = false)
    {
        using var document = JsonDocument.Parse(json); var root = document.RootElement;
        string tag = root.GetProperty("tag_name").GetString() ?? ""; string version = tag.TrimStart('v', 'V');
        if (!System.Version.TryParse(version, out _)) return null;
        string page = root.TryGetProperty("html_url", out var html) ? html.GetString() ?? "" : "";
        string wanted = installed ? SetupAsset(version) : PortableAsset(version);
        JsonElement? asset = null;
        foreach (var a in root.GetProperty("assets").EnumerateArray())
            if (string.Equals(a.GetProperty("name").GetString(), wanted, StringComparison.OrdinalIgnoreCase)) asset = a;
        if (asset is not { } chosen) return null;
        string? sha = chosen.TryGetProperty("digest", out var digest) && digest.GetString() is { } d && d.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? d[7..].ToLowerInvariant() : null;
        string body = root.TryGetProperty("body", out var text) ? text.GetString() ?? "" : "";
        return new(version, tag, page, chosen.GetProperty("name").GetString()!, chosen.GetProperty("browser_download_url").GetString()!, chosen.GetProperty("size").GetInt64(), sha, installed, Changes(body));
    }

    /// <summary>The "- " bullets of the release text's "## Changes" section (the changelog block of the version).</summary>
    public static System.Collections.Generic.List<string> Changes(string body)
    {
        var items = new System.Collections.Generic.List<string>(); bool inside = false;
        foreach (string raw in body.Replace("\r", "").Split('\n'))
        {
            string line = raw.Trim();
            if (line.StartsWith("## ", StringComparison.Ordinal)) { inside = line.Equals("## Changes", StringComparison.OrdinalIgnoreCase); continue; }
            if (inside && line.StartsWith("- ", StringComparison.Ordinal) && line.Length > 2) items.Add(line[2..]);
        }
        return items;
    }

    /// <summary>Downloads and checks the update. Portable: returns the staging folder with Portable\. Installed: returns the checked Setup file.</summary>
    public static async Task<string> Prepare(UpdateInfo info, Action<long, long>? progress, CancellationToken token)
    {
        using var http = Client();
        string? expected = info.Sha256;
        if (expected is not { Length: 64 }) throw new InvalidDataException(Loc.T("Die Veröffentlichung nennt keine SHA-256-Prüfsumme; das Update wird nicht installiert.", "The release publishes no SHA-256 checksum, so the update is not installed."));
        string folder = Path.Combine(StagingRoot, info.Version); if (Directory.Exists(folder)) Directory.Delete(folder, true); Directory.CreateDirectory(folder);
        string zip = info.IsSetup ? Path.Combine(folder, info.AssetName) : Path.Combine(StagingRoot, info.AssetName);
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
            if (info.IsSetup) { CheckSetup(zip, info.Version); return zip; } // kept: it is what the helper runs
            ZipFile.ExtractToDirectory(zip, folder); // refuses entries that would land outside the folder
            Check(folder, info.Version);
            return folder;
        }
        catch { try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } throw; }
        finally { if (!info.IsSetup) try { File.Delete(zip); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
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

    /// <summary>The downloaded Setup carries the release's version (Inno Setup VersionInfoVersion).</summary>
    public static void CheckSetup(string setup, string version)
    {
        string? found = System.Version.TryParse(FileVersionInfo.GetVersionInfo(setup).FileVersion, out var v) ? v.ToString() : null;
        if (found != version) throw new InvalidDataException(Loc.T("Das Update-Paket enthält eine andere Version als die Veröffentlichung.", "The update package holds another version than the release."));
    }

    /// <summary>Version of the package: the file version of the packaged EXE (Portable ZIP).</summary>
    public static string? PackageVersion(string folder)
    {
        string exe = Path.Combine(folder, "Portable", "tka-AudioSwitcher.exe");
        return File.Exists(exe) && System.Version.TryParse(FileVersionInfo.GetVersionInfo(exe).FileVersion, out var v) ? v.ToString() : null;
    }

    /// <summary>Starts the helper; the caller then ends normally. The helper waits until this process has ended.
    /// Portable: the NEW program from the staging folder. Installed: a copy of the CURRENT program in %TEMP% that runs the checked Setup.</summary>
    public static void StartInstall(string staged)
    {
        ProcessStartInfo info;
        if (File.Exists(staged))
        {
            string helper = Path.Combine(StagingRoot, "helper-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(helper);
            foreach (string file in Directory.GetFiles(PortableRoot).Where(f => Path.GetExtension(f) is ".exe" or ".dll"))
                File.Copy(file, Path.Combine(helper, Path.GetFileName(file)));
            info = new ProcessStartInfo(Path.Combine(helper, "tka-AudioSwitcher.exe")) { UseShellExecute = false, WorkingDirectory = helper };
            foreach (string arg in new[] { "--apply-setup", Environment.ProcessId.ToString(), staged, PortableRoot }) info.ArgumentList.Add(arg);
        }
        else
        {
            info = new ProcessStartInfo(Path.Combine(staged, "Portable", "tka-AudioSwitcher.exe")) { UseShellExecute = false, WorkingDirectory = staged };
            foreach (string arg in new[] { "--apply-update", Environment.ProcessId.ToString(), staged, PortableRoot }) info.ArgumentList.Add(arg);
        }
        Process.Start(info)?.Dispose();
    }

    /// <summary>Setup arguments for the in-app update: silent, same folder, same install mode (all users below Program Files).</summary>
    public static string SetupArguments(string installFolder)
    {
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).TrimEnd('\\') + "\\";
        bool allUsers = Path.GetFullPath(installFolder).StartsWith(programFiles, StringComparison.OrdinalIgnoreCase);
        return $"/SILENT /SUPPRESSMSGBOXES /NORESTART {(allUsers ? "/ALLUSERS" : "/CURRENTUSER")} /DIR=\"{installFolder.TrimEnd('\\')}\"";
    }

    /// <summary>--apply-setup &lt;pid&gt; &lt;setup file&gt; &lt;install folder&gt;: waits for the app, runs the checked Setup, starts the app again.</summary>
    public static int ApplySetup(string[] args)
    {
        int at = Array.IndexOf(args, "--apply-setup");
        string setup = args[at + 2], install = args[at + 3], log = Path.Combine(Path.GetDirectoryName(setup)!, "update.log");
        Loc.Current = LanguageOf(AppPaths.InstalledDataRoot);
        void Log(string text) { try { File.AppendAllText(log, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}\n"); } catch (IOException) { } }
        try
        {
            Log("waiting for the running app (process " + args[at + 1] + ")");
            try { using var old = Process.GetProcessById(int.Parse(args[at + 1])); if (!old.WaitForExit(TimeSpan.FromMinutes(2))) throw new TimeoutException(Loc.T("Der AudioSwitcher wurde nicht innerhalb von zwei Minuten beendet.", "The AudioSwitcher did not end within two minutes.")); }
            catch (ArgumentException) { } // already ended
            // Setup asks Windows for administrator rights itself (UAC); declining keeps the installed version.
            using (var run = Process.Start(new ProcessStartInfo(setup, SetupArguments(install)) { UseShellExecute = true }))
            {
                run!.WaitForExit();
                Log("setup exit code " + run.ExitCode);
                if (run.ExitCode != 0) throw new InvalidOperationException(Loc.F(Loc.Current, "Setup endete mit Code {0}.", "Setup ended with code {0}.", run.ExitCode));
            }
            if (Environment.GetEnvironmentVariable("TKA_AUDIOSWITCHER_UPDATE_NO_RESTART") != "1")
                Process.Start(new ProcessStartInfo(Path.Combine(install, "tka-AudioSwitcher.exe")) { UseShellExecute = false, WorkingDirectory = install })?.Dispose();
            return 0;
        }
        catch (Exception fault)
        {
            Log("failed: " + fault);
            System.Windows.MessageBox.Show(Loc.F(Loc.Current, "Das Update konnte nicht installiert werden:\n{0}\n\nDie bisherige Version bleibt erhalten und startet wieder.", "The update could not be installed:\n{0}\n\nThe previous version is kept and starts again.", fault.Message),
                "tka-AudioSwitcher", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            try { Process.Start(new ProcessStartInfo(Path.Combine(install, "tka-AudioSwitcher.exe")) { UseShellExecute = false, WorkingDirectory = install })?.Dispose(); } catch (Exception) { }
            return 1;
        }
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

    private static string LanguageOf(string dataFolder)
    {
        try { using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(dataFolder, AppPaths.SettingsFile))); return Loc.Normalize(document.RootElement.GetProperty("Language").GetString()); }
        catch (Exception) { return "de"; }
    }

    /// <summary>Files that belong to the program (and are replaced or removed by an update): EXE and DLLs beside it, the factory settings,
    /// the license notices and the manual. Everything else beside the EXE belongs to the user and is never touched.</summary>
    public static bool IsProgramFile(string relative)
    {
        relative = relative.Replace('/', '\\');
        if (PersonalFiles.Contains(Path.GetFileName(relative), StringComparer.OrdinalIgnoreCase) || relative.StartsWith(PreviousFolder + "\\", StringComparison.OrdinalIgnoreCase)) return false;
        if (!relative.Contains('\\')) return Path.GetExtension(relative).ToLowerInvariant() is ".exe" or ".dll" || relative.Equals("tka-AudioSwitcher.default.json", StringComparison.OrdinalIgnoreCase);
        return relative.StartsWith("Manual\\", StringComparison.OrdinalIgnoreCase) || relative.StartsWith("Licenses\\", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Replaces the program files in <paramref name="portable"/> with those in <paramref name="incoming"/>.
    /// Replaced program files and program files that no longer belong to the program go to .update-previous (kept until the new
    /// version runs); on any failure they are put back. Files that are not program files (settings, log) stay untouched.</summary>
    public static void ApplyFiles(string incoming, string portable)
    {
        if (!Directory.Exists(incoming)) throw new InvalidDataException(Loc.T("Das Update-Paket ist unvollständig.", "The update package is incomplete."));
        string previous = Path.Combine(portable, PreviousFolder);
        if (Directory.Exists(previous)) Directory.Delete(previous, true);
        var files = Directory.GetFiles(incoming, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(incoming, f)).ToList();
        if (files.Any(f => PersonalFiles.Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))) throw new InvalidDataException(Loc.T("Das Update-Paket enthält persönliche Dateien und wird nicht installiert.", "The update package contains personal files and is not installed."));
        var stale = Directory.GetFiles(portable, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(portable, f))
            .Where(f => IsProgramFile(f) && !files.Contains(f, StringComparer.OrdinalIgnoreCase)).ToList();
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
            foreach (string relative in stale)
            {
                string target = Path.Combine(portable, relative), backup = Path.Combine(previous, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(backup)!); Retry(() => File.Move(target, backup)); moved.Add(relative);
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

    /// <summary>After a successful start of the new version: remove the replaced files (portable) and what the last update left in %TEMP%
    /// (download, Setup, helper). Only what exists at start is removed, so a download started meanwhile is not affected.</summary>
    public static void CleanUpLater()
    {
        string previous = Path.Combine(PortableRoot, PreviousFolder);
        var leftovers = new System.Collections.Generic.List<string>();
        if (Directory.Exists(previous)) leftovers.Add(previous);
        try { if (Directory.Exists(StagingRoot)) leftovers.AddRange(Directory.GetFileSystemEntries(StagingRoot)); } catch (Exception fault) when (fault is IOException or UnauthorizedAccessException) { }
        if (leftovers.Count == 0) return; // only right after an update
        if (Directory.Exists(previous)) AppLog.Write("Update", "Installiert: v" + Theme.Version);
        Task.Delay(TimeSpan.FromMinutes(2)).ContinueWith(_ =>
        {
            foreach (string item in leftovers)
                try { if (Directory.Exists(item)) Directory.Delete(item, true); else if (File.Exists(item)) File.Delete(item); } catch (Exception fault) when (fault is IOException or UnauthorizedAccessException) { }
        }, TaskScheduler.Default);
    }

    public static bool IsRepository(string value) => Regex.IsMatch(value, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$");
}
