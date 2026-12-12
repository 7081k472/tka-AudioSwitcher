using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Tka.AudioSwitcher;

public static class DeviceArrangement
{
    // Names are labels, not hardware identities. Reassignment is an explicit
    // user action and revalidates both source and target against current devices.
    public static void ReassignFavorite(Settings settings, Favorite favorite, Endpoint target, IReadOnlyList<Endpoint> connected)
    {
        int index = settings.Favorites.FindIndex(f => f.Id == favorite.Id && f.Flow == favorite.Flow);
        var current = connected.FirstOrDefault(d => d.Id == target.Id && d.Flow == target.Flow);
        if (index < 0 || favorite.Flow != target.Flow || current is null || IsFavorite(settings, target) ||
            connected.Any(d => d.Id == favorite.Id && d.Flow == favorite.Flow))
            throw new InvalidOperationException(Loc.T("Favorit oder Geräteverbindung hat sich geändert. Bitte die Liste erneut prüfen.", "The favorite or device connection has changed. Please check the list again."));
        var alias = settings.Aliases.FirstOrDefault(a => a.Id == favorite.Id && a.Flow == favorite.Flow);
        settings.Favorites[index] = new(target.Id, current.Name, target.Flow);
        settings.DeviceOrder.RemoveAll(k => k.Id == target.Id && k.Flow == target.Flow);
        settings.DeviceOrder = settings.DeviceOrder.Select(k => k.Id == favorite.Id && k.Flow == favorite.Flow ? k with { Id = target.Id } : k).ToList();
        settings.Aliases.RemoveAll(a => a.Flow == target.Flow && (a.Id == favorite.Id || alias is not null && a.Id == target.Id));
        if (alias is not null) settings.Aliases.Add(alias with { Id = target.Id });
    }
    public static string Name(Settings settings, Endpoint device) => settings.Aliases.FirstOrDefault(a => a.Id == device.Id && a.Flow == device.Flow)?.Name ?? device.Name;
    public static bool IsFavorite(Settings settings, Endpoint device) => settings.Favorites.Any(f => f.Id == device.Id && f.Flow == device.Flow);
    public static List<Endpoint> Ordered(Settings settings, IEnumerable<Endpoint> devices, Flow flow) => devices.Where(d => d.Flow == flow)
        .OrderByDescending(d => IsFavorite(settings, d))
        .ThenBy(d => { var index = settings.DeviceOrder.FindIndex(k => k.Id == d.Id && k.Flow == flow); return index < 0 ? int.MaxValue : index; })
        .ThenBy(d => Name(settings, d), StringComparer.CurrentCultureIgnoreCase).ToList();
    public static bool Move(Settings settings, IReadOnlyList<Endpoint> devices, Endpoint device, int delta)
    {
        var group = Ordered(settings, devices, device.Flow).Where(d => IsFavorite(settings, d) == IsFavorite(settings, device)).ToList();
        int index = group.FindIndex(d => d.Id == device.Id);
        if (index < 0 || index + delta < 0 || index + delta >= group.Count) return false;
        return MoveTo(settings, devices, device, group[index + delta]);
    }
    public static bool MoveTo(Settings settings, IReadOnlyList<Endpoint> devices, Endpoint device, Endpoint target)
    {
        if (device.Flow != target.Flow || device.Id == target.Id || IsFavorite(settings, device) != IsFavorite(settings, target)) return false;
        var ordered = Ordered(settings, devices, device.Flow);
        int from = ordered.FindIndex(d => d.Id == device.Id), to = ordered.FindIndex(d => d.Id == target.Id);
        if (from < 0 || to < 0) return false;
        ordered.RemoveAt(from); ordered.Insert(to, device);
        // Keep unplugged IDs in the stored sequence; replace only slots for known rows.
        var known = ordered.Select(d => d.Id).ToHashSet(StringComparer.Ordinal);
        var stored = settings.DeviceOrder.Where(k => k.Flow == device.Flow).Select(k => k.Id).ToList();
        var queue = new Queue<string>(ordered.Select(d => d.Id));
        var sequence = new List<string>();
        foreach (var id in stored) sequence.Add(known.Contains(id) && queue.Count > 0 ? queue.Dequeue() : id);
        while (queue.Count > 0) sequence.Add(queue.Dequeue());
        settings.DeviceOrder.RemoveAll(k => k.Flow == device.Flow);
        settings.DeviceOrder.AddRange(sequence.Distinct().Select(id => new DeviceKey(id, device.Flow)));
        return true;
    }
}
public enum DeviceKind { Generic, Speaker, Headphones, Headset, Monitor, Microphone, Camera, Digital, Line, Network }
public static class DeviceGlyph
{
    public static DeviceKind Detect(Endpoint device)
    {
        string name = device.Name.ToLowerInvariant();
        bool Has(params string[] words) => words.Any(name.Contains);
        if (device.Flow == Flow.Input && Has("webcam", "camera", "kamera", "brio", "c920", "c922", "c930", "insta360")) return DeviceKind.Camera;
        var physical = device.FormFactor switch { 0 => DeviceKind.Network, 1 => DeviceKind.Speaker, 2 => DeviceKind.Line, 3 => DeviceKind.Headphones, 4 => DeviceKind.Microphone, 5 or 6 => DeviceKind.Headset, 7 or 8 => DeviceKind.Digital, 9 => DeviceKind.Monitor, _ => DeviceKind.Generic };
        if (physical != DeviceKind.Generic) return physical;
        if (Has("headset", "hands-free", "freisprech")) return DeviceKind.Headset;
        if (Has("headphone", "kopfhörer", "earphone", "earbud", "airpods")) return DeviceKind.Headphones;
        if (Has("spdif", "s/pdif", "digital", "optical")) return DeviceKind.Digital;
        if (device.Flow == Flow.Output && Has("hdmi", "displayport", "monitor", "display audio")) return DeviceKind.Monitor;
        if (Has("microphone", "mikrofon")) return DeviceKind.Microphone;
        if (Has("speaker", "lautsprecher")) return DeviceKind.Speaker;
        if (Has("line in", "line out", "line-in", "line-out")) return DeviceKind.Line;
        return DeviceKind.Generic;
    }
    /// <summary>Filled supplement icons (Design/app-icons, ICON-RULES section 4), colored by the row's role.</summary>
    public static FrameworkElement Create(Endpoint device, string role, bool filled = false) => Theme.Icon(Detect(device) switch
    {
        DeviceKind.Speaker => "device-speaker", DeviceKind.Headphones => "device-headphones", DeviceKind.Headset => "device-headset",
        DeviceKind.Monitor => "device-monitor", DeviceKind.Microphone => "device-microphone", DeviceKind.Camera => "device-camera",
        DeviceKind.Digital => "device-digital", DeviceKind.Line => "device-line", DeviceKind.Network => "device-network", _ => "device-generic"
    }, role, 20, filled);}
