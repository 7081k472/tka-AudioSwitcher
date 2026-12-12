using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Tka.AudioSwitcher;

/// <summary>
/// UI languages (user decision 2026-12-12): German (default), English, Spanish, French, Portuguese, Chinese (Simplified), Japanese.
/// Code keeps the German and English text side by side (T(de, en)); the other languages come from the embedded Strings.json,
/// keyed by the English text. A missing translation falls back to English and is recorded for the self-test.
/// </summary>
public static class Loc
{
    public static readonly (string Code, string Name)[] Languages =
    {
        ("de", "Deutsch"), ("en", "English"), ("es", "Español"), ("fr", "Français"), ("pt", "Português"), ("zh", "中文（简体）"), ("ja", "日本語"),
    };
    public static IEnumerable<string> Codes => Languages.Select(l => l.Code);
    public static string Normalize(string? code) => Languages.Any(l => l.Code == code) ? code! : "de";
    /// <summary>Language of messages created outside a window (services, tray); kept in step with the settings.</summary>
    public static string Current { get; set; } = "de";
    public static readonly HashSet<string> Missing = new();
    private static readonly Dictionary<string, Dictionary<string, string>> Table = Load();
    public static IReadOnlyCollection<string> Keys => Table.Keys;
    private static Dictionary<string, Dictionary<string, string>> Load()
    {
        using var stream = Theme.Resource("Strings.json");
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream) ?? new();
    }
    public static string T(string language, string de, string en)
    {
        if (language == "de") return de;
        if (language == "en") return en;
        if (Table.TryGetValue(en, out var row) && row.TryGetValue(language, out var text) && text.Length > 0) return text;
        lock (Missing) Missing.Add(language + ": " + en);
        return en;
    }
    public static string T(string de, string en) => T(Current, de, en);
    /// <summary>Translated pattern with {0}, {1} … placeholders (counts, names).</summary>
    public static string F(string language, string de, string en, params object[] values) => string.Format(CultureInfo.InvariantCulture, T(language, de, en), values);
    /// <summary>File suffix of the manual and changelog: index-&lt;code&gt;.html, CHANGELOG.&lt;code&gt;.txt (English: index.html).</summary>
    public static string ManualFile(string language) => Normalize(language) == "en" ? "index.html" : $"index-{Normalize(language)}.html";
    public static CultureInfo Culture(string language) => CultureInfo.GetCultureInfo(Normalize(language) switch { "zh" => "zh-Hans", "pt" => "pt-PT", var code => code });
}
