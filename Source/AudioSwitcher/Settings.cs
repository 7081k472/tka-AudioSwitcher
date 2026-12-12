using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace Tka.AudioSwitcher;

public sealed record Favorite(string Id, string Name, Flow Flow);
public sealed record DeviceKey(string Id, Flow Flow);
public sealed record DeviceAlias(string Id, Flow Flow, string Name);
public sealed record CompanionPlacement(int X, int Y, double Width, double Height);
public sealed class Settings
{
    public int Schema { get; set; } = 3;
    public string Variant { get; set; } = "classic"; // spec 1.6.1: A is the default; a stored choice is kept
    public string Theme { get; set; } = "system";
    public string Language { get; set; } = "de";
    public string Density { get; set; } = "standard";
    public bool LinkCommunications { get; set; } = true;
    public bool MoveRunningApps { get; set; } = true;
    public bool GuardMicMute { get; set; }
    public bool AutoPriority { get; set; }
    public bool KeepOpen { get; set; }
    public double TextScale { get; set; } = 1;
    public bool CheckUpdates { get; set; } = true; // GitHub update check at most once a day (user request 2026-12-12)
    public DateTimeOffset? LastUpdateCheck { get; set; }
    public List<Favorite> Favorites { get; set; } = new();
    public List<DeviceKey> DeviceOrder { get; set; } = new();
    public List<DeviceAlias> Aliases { get; set; } = new();
    public Dictionary<string, CompanionPlacement> Windows { get; set; } = new();
    public void Normalize()
    {
        if (Schema < 1) throw new IOException(Loc.T("Ungültige Version der Einstellungsdatei.", "Invalid settings file version."));
        if (Schema > 3) throw new IOException("Diese Einstellungsdatei stammt aus einer neueren App-Version.");
        if ((Favorites ?? new()).Any(f => f is null || string.IsNullOrWhiteSpace(f.Id) || !Enum.IsDefined(f.Flow) ||
            string.IsNullOrWhiteSpace(f.Name) || f.Name.Length > 512 || f.Name.Any(char.IsControl)))
            throw new IOException(Loc.T("Ungültiger Favorit: Gerätename, Kennung oder Richtung prüfen. Die Datei bleibt unverändert.", "Invalid favorite: check the device name, ID or direction. The file remains unchanged."));
        if ((Aliases ?? new()).Any(a => a is null || string.IsNullOrWhiteSpace(a.Id) || !Enum.IsDefined(a.Flow) ||
            string.IsNullOrWhiteSpace(a.Name) || a.Name.Trim().Length > 80 || a.Name.Any(char.IsControl)))
            throw new IOException(Loc.T("Ungültiger eigener Gerätename. Die Datei bleibt unverändert.", "Invalid custom device name. The file remains unchanged."));
        Schema = 3;
        Variant = Variant == "quiet" ? "quiet" : "classic";
        Theme = Theme is "light" or "dark" ? Theme : "system";
        Language = Loc.Normalize(Language);
        Density = Density == "compact" ? "compact" : "standard";
        TextScale = TextScale is >= 0.8 and <= 2 ? TextScale : 1;
        Favorites = (Favorites ?? new()).Where(f => f is not null && !string.IsNullOrWhiteSpace(f.Id) && Enum.IsDefined(f.Flow))
            .DistinctBy(f => (f.Id, f.Flow)).ToList();
        DeviceOrder = (DeviceOrder ?? new()).Where(d => d is not null && !string.IsNullOrWhiteSpace(d.Id) && Enum.IsDefined(d.Flow)).DistinctBy(d => (d.Id, d.Flow)).ToList();
        Aliases = (Aliases ?? new()).Where(d => d is not null && !string.IsNullOrWhiteSpace(d.Id) && Enum.IsDefined(d.Flow) && !string.IsNullOrWhiteSpace(d.Name))
            .Select(d => d with { Name = d.Name.Trim()[..Math.Min(80, d.Name.Trim().Length)] }).DistinctBy(d => (d.Id, d.Flow)).ToList();
        Windows = (Windows ?? new()).Where(p => p.Key is "manual" or "changelog" && p.Value is not null && double.IsFinite(p.Value.Width) && double.IsFinite(p.Value.Height) && p.Value.Width is >= 300 and <= 6000 && p.Value.Height is >= 250 and <= 6000).ToDictionary(p => p.Key, p => p.Value);
    }
}
public sealed class SettingsStore
{
    public string Path { get; }
    public Settings Value { get; private set; } = new();
    public string? LoadError { get; private set; }
    public string? SaveError { get; private set; }
    public string? PersistenceError => LoadError ?? SaveError;
    private bool blocked;
    private string? fingerprint;
    private string? Fingerprint()
    {
        if (!File.Exists(Path)) return null;
        using var file = File.OpenRead(Path);
        return Convert.ToHexString(SHA256.HashData(file));
    }
    public SettingsStore(string path)
    {
        Path = path;
        try
        {
            if (File.Exists(path))
            {
                var bytes = File.ReadAllBytes(path);
                fingerprint = Convert.ToHexString(SHA256.HashData(bytes));
                using var reader = new StreamReader(new MemoryStream(bytes), detectEncodingFromByteOrderMarks: true);
                Value = JsonSerializer.Deserialize<Settings>(reader.ReadToEnd()) ?? throw new IOException(Loc.T("Leere Einstellungen.", "Empty settings."));
            }
            Value.Normalize();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        { LoadError = e.Message; blocked = true; Value = new(); }
    }
    public void Save()
    {
        var temporary = Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            if (blocked) throw new IOException(Loc.T("Einstellungen konnten nicht geladen werden. Datei unverändert erhalten: ", "Settings could not be loaded. File kept unchanged: ") + Path);
            Value.Normalize();
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            // Serialize cooperating writers. The short-lived sidecar is removed
            // by Windows on close, including abnormal process termination.
            using var saveLock = new FileStream(Path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            if (Fingerprint() != fingerprint)
                throw new IOException(Loc.T("Die Einstellungsdatei wurde inzwischen extern geändert. Änderungen bleiben erhalten. App neu starten, um den aktuellen Stand zu laden.", "The settings file was changed externally in the meantime. Changes are kept. Restart the app to load the current state."));
            var bytes = JsonSerializer.SerializeToUtf8Bytes(Value, new JsonSerializerOptions { WriteIndented = true });
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }
            File.Move(temporary, Path, true);
            fingerprint = Convert.ToHexString(SHA256.HashData(bytes));
            SaveError = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        { SaveError = e.Message; throw; }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
