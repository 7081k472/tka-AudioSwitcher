using System;
using System.Collections.Generic;
using System.Linq;

namespace Tka.AudioSwitcher;

/// <summary>
/// Opt-in automatic use of favorites by priority (their order in the list), per direction.
/// Acts only on changes observed while running, never on the initial state:
/// - a favorite becomes available that ranks above the current default → use it;
/// - the current default disappears → use the highest-ranked connected favorite.
/// A lower-ranked or non-favorite arrival changes nothing, so a deliberate manual choice
/// stays until the next arrival/removal.
/// </summary>
public sealed class AutoPriority
{
    private Dictionary<Flow, HashSet<string>>? known;
    private readonly Dictionary<Flow, string?> lastDefault = new();
    // Favorites that were connected and usable (Bluetooth-compatible) at the last check. A favorite
    // counts as arriving when it becomes usable - also when its endpoint appears in stages (a headset's
    // microphone often a moment after its speaker) or becomes compatible because the output moved.
    private readonly Dictionary<Flow, HashSet<string>> usable = new();
    // A freshly connected Bluetooth endpoint can reject the first switch while its audio link is
    // still being set up. Failed targets are retried for a short time until confirmed.
    private readonly Dictionary<Flow, (string Id, DateTimeOffset Until)> pending = new();
    public static readonly TimeSpan RetryWindow = TimeSpan.FromSeconds(20);
    // How long a newly usable favorite keeps its claim: Bluetooth headsets often need several seconds
    // (and several attempts) until Windows accepts them as default.
    public static readonly TimeSpan ArrivalWindow = RetryWindow;
    private readonly Dictionary<Flow, Dictionary<string, DateTimeOffset>> recent = new();
    // Recent arrivals that were already connected and only became usable (compatible with the output headset).
    private readonly Dictionary<Flow, HashSet<string>> becameCompatible = new();

    /// <summary>The user chose a device by hand: recent arrivals of that direction no longer override it.</summary>
    public void ManualChoice(Flow flow) { recent.Remove(flow); becameCompatible.Remove(flow); pending.Remove(flow); }

    public void Reset() { known = null; lastDefault.Clear(); usable.Clear(); recent.Clear(); becameCompatible.Clear(); pending.Clear(); Reasons.Clear(); }

    /// <summary>True while a failed switch is still being retried (callers keep checking frequently).</summary>
    public bool HasPending => pending.Count > 0;

    public enum Reason { Arrival, Departure, FollowOutput, Retry, Compatible }
    /// <summary>Why the last <see cref="Tick"/> chose each returned target.</summary>
    public Dictionary<Flow, Reason> Reasons { get; } = new();
    /// <summary>Favorites that became usable in the last <see cref="Tick"/> (for diagnostics).</summary>
    public List<(Flow Flow, string Id)> Arrivals { get; } = new();

    /// <summary>
    /// The highest-ranked connected favorite of a direction when it is not already the default
    /// (used right after the priorities themselves change, e.g. by reordering).
    /// </summary>
    public static Endpoint? Best(IAudioService audio, Settings settings, Flow flow)
    {
        var top = Expected(audio, settings, audio.Enumerate(), flow, audio.Default(Flow.Output, Role.Multimedia));
        return top is not null && top.Id != audio.Default(flow, Role.Multimedia) ? top : null;
    }

    /// <summary>
    /// The device the priority order calls for in a direction (highest-ranked connected, usable
    /// favorite), or null without such a favorite. A different default is a manual override.
    /// </summary>
    public static Endpoint? Expected(IAudioService audio, Settings settings, IReadOnlyList<Endpoint> devices, Flow flow, string? outputId) =>
        Candidates(audio, settings, devices, flow, outputId).FirstOrDefault();

    public enum Match { None, Priority, Override }
    /// <summary>How the current default relates to the priority order (None when automation is off or no favorite is connected).</summary>
    public static Match Classify(IAudioService audio, Settings settings, IReadOnlyList<Endpoint> devices, Flow flow, string? activeId, string? outputId)
    {
        if (!settings.AutoPriority || activeId is null) return Match.None;
        var expected = Expected(audio, settings, devices, flow, outputId);
        return expected is null ? Match.None : expected.Id == activeId ? Match.Priority : Match.Override;
    }

    /// <summary>
    /// Most Bluetooth adapters carry only one hands-free (microphone) link at a time. While one
    /// Bluetooth headset is the output, a Bluetooth microphone of a *different* headset often
    /// cannot be opened (AUDCLNT_E_ENDPOINT_CREATE_FAILED), so the automation skips it.
    /// </summary>
    public static bool Compatible(IAudioService audio, Endpoint device, string? outputId)
    {
        if (device.Flow != Flow.Input || outputId is null) return true;
        if (audio.BluetoothAddress(device.Id) is not string microphone) return true;
        return audio.BluetoothAddress(outputId) is not string output || output == microphone;
    }

    /// <summary>True when output and microphone belong to two different Bluetooth headsets (usually unusable together).</summary>
    public static bool MixedBluetooth(IAudioService audio, string? inputId, string? outputId) =>
        inputId is not null && outputId is not null && audio.BluetoothAddress(inputId) is string microphone
        && audio.BluetoothAddress(outputId) is string output && output != microphone;

    /// <summary>Connected favorites of a direction in priority order that the automation may use.</summary>
    private static List<Endpoint> Candidates(IAudioService audio, Settings settings, IReadOnlyList<Endpoint> devices, Flow flow, string? outputId) =>
        DeviceArrangement.Ordered(settings, devices, flow).Where(d => DeviceArrangement.IsFavorite(settings, d) && Compatible(audio, d, outputId)).ToList();

