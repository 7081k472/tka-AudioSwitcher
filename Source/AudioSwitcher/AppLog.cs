using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tka.AudioSwitcher;

/// <summary>
/// Small local diagnostic log beside the EXE: one line per entry with time and version,
/// at most <see cref="MaxBytes"/> per file plus one previous file. Contains only device names,
/// endpoint IDs and error texts – no audio content. Writing never disturbs the app:
/// without <see cref="Initialize"/> (tests) or without write access nothing is written.
/// </summary>
public static class AppLog
{
    public const long MaxBytes = 1024 * 1024;
    public const int RecentCount = 20;
    public sealed record Entry(DateTimeOffset Time, string Category, string Message);
    private static readonly object gate = new();
    private static readonly LinkedList<Entry> recent = new();
    private static string? path;
    private static string version = "";
    /// <summary>Categories shown in the settings history (automatic actions only).</summary>
    public static readonly string[] AutomaticCategories = { "Automatik", "Stummschutz" };

    public static string? FilePath { get { lock (gate) return path; } }

    public static void Initialize(string file, string appVersion)
    {
        lock (gate)
        {
            path = file; version = appVersion; recent.Clear();
            try
            {
                // Show earlier automatic actions after a restart, too.
                foreach (var line in new[] { file + ".1", file }.Where(File.Exists).SelectMany(File.ReadLines))
                    if (Parse(line) is Entry entry && AutomaticCategories.Contains(entry.Category)) Remember(entry);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    public static void Write(string category, string message)
    {
        var entry = new Entry(DateTimeOffset.Now, category, message.Replace('\r', ' ').Replace('\n', ' '));
        lock (gate)
        {
            if (AutomaticCategories.Contains(category)) Remember(entry);
            if (path is null) return;
            try
            {
                var info = new FileInfo(path);
                if (info.Exists && info.Length >= MaxBytes) File.Move(path, path + ".1", true);
                File.AppendAllText(path, $"{entry.Time:yyyy-MM-dd HH:mm:ss zzz}\tv{version}\t{entry.Category}\t{entry.Message}{Environment.NewLine}");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    public static void Error(Exception error) => Write("Fehler", error.ToString());

    /// <summary>Most recent automatic actions, newest first.</summary>
    public static IReadOnlyList<Entry> Recent() { lock (gate) return recent.Reverse().ToList(); }

    private static void Remember(Entry entry)
    {
        recent.AddLast(entry);
        while (recent.Count > RecentCount) recent.RemoveFirst();
    }

    internal static Entry? Parse(string line)
    {
        var parts = line.Split('\t', 4);
        if (parts.Length != 4 || !DateTimeOffset.TryParseExact(parts[0], "yyyy-MM-dd HH:mm:ss zzz", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var time)) return null;
        return new Entry(time, parts[2], parts[3]);
    }

    /// <summary>For tests: forget the file and in-memory history.</summary>
    internal static void Reset() { lock (gate) { path = null; recent.Clear(); } }
}
