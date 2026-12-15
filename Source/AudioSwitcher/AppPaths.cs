using System;
using System.IO;

namespace Tka.AudioSwitcher;

/// <summary>
/// Where the program and the user's data live (tka Build &amp; Release Spec 1.2, sections 2 and 5.6):
///  - Portable (ZIP): everything beside tka-AudioSwitcher.exe; settings and log stay in that folder.
///  - Installed: Setup installs to C:\Program Files\tka-AudioSwitcher (write-protected) and puts the marker file
///    tka-AudioSwitcher.installed there. Settings and log then live in %LOCALAPPDATA%\tka-AudioSwitcher; Setup and the
///    uninstaller never touch that folder. The marker is explicit, so this is never a silent fallback to another folder.
/// The manual is always Manual\ beside the EXE (Portable\Manual, or the installed copy's Manual\).
/// </summary>
public static class AppPaths
{
    public const string InstalledMarker = "tka-AudioSwitcher.installed";
    public const string SettingsFile = "tka-AudioSwitcher.json";
    public const string LogFile = "tka-AudioSwitcher.log";
    public static string ProgramRoot => AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    public static bool IsInstalled(string programRoot) => File.Exists(Path.Combine(programRoot, InstalledMarker));
    public static bool Installed { get; } = IsInstalled(ProgramRoot);
    /// <summary>Data folder of an installed copy; TKA_AUDIOSWITCHER_DATA_ROOT lets tests use a scratch folder.</summary>
    public static string InstalledDataRoot => Environment.GetEnvironmentVariable("TKA_AUDIOSWITCHER_DATA_ROOT") is { Length: > 0 } given
        ? Path.GetFullPath(given) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "tka-AudioSwitcher");
    public static string DataRoot => Installed ? InstalledDataRoot : ProgramRoot;
    public static string ManualRoot => Path.Combine(ProgramRoot, "Manual");
    /// <summary>Folder of the former per-user installer (0.3.16 and 0.3.17), whose settings lay beside the EXE.</summary>
    public static string FormerPerUserInstall => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "tka-AudioSwitcher");

    /// <summary>Installed copy: creates the data folder and, once, takes over the settings of the former per-user installation
    /// (copied, never moved). Returns true if settings were taken over.</summary>
    public static bool PrepareInstalledData(string dataRoot, string formerInstall, string programRoot)
    {
        Directory.CreateDirectory(dataRoot);
        string target = Path.Combine(dataRoot, SettingsFile), former = Path.Combine(formerInstall, SettingsFile);
        if (File.Exists(target) || !File.Exists(former)) return false;
        if (string.Equals(Path.GetFullPath(formerInstall).TrimEnd('\\'), Path.GetFullPath(programRoot).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return false;
        File.Copy(former, target, false);
        return true;
    }
}