    /// <summary>Confirms that the switch for a direction succeeded (stops retrying).</summary>
    public void Succeeded(Flow flow) => pending.Remove(flow);

    /// <summary>True when no further retry will happen for this direction within the window.</summary>
    public bool IsLastAttempt(Flow flow, DateTimeOffset now, TimeSpan interval) => !pending.TryGetValue(flow, out var open) || now + interval > open.Until;

    /// <summary>Returns at most one endpoint per direction that should become the default.</summary>
    public IReadOnlyList<Endpoint> Tick(IAudioService audio, Settings settings, DateTimeOffset now)
    {
        var devices = audio.Enumerate();
        var current = Enum.GetValues<Flow>().ToDictionary(f => f, f => devices.Where(d => d.Flow == f).Select(d => d.Id).ToHashSet());
        var targets = new List<Endpoint>();
        Reasons.Clear(); Arrivals.Clear();
        if (known is null)
        {
            known = current;
            var baselineOutput = audio.Default(Flow.Output, Role.Multimedia);
            foreach (var flow in Enum.GetValues<Flow>())
            {
                lastDefault[flow] = audio.Default(flow, Role.Multimedia);
                usable[flow] = Candidates(audio, settings, devices, flow, baselineOutput).Select(f => f.Id).ToHashSet();
            }
            return targets;
        }
        // Output first: the microphone choice depends on the (new) output device.
        // All state is committed only at the end, so an exception (e.g. a Bluetooth endpoint that is
        // still being set up) never swallows an arrival: the next check sees it again.
        string? output = audio.Default(Flow.Output, Role.Multimedia);
        bool outputChanged = false;
        var nextUsable = new Dictionary<Flow, HashSet<string>>();
        var nextLast = new Dictionary<Flow, string?>();
        var nextRecent = Enum.GetValues<Flow>().ToDictionary(f => f, f => recent.GetValueOrDefault(f)?.Where(r => r.Value >= now).ToDictionary(r => r.Key, r => r.Value) ?? new Dictionary<string, DateTimeOffset>());
        var nextCompatible = Enum.GetValues<Flow>().ToDictionary(f => f, f => (becameCompatible.GetValueOrDefault(f) ?? new HashSet<string>()).Where(id => nextRecent[f].ContainsKey(id)).ToHashSet());
        var nextReasons = new Dictionary<Flow, Reason>();
        var nextArrivals = new List<(Flow, string)>();
        foreach (var flow in new[] { Flow.Output, Flow.Input })
        {
            var departed = known[flow].Except(current[flow]).ToHashSet();
            var active = audio.Default(flow, Role.Multimedia);
            var favorites = Candidates(audio, settings, devices, flow, output);
            int Rank(string? id) { int index = favorites.FindIndex(f => f.Id == id); return index < 0 ? int.MaxValue : index; }
            var usableNow = favorites.Select(f => f.Id).ToHashSet();
            foreach (var id in usableNow.Except(usable.GetValueOrDefault(flow) ?? new HashSet<string>())) { nextRecent[flow][id] = now + ArrivalWindow; nextArrivals.Add((flow, id)); if (known[flow].Contains(id)) nextCompatible[flow].Add(id); else nextCompatible[flow].Remove(id); }
            nextUsable[flow] = usableNow;
            Endpoint? target = null; Reason reason = Reason.Arrival;
            // The output just moved to another headset and the current microphone belongs to a
            // different Bluetooth headset: take the best usable microphone along.
            if (flow == Flow.Input && outputChanged && devices.FirstOrDefault(d => d.Id == active) is Endpoint mic
                && !Compatible(audio, mic, output) && favorites.Count > 0)
                (target, reason) = (favorites[0], Reason.FollowOutput);
            // A favorite that became usable recently and ranks above the active device is used - checked on
            // every tick of the window, so a rejected or interrupted first attempt is simply tried again.
            if (target is null && favorites.FirstOrDefault(f => nextRecent[flow].ContainsKey(f.Id)) is Endpoint best && Rank(best.Id) < Rank(active))
                (target, reason) = (best, pending.TryGetValue(flow, out var tried) && tried.Id == best.Id ? Reason.Retry : nextCompatible[flow].Contains(best.Id) ? Reason.Compatible : Reason.Arrival);
            if (target is null && lastDefault.GetValueOrDefault(flow) is string previous && departed.Contains(previous)
                && favorites.Count > 0 && favorites[0].Id != active)
                (target, reason) = (favorites[0], Reason.Departure);
            if (target is null && pending.TryGetValue(flow, out var retry))
            {
                var candidate = favorites.FirstOrDefault(f => f.Id == retry.Id);
                if (now <= retry.Until && candidate is not null && candidate.Id != active && Rank(candidate.Id) < Rank(active)) (target, reason) = (candidate, Reason.Retry);
                else pending.Remove(flow);
            }
            if (target is not null)
            {
                nextReasons[flow] = reason;
                targets.Add(target);
            }
            nextLast[flow] = target?.Id ?? active;
            if (flow == Flow.Output && target is not null) { output = target.Id; outputChanged = true; }
        }
        // Commit.
        foreach (var target in targets)
            if (!pending.TryGetValue(target.Flow, out var open) || open.Id != target.Id) pending[target.Flow] = (target.Id, now + RetryWindow);
        foreach (var flow in Enum.GetValues<Flow>()) { usable[flow] = nextUsable[flow]; lastDefault[flow] = nextLast[flow]; recent[flow] = nextRecent[flow]; becameCompatible[flow] = nextCompatible[flow]; }
        foreach (var (flow, why) in nextReasons) Reasons[flow] = why;
        Arrivals.AddRange(nextArrivals);
        known = current;
        return targets;
    }
}
