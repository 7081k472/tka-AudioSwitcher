using System;
using System.Collections.Generic;
using System.Linq;

namespace Tka.AudioSwitcher;

public enum GuardEvent { Reverted, Paused }

/// <summary>
/// Opt-in protection against microphone mutes made by other software at Windows device level
/// (e.g. Teams syncing its call mute to a certified headset, which mutes the microphone for all
/// apps and may drop its volume to 0 %). Only transitions observed while running are acted on:
/// a microphone that is already muted is never touched, and mutes made through the
/// AudioSwitcher itself are respected. Repeated re-mutes pause the guard instead of fighting.
/// </summary>
public sealed class MuteGuard
{
    private readonly Dictionary<string, Level> last = new();
    private readonly Dictionary<string, float> goodVolume = new();
    private readonly Dictionary<string, DateTimeOffset> restoreVolumeUntil = new();
    private readonly Dictionary<string, List<DateTimeOffset>> reverts = new();
    private readonly Dictionary<string, DateTimeOffset> pausedUntil = new();
    private readonly HashSet<string> userMuted = new();
    public static readonly TimeSpan RestoreWindow = TimeSpan.FromSeconds(5), LoopWindow = TimeSpan.FromSeconds(10), Pause = TimeSpan.FromSeconds(60);
    public const int LoopLimit = 3;
    private const float Silent = 0.01f;

    public void Reset() { last.Clear(); goodVolume.Clear(); restoreVolumeUntil.Clear(); reverts.Clear(); pausedUntil.Clear(); userMuted.Clear(); }

    /// <summary>Records a mute change made by the user inside the AudioSwitcher.</summary>
    public void NoteUserMute(string id, bool muted) { if (muted) userMuted.Add(id); else userMuted.Remove(id); }

    public IReadOnlyList<(string Id, GuardEvent Event)> Tick(IAudioService audio, DateTimeOffset now)
    {
        var events = new List<(string, GuardEvent)>();
        var present = new HashSet<string>();
        foreach (var mic in audio.Enumerate().Where(e => e.Flow == Flow.Input))
        {
            present.Add(mic.Id);
            Level level;
            try { level = audio.GetLevel(mic.Id); } catch { continue; }
            if (!last.TryGetValue(mic.Id, out var previous)) { Remember(mic.Id, level); continue; } // never act on the initial state
            bool paused = pausedUntil.TryGetValue(mic.Id, out var until) && now < until;
            if (!paused && level.Muted && !previous.Muted && !userMuted.Contains(mic.Id))
            {
                var recent = reverts.TryGetValue(mic.Id, out var list) ? list : reverts[mic.Id] = new();
                recent.RemoveAll(t => now - t > LoopWindow);
                if (recent.Count >= LoopLimit)
                {
                    // Another component keeps re-muting (e.g. a headset/Teams sync loop): stop fighting.
                    pausedUntil[mic.Id] = now + Pause; recent.Clear();
                    events.Add((mic.Id, GuardEvent.Paused));
                }
                else
                {
                    audio.SetMute(mic.Id, false);
                    if (level.Volume < Silent && goodVolume.TryGetValue(mic.Id, out var good)) audio.SetVolume(mic.Id, good);
                    recent.Add(now); restoreVolumeUntil[mic.Id] = now + RestoreWindow;
                    events.Add((mic.Id, GuardEvent.Reverted));
                    try { level = audio.GetLevel(mic.Id); } catch { }
                }
            }
            else if (!paused && !level.Muted && level.Volume < Silent && previous.Volume >= Silent
                     && restoreVolumeUntil.TryGetValue(mic.Id, out var window) && now < window && goodVolume.TryGetValue(mic.Id, out var volume))
            {
                // The volume drop that accompanies a device-level mute can arrive after the mute itself.
                audio.SetVolume(mic.Id, volume);
                try { level = audio.GetLevel(mic.Id); } catch { }
            }
            Remember(mic.Id, level);
        }
        foreach (var gone in last.Keys.Where(id => !present.Contains(id)).ToList()) last.Remove(gone);
        return events;
    }

    private void Remember(string id, Level level)
    {
        last[id] = level;
        if (!level.Muted) userMuted.Remove(id);
        if (!level.Muted && level.Volume >= Silent) goodVolume[id] = level.Volume;
    }
}
