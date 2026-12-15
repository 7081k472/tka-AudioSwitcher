using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Tka.AudioSwitcher;

public static class Verification
{
    public static async Task<int> Lifecycle(MainWindow popup, string folder, Func<bool> trayVisible, bool autostart)
    {
        Directory.CreateDirectory(folder);
        var results = new List<object>();
        try
        {
            await popup.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            if (autostart)
            {
                if (popup.IsVisible || !trayVisible()) throw new Exception("Autostart must register tray without showing popup.");
                results.Add(new { name = "Autostart starts in tray without popup", passed = true }); popup.OpenAtTray();
            }
            if (!popup.IsVisible || PresentationSource.FromVisual(popup) is null || !trayVisible()) throw new Exception("Startup did not show a real popup and tray.");
            results.Add(new { name = "Normal startup created visible HWND and registered tray", passed = true });
            popup.Hide();
            if (popup.IsVisible) throw new Exception("Popup did not hide.");
            var process = Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true, ArgumentList = { "--verify-lifecycle", folder } }) ?? throw new Exception("Secondary instance did not start.");
            using var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
            await process.WaitForExitAsync(timeout.Token);
            if (process.ExitCode != 0) throw new Exception("Secondary instance did not exit cleanly.");
            await Task.Delay(250);
            if (!popup.IsVisible) throw new Exception("Secondary instance did not activate existing popup.");
            results.Add(new { name = "Second process activated original instance and exited", passed = true });
            popup.ShowSettings(); popup.SettingsView?.UpdateLayout();
            if (popup.SettingsView is not Window settingsView || ReferenceEquals(settingsView, popup) || !Descendants(settingsView).OfType<ComboBox>().Any()) throw new Exception("Settings did not open.");
            popup.CloseSettings(); popup.ShowDevices(); popup.Hide(); popup.OpenAtTray();
            if (!popup.IsVisible) throw new Exception("Popup did not reopen.");
            results.Add(new { name = "Settings, hide and reopen on normal startup path", passed = true });
            File.WriteAllText(Path.Combine(folder, "lifecycle.json"), JsonSerializer.Serialize(new { passed = true, version = Theme.Version, buildTime = Theme.BuildTime, results, limits = "Invokes the normal startup and single-instance process paths. Does not inject a physical tray mouse click or change any audio default or level." }, new JsonSerializerOptions { WriteIndented = true }));
            popup.UpdateLayout(); Click(popup, "App vollständig beenden");
            return 0;
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(folder, "lifecycle.json"), JsonSerializer.Serialize(new { passed = false, error = e.ToString(), results }, new JsonSerializerOptions { WriteIndented = true })); return 1;
        }
    }
    public static async Task<int> Run(string[] args)
    {
        var index = Array.IndexOf(args, "--verify");
        var folder = Path.GetFullPath(args[index + 1]); Directory.CreateDirectory(folder);
        var results = new List<object>();
        MainWindow? window = null;
        int failed = 0;
        void Test(string name, Action action)
        {
            try { action(); results.Add(new { name, passed = true }); }
            catch (Exception e) { failed++; results.Add(new { name, passed = false, error = e.ToString() }); }
        }
        void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
        try
        {
            Test("Switch all roles and confirm", () => { using var fake = new FakeAudio(); DeviceSwitch.Apply(fake, fake.Devices[1], true); Assert(fake.Defaults.All(x => x.Value == "b"), "Roles did not switch"); });
            Test("Unchanged defaults cause no redundant device-change writes", () =>
            {
                using var fake = new FakeAudio(); DeviceSwitch.Apply(fake, fake.Devices[0], true);
                Assert(fake.Writes == 0, "Already selected roles were rewritten");
                fake.Defaults[Role.Communications] = "b"; DeviceSwitch.Apply(fake, fake.Devices[0], true);
                Assert(fake.Writes == 1 && fake.Defaults.All(x => x.Value == "a"), "Only mismatching communications should change");
            });
            Test("Delayed external role changes are detected without fighting apps", () =>
            {
                using var fake = new FakeAudio(); var watch = new SwitchWatch(); var now = DateTimeOffset.UtcNow;
                DeviceSwitch.Apply(fake, fake.Devices[1], true); watch.Track(fake.Devices[1], true, now);
                Assert(!watch.WasOverridden(fake, now.AddSeconds(1)), "Stable switch reported as overridden");
                int writes = fake.Writes; fake.Defaults[Role.Communications] = "a";
                Assert(watch.WasOverridden(fake, now.AddSeconds(2)) && fake.Writes == writes && fake.Defaults[Role.Communications] == "a", "External change overwritten or missed");
                Assert(!watch.WasOverridden(fake, now.AddSeconds(3)), "Repeated warning");
                watch.Track(fake.Devices[1], false, now); Assert(!watch.WasOverridden(fake, now.AddSeconds(2)), "Preserved communications incorrectly monitored");
                fake.Defaults[Role.Console] = "a"; Assert(watch.WasOverridden(fake, now.AddSeconds(3)), "Console override missed");
                watch.Track(fake.Devices[1], true, now); Assert(!watch.WasOverridden(fake, now.AddSeconds(10)), "Old user choices reported as immediate interference");
            });
            Test("Explicit favorite reassignment preserves alias, position and directions", () =>
            {
                var settings = new Settings { Favorites = new() { new("old", "Mikrofon (Logi 4K Stream Edition)", Flow.Input), new("other", "Elsewhere", Flow.Output) }, Aliases = new() { new("old", Flow.Input, "Webcam") }, DeviceOrder = new() { new("old", Flow.Input), new("other", Flow.Output) } };
                Endpoint[] devices = { new("new", "Mikrofon (Logi 4K Stream Edition)", Flow.Input) };
                DeviceArrangement.ReassignFavorite(settings, settings.Favorites[0], devices[0], devices);
                Assert(settings.Favorites[0].Id == "new" && settings.Favorites.Count == 2 && settings.Aliases[0].Id == "new" && settings.DeviceOrder[0].Id == "new", "Favorite metadata lost");
                Assert(DeviceArrangement.IsFavorite(settings, devices[0]), "Active device still not a favorite");
            });
            Test("Favorite reassignment rejects changed availability, live source and cross-flow", () =>
            {
                foreach (int scenario in new[] { 0, 1, 2, 3 })
                {
                    var settings = new Settings { Favorites = new() { new("old", "Same", Flow.Input) } };
                    var target = new Endpoint("new", "Same", scenario == 2 ? Flow.Output : Flow.Input);
                    var devices = new List<Endpoint>(); if (scenario != 0) devices.Add(target);
                    if (scenario == 1) devices.Add(new("old", "Same", Flow.Input));
                    if (scenario == 3) settings.Favorites.Add(new("new", "Already saved", Flow.Input));
                    string before = JsonSerializer.Serialize(settings); bool rejected = false;
                    try { DeviceArrangement.ReassignFavorite(settings, settings.Favorites[0], target, devices); } catch (InvalidOperationException) { rejected = true; }
                    Assert(rejected && JsonSerializer.Serialize(settings) == before, "Invalid reassignment changed settings: " + scenario);
                }
            });
            Test("Running apps move with the switch and keep following the default", () =>
            {
                using var fake = new FakeAudio();
                fake.Sessions.Add(new(4711, "a", Flow.Output)); fake.Sessions.Add(new(4712, "b", Flow.Output));
                DeviceSwitch.Apply(fake, fake.Devices[1], true);
                var result = DeviceSwitch.MoveRunningApps(fake, fake.Devices[1], true);
                Assert(result.Moved == 1 && result.KeptOwnChoice == 0 && result.Failed == 0, "Wrong move count");
                Assert(fake.Sessions.All(s => s.EndpointId == "b"), "Running stream not migrated");
                Assert(fake.AppEndpoints.Count == 0, "Per-app assignment left behind");
                Assert(DeviceSwitch.StillElsewhere(fake, fake.Devices[1]).Count == 0, "Straggler reported after move");
            });
            Test("Deliberate per-app device choice is respected", () =>
            {
                using var fake = new FakeAudio();
                fake.Sessions.Add(new(4711, "a", Flow.Output)); fake.AppEndpoints[(4711, Flow.Output, Role.Multimedia)] = "a";
                var result = DeviceSwitch.MoveRunningApps(fake, fake.Devices[1], false);
                Assert(result.KeptOwnChoice == 1 && fake.AppWrites == 0 && fake.AppEndpoints[(4711, Flow.Output, Role.Multimedia)] == "a", "Own app choice overwritten");
                Assert(DeviceSwitch.StillElsewhere(fake, fake.Devices[1]).Single() == 4711, "Straggler not reported");
            });
            Test("Auto priority: higher favorite arriving is used, never on startup", () =>
            {
                using var fake = new FakeAudio(); var settings = new Settings(); var auto = new AutoPriority();
                settings.Favorites.Add(new("a", "A", Flow.Output)); settings.Favorites.Add(new("d", "D", Flow.Output));
                settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                Assert(auto.Tick(fake, settings, DateTimeOffset.UtcNow).Count == 0, "Acted on startup state");
                fake.Devices.Add(new("d", "D", Flow.Output));
                Assert(auto.Tick(fake, settings, DateTimeOffset.UtcNow).Single().Id == "d", "Higher favorite not used");
            });
            Test("Auto priority: lower favorite or non-favorite arriving changes nothing", () =>
            {
                using var fake = new FakeAudio(); var settings = new Settings(); var auto = new AutoPriority();
                settings.Favorites.Add(new("a", "A", Flow.Output)); settings.Favorites.Add(new("d", "D", Flow.Output));
                settings.DeviceOrder.Add(new("a", Flow.Output)); settings.DeviceOrder.Add(new("d", Flow.Output));
                auto.Tick(fake, settings, DateTimeOffset.UtcNow);
                fake.Devices.Add(new("d", "D", Flow.Output)); fake.Devices.Add(new("e", "E", Flow.Output));
                Assert(auto.Tick(fake, settings, DateTimeOffset.UtcNow).Count == 0, "Switched to lower-ranked or non-favorite device");
            });
            Test("Auto priority: losing the active device falls back to the top favorite", () =>
            {
                using var fake = new FakeAudio(); var settings = new Settings(); var auto = new AutoPriority();
                fake.Devices.Add(new("d", "D", Flow.Output));
                settings.Favorites.Add(new("a", "A", Flow.Output)); settings.Favorites.Add(new("b", "B", Flow.Output)); settings.Favorites.Add(new("d", "D", Flow.Output));
                settings.DeviceOrder.Add(new("a", Flow.Output)); settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("b", Flow.Output));
                auto.Tick(fake, settings, DateTimeOffset.UtcNow);
                fake.Devices.RemoveAll(d => d.Id == "a"); foreach (var role in Enum.GetValues<Role>()) fake.Defaults[role] = "b"; // Windows picked "b"
                Assert(auto.Tick(fake, settings, DateTimeOffset.UtcNow).Single().Id == "d", "Did not fall back to highest remaining favorite");
                foreach (var role in Enum.GetValues<Role>()) fake.Defaults[role] = "d"; auto.Succeeded(Flow.Output);
                Assert(auto.Tick(fake, settings, DateTimeOffset.UtcNow).Count == 0, "Repeated action without a change");
            });
            Test("Auto priority: after reordering the top connected favorite is chosen", () =>
            {
                using var fake = new FakeAudio(); var settings = new Settings();
                settings.Favorites.Add(new("a", "A", Flow.Output)); settings.Favorites.Add(new("b", "B", Flow.Output)); settings.Favorites.Add(new("x", "X", Flow.Output));
                settings.DeviceOrder.Add(new("a", Flow.Output)); settings.DeviceOrder.Add(new("b", Flow.Output));
                Assert(AutoPriority.Best(fake, settings, Flow.Output) is null, "Switch although top favorite is already active");
                settings.DeviceOrder.Clear(); settings.DeviceOrder.Add(new("x", Flow.Output)); settings.DeviceOrder.Add(new("b", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                Assert(AutoPriority.Best(fake, settings, Flow.Output)?.Id == "b", "Disconnected top favorite chosen or connected one missed");
                Assert(AutoPriority.Best(fake, settings, Flow.Input) is null && fake.Writes == 0, "Unexpected input choice or write");
            });
            Test("Auto priority: Bluetooth microphone of another headset is skipped", () =>
            {
                // Output "a" and microphone "c" belong to headset P; "am" is the microphone of headset A.
                using var fake = new FakeAudio(true); var settings = new Settings(); var auto = new AutoPriority(); var now = DateTimeOffset.UtcNow;
                fake.Bluetooth["a"] = "P"; fake.Bluetooth["c"] = "P"; fake.Bluetooth["am"] = "A";
                settings.Favorites.Add(new("am", "AirPods mic", Flow.Input)); settings.Favorites.Add(new("i", "Intel mic", Flow.Input)); settings.Favorites.Add(new("c", "Poly mic", Flow.Input));
                settings.DeviceOrder.Add(new("am", Flow.Input)); settings.DeviceOrder.Add(new("i", Flow.Input)); settings.DeviceOrder.Add(new("c", Flow.Input));
                auto.Tick(fake, settings, now);
                fake.Devices.Add(new("am", "AirPods mic", Flow.Input));
                Assert(auto.Tick(fake, settings, now.AddSeconds(1)).Count == 0, "Incompatible Bluetooth microphone chosen");
                Assert(AutoPriority.Best(fake, settings, Flow.Input) is null, "Reorder picked incompatible microphone");
                fake.Devices.Add(new("i", "Intel mic", Flow.Input));
                Assert(auto.Tick(fake, settings, now.AddSeconds(2)).Single().Id == "i", "Compatible built-in microphone not used");
            });
            Test("Auto priority: microphone follows when the output moves to another headset", () =>
            {
                using var fake = new FakeAudio(true); var settings = new Settings(); var auto = new AutoPriority(); var now = DateTimeOffset.UtcNow;
                fake.Bluetooth["a"] = "P"; fake.Bluetooth["c"] = "P"; fake.Bluetooth["d"] = "A"; fake.Bluetooth["am"] = "A";
                fake.Devices.Add(new("am", "AirPods mic", Flow.Input));
                settings.Favorites.Add(new("d", "AirPods", Flow.Output)); settings.Favorites.Add(new("a", "Poly", Flow.Output));
                settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                settings.Favorites.Add(new("c", "Poly mic", Flow.Input)); settings.Favorites.Add(new("am", "AirPods mic", Flow.Input));
                settings.DeviceOrder.Add(new("c", Flow.Input)); settings.DeviceOrder.Add(new("am", Flow.Input));
                auto.Tick(fake, settings, now);
                fake.Devices.Add(new("d", "AirPods", Flow.Output));
                var targets = auto.Tick(fake, settings, now.AddSeconds(1)).Select(t => t.Id).ToList();
                Assert(targets.SequenceEqual(new[] { "d", "am" }), "Microphone did not follow output: " + string.Join(",", targets));
                Assert(auto.Reasons[Flow.Output] == AutoPriority.Reason.Arrival && auto.Reasons[Flow.Input] == AutoPriority.Reason.FollowOutput, "Wrong switch reasons");
            });
            Test("Log rotates at 1 MB and keeps only automatic actions as history", () =>
            {
                var folder = Path.Combine(Path.GetTempPath(), "tka-AudioSwitcher-log-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                try
                {
                    var file = Path.Combine(folder, "test.log");
                    File.WriteAllText(file, new string('x', (int)AppLog.MaxBytes));
                    AppLog.Initialize(file, "9.9.9.9");
                    AppLog.Write("Manuell", "Lautsprecher → A");
                    AppLog.Write("Automatik", "Lautsprecher → B (Test)");
                    AppLog.Write("Stummschutz", "Stummschaltung aufgehoben: C");
                    Assert(File.Exists(file + ".1") && new FileInfo(file).Length < 1000, "Log did not rotate");
                    var lines = File.ReadAllLines(file);
                    Assert(lines.Length == 3 && lines.All(l => l.Contains("\tv9.9.9.9\t")), "Entries missing version or count");
                    var recent = AppLog.Recent();
                    Assert(recent.Count == 2 && recent[0].Category == "Stummschutz" && recent[1].Message.Contains("→ B"), "History not newest-first automatic only");
                    AppLog.Initialize(file, "9.9.9.9");
                    Assert(AppLog.Recent().Count == 2, "History not restored from file after restart");
                    for (int i = 0; i < 30; i++) AppLog.Write("Automatik", "n" + i);
                    Assert(AppLog.Recent().Count == AppLog.RecentCount && AppLog.Recent()[0].Message == "n29", "History not capped");
                }
                finally { AppLog.Reset(); Directory.Delete(folder, true); }
            });
            Test("Log without initialization or write access never throws", () =>
            {
                AppLog.Reset(); AppLog.Write("Automatik", "only in memory"); AppLog.Error(new InvalidOperationException("x"));
                AppLog.Initialize(Path.Combine(Path.GetTempPath(), "missing-" + Guid.NewGuid().ToString("N"), "sub", "a.log"), "1");
                AppLog.Write("Automatik", "folder missing"); AppLog.Reset();
            });
            Test("Auto priority: active device is classified as priority or manual override", () =>
            {
                using var fake = new FakeAudio(); var settings = new Settings();
                settings.Favorites.Add(new("a", "A", Flow.Output)); settings.Favorites.Add(new("b", "B", Flow.Output));
                settings.DeviceOrder.Add(new("a", Flow.Output)); settings.DeviceOrder.Add(new("b", Flow.Output));
                var devices = fake.Enumerate();
                Assert(AutoPriority.Classify(fake, settings, devices, Flow.Output, "a", "a") == AutoPriority.Match.None, "Highlighted although automation is off");
                settings.AutoPriority = true;
                Assert(AutoPriority.Classify(fake, settings, devices, Flow.Output, "a", "a") == AutoPriority.Match.Priority, "Top favorite not shown as priority");
                Assert(AutoPriority.Classify(fake, settings, devices, Flow.Output, "b", "b") == AutoPriority.Match.Override, "Lower favorite not shown as override");
                Assert(AutoPriority.Classify(fake, settings, devices, Flow.Input, "c", "a") == AutoPriority.Match.None, "Direction without favorites highlighted");
                Assert(fake.Writes == 0, "Classification wrote audio settings");
            });
            Test("Auto priority: headset microphone appearing a moment after its speaker is still used", () =>
            {
                // AirPods ("d" speaker, "am" microphone, headset A) rank above Poly ("a", "c", headset P) and the built-in "i".
                using var fake = new FakeAudio(true); var settings = new Settings(); var auto = new AutoPriority(); var now = DateTimeOffset.UtcNow;
                fake.Bluetooth["a"] = "P"; fake.Bluetooth["c"] = "P"; fake.Bluetooth["d"] = "A"; fake.Bluetooth["am"] = "A";
                fake.Devices.Add(new("i", "Intel mic", Flow.Input)); fake.InputDefault = "c";
                settings.Favorites.Add(new("d", "AirPods", Flow.Output)); settings.Favorites.Add(new("a", "Poly", Flow.Output));
                settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                foreach (var id in new[] { "am", "c", "i" }) { settings.Favorites.Add(new(id, id, Flow.Input)); settings.DeviceOrder.Add(new(id, Flow.Input)); }
                auto.Tick(fake, settings, now);
                // Stage 1: only the AirPods speaker is there -> speaker switches, microphone moves to the built-in one.
                fake.Devices.Add(new("d", "AirPods", Flow.Output));
                foreach (var target in auto.Tick(fake, settings, now.AddSeconds(1))) { DeviceSwitch.Apply(fake, target, true); auto.Succeeded(target.Flow); }
                Assert(fake.Default(Flow.Output, Role.Multimedia) == "d" && fake.InputDefault == "i", "Stage 1 wrong: " + fake.Default(Flow.Output, Role.Multimedia) + "/" + fake.InputDefault);
                // Stage 2: the AirPods microphone appears a few seconds later -> it ranks first and is used.
                fake.Devices.Add(new("am", "AirPods mic", Flow.Input));
                var later = auto.Tick(fake, settings, now.AddSeconds(4));
                Assert(later.Count == 1 && later[0].Id == "am" && auto.Reasons[Flow.Input] == AutoPriority.Reason.Arrival, "Late headset microphone ignored");
                DeviceSwitch.Apply(fake, later[0], true); auto.Succeeded(Flow.Input);
                Assert(auto.Tick(fake, settings, now.AddSeconds(5)).Count == 0, "Repeated switch without change");
                // A deliberate manual choice of a lower microphone stays until the next change.
                DeviceSwitch.Apply(fake, fake.Devices.First(d => d.Id == "i"), true); auto.ManualChoice(Flow.Input);
                Assert(auto.Tick(fake, settings, now.AddSeconds(6)).Count == 0, "Manual override was undone without a device change");
            });
            Test("Auto priority: an interrupted check does not lose a connected favorite", () =>
            {
                using var fake = new FakeAudio(true); var settings = new Settings(); var auto = new AutoPriority(); var now = DateTimeOffset.UtcNow;
                settings.Favorites.Add(new("d", "AirPods", Flow.Output)); settings.Favorites.Add(new("a", "Poly", Flow.Output));
                settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                auto.Tick(fake, settings, now);
                fake.Devices.Add(new("d", "AirPods", Flow.Output)); fake.ThrowOnceOnInputDefault = true;
                bool threw = false; try { auto.Tick(fake, settings, now.AddSeconds(1)); } catch (InvalidOperationException) { threw = true; }
                Assert(threw, "Injected failure missing");
                Assert(auto.Tick(fake, settings, now.AddSeconds(2.5)).SingleOrDefault()?.Id == "d", "Arrival lost after an interrupted check");
            });
            Test("Auto priority: a higher favorite keeps its claim while Windows still rejects it", () =>
            {
                // Typical Bluetooth: the first attempts fail; within the window every check tries again, then the switch sticks.
                using var fake = new FakeAudio(); var settings = new Settings(); var auto = new AutoPriority(); var now = DateTimeOffset.UtcNow;
                settings.Favorites.Add(new("d", "AirPods", Flow.Output)); settings.Favorites.Add(new("a", "Poly", Flow.Output));
                settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                auto.Tick(fake, settings, now); fake.Devices.Add(new("d", "AirPods", Flow.Output));
                for (double s = 1; s <= 13; s += 1.5) Assert(auto.Tick(fake, settings, now.AddSeconds(s)).SingleOrDefault()?.Id == "d", $"No attempt at {s} s");
                DeviceSwitch.Apply(fake, fake.Devices.First(d => d.Id == "d"), true); auto.Succeeded(Flow.Output);
                Assert(auto.Tick(fake, settings, now.AddSeconds(14)).Count == 0, "Switched again after success");
            });
            Test("Auto priority: a favorite becoming compatible counts as arriving", () =>
            {
                // AirPods microphone is present but unusable while Poly plays; when the speaker moves to the AirPods it becomes usable and wins.
                using var fake = new FakeAudio(true); var settings = new Settings(); var auto = new AutoPriority(); var now = DateTimeOffset.UtcNow;
                fake.Bluetooth["a"] = "P"; fake.Bluetooth["d"] = "A"; fake.Bluetooth["am"] = "A";
                fake.Devices.Add(new("i", "Intel mic", Flow.Input)); fake.Devices.Add(new("am", "AirPods mic", Flow.Input)); fake.InputDefault = "i";
                settings.Favorites.Add(new("d", "AirPods", Flow.Output)); settings.Favorites.Add(new("a", "Poly", Flow.Output));
                settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                foreach (var id in new[] { "am", "i" }) { settings.Favorites.Add(new(id, id, Flow.Input)); settings.DeviceOrder.Add(new(id, Flow.Input)); }
                auto.Tick(fake, settings, now);
                fake.Devices.Add(new("d", "AirPods", Flow.Output));
                var targets = auto.Tick(fake, settings, now.AddSeconds(1)).Select(t => t.Id).ToList();
                Assert(targets.SequenceEqual(new[] { "d", "am" }), "Usable AirPods microphone not chosen: " + string.Join(",", targets));
                Assert(auto.Reasons[Flow.Output] == AutoPriority.Reason.Arrival && auto.Reasons[Flow.Input] == AutoPriority.Reason.Compatible, "Wrong reasons: " + string.Join(",", auto.Reasons));
            });
            Test("Auto priority: a rejected switch is retried briefly, then given up", () =>
            {
                using var fake = new FakeAudio(); var settings = new Settings(); var auto = new AutoPriority(); var now = DateTimeOffset.UtcNow;
                settings.Favorites.Add(new("a", "A", Flow.Output)); settings.Favorites.Add(new("d", "D", Flow.Output));
                settings.DeviceOrder.Add(new("d", Flow.Output)); settings.DeviceOrder.Add(new("a", Flow.Output));
                auto.Tick(fake, settings, now); fake.Devices.Add(new("d", "D", Flow.Output));
                Assert(auto.Tick(fake, settings, now.AddSeconds(1)).Single().Id == "d", "No first attempt");
                // Windows rejected the first attempt (default still "a"): retried on the next tick.
                Assert(auto.Tick(fake, settings, now.AddSeconds(2.5)).Single().Id == "d", "Rejected switch not retried");
                Assert(!auto.IsLastAttempt(Flow.Output, now.AddSeconds(2.5), TimeSpan.FromSeconds(1.5)), "Gave up too early");
                Assert(auto.Tick(fake, settings, now.AddSeconds(15)).Single().Id == "d", "Bluetooth-typical late acceptance not retried");
                Assert(auto.IsLastAttempt(Flow.Output, now.AddSeconds(20.5), TimeSpan.FromSeconds(1.5)), "Last attempt not detected");
                Assert(auto.Tick(fake, settings, now.AddSeconds(22)).Count == 0, "Retried beyond the window");
                Assert(fake.Writes == 0, "AutoPriority wrote audio itself");
            });
            Test("Mute guard leaves an initially muted microphone alone", () =>
            {
                using var fake = new FakeAudio(true); var guard = new MuteGuard(); var now = DateTimeOffset.UtcNow;
                fake.SetMute("c", true); guard.Tick(fake, now); guard.Tick(fake, now.AddSeconds(1));
                Assert(fake.GetLevel("c").Muted, "Initial mute was undone");
            });
            Test("Mute guard undoes a foreign device mute and restores the volume", () =>
            {
                using var fake = new FakeAudio(true); var guard = new MuteGuard(); var now = DateTimeOffset.UtcNow;
                guard.Tick(fake, now);
                fake.SetMute("c", true); fake.SetVolume("c", 0); // Teams/headset sync pattern
                var events = guard.Tick(fake, now.AddSeconds(1));
                Assert(events.Single().Event == GuardEvent.Reverted && !fake.GetLevel("c").Muted && Math.Abs(fake.GetLevel("c").Volume - .82f) < .001, "Foreign mute not undone");
            });
            Test("Mute guard restores a volume drop that arrives after the mute", () =>
            {
                using var fake = new FakeAudio(true); var guard = new MuteGuard(); var now = DateTimeOffset.UtcNow;
                guard.Tick(fake, now); fake.SetMute("c", true); guard.Tick(fake, now.AddSeconds(1));
                fake.SetVolume("c", 0); guard.Tick(fake, now.AddSeconds(2));
                Assert(Math.Abs(fake.GetLevel("c").Volume - .82f) < .001, "Late volume drop not restored");
                fake.SetVolume("c", 0); guard.Tick(fake, now.AddSeconds(20)); fake.SetVolume("c", 0); guard.Tick(fake, now.AddSeconds(21));
                Assert(fake.GetLevel("c").Volume == 0, "Volume restored outside the mute window");
            });
            Test("Mute guard respects mutes made in the AudioSwitcher", () =>
            {
                using var fake = new FakeAudio(true); var guard = new MuteGuard(); var now = DateTimeOffset.UtcNow;
                guard.Tick(fake, now); guard.NoteUserMute("c", true); fake.SetMute("c", true);
                Assert(guard.Tick(fake, now.AddSeconds(1)).Count == 0 && fake.GetLevel("c").Muted, "Own mute was undone");
                guard.NoteUserMute("c", false); fake.SetMute("c", false); guard.Tick(fake, now.AddSeconds(2));
                fake.SetMute("c", true); guard.Tick(fake, now.AddSeconds(3));
                Assert(!fake.GetLevel("c").Muted, "Later foreign mute not undone after own unmute");
            });
            Test("Mute guard pauses instead of fighting a re-mute loop", () =>
            {
                using var fake = new FakeAudio(true); var guard = new MuteGuard(); var now = DateTimeOffset.UtcNow;
                guard.Tick(fake, now); var events = new List<GuardEvent>();
                for (int i = 1; i <= 5; i++) { fake.SetMute("c", true); events.AddRange(guard.Tick(fake, now.AddSeconds(i)).Select(e => e.Event)); }
                Assert(events.Count(e => e == GuardEvent.Reverted) == MuteGuard.LoopLimit && events.Contains(GuardEvent.Paused) && fake.GetLevel("c").Muted, "Loop not stopped");
                guard.Tick(fake, now.AddSeconds(90)); fake.SetMute("c", false); guard.Tick(fake, now.AddSeconds(91)); fake.SetMute("c", true); guard.Tick(fake, now.AddSeconds(92));
                Assert(!fake.GetLevel("c").Muted, "Guard did not resume after pause");
            });
            Test("Preserve communications when unlinked", () => { using var fake = new FakeAudio(); DeviceSwitch.Apply(fake, fake.Devices[1], false); Assert(fake.Default(Flow.Output, Role.Communications) == "a" && fake.Default(Flow.Output, Role.Multimedia) == "b", "Wrong role coupling"); });
            Test("Partial failure restores earlier roles", () => { using var fake = new FakeAudio { FailRole = Role.Multimedia }; try { DeviceSwitch.Apply(fake, fake.Devices[1], true); throw new Exception("Expected failure"); } catch (SwitchFailure e) { Assert(e.Restored && fake.Defaults.All(x => x.Value == "a"), "Rollback did not restore"); } });
            Test("Readback mismatch is detected", () => { using var fake = new FakeAudio { IgnoreRole = Role.Multimedia }; try { DeviceSwitch.Apply(fake, fake.Devices[1], true); throw new Exception("Expected failure"); } catch (SwitchFailure e) { Assert(e.Restored, "Unconfirmed switch was not restored"); } });
            Test("Rollback failure remains explicit", () => { using var fake = new FakeAudio { FailRole = Role.Multimedia, FailRestore = true }; try { DeviceSwitch.Apply(fake, fake.Devices[1], true); throw new Exception("Expected failure"); } catch (SwitchFailure e) { Assert(!e.Restored, "Rollback falsely reported success"); } });
            Test("Disconnected endpoint rejected without writes", () => { using var fake = new FakeAudio(); try { DeviceSwitch.Apply(fake, new("missing", "Missing", Flow.Output), true); throw new Exception("Expected failure"); } catch (InvalidOperationException) { Assert(fake.Writes == 0, "Wrote to missing endpoint"); } });
            Test("Updates: version compare and GitHub release parsing (v-named Portable/Setup, SHA-256 digest, changes)", () =>
            {
                Assert(Updates.Newer("v0.3.16.0", "0.3.15.0") && !Updates.Newer("v0.3.15.0", "0.3.15.0") && !Updates.Newer("v0.3.9.0", "0.3.15.0") && !Updates.Newer("latest", "0.1.0.0"), "Version comparison wrong");
                string Release(string tag, string digest, bool vNames = true) { string v = tag.TrimStart('v'); string n = vNames ? "v" + v : v; return "{\"tag_name\":\"" + tag + "\",\"html_url\":\"https://github.com/x/y/releases/tag/" + tag + "\"," +
                    "\"body\":\"## Download\\n\\n- not a change\\n\\n## Changes\\n\\n- Tray menu: check for updates\\n- Manual: version only at the top\\n\",\"assets\":[" +
                    "{\"name\":\"tka-AudioSwitcher-" + n + "-Setup-x64.exe\",\"browser_download_url\":\"https://example.invalid/setup.exe\",\"size\":20,\"digest\":\"sha256:" + new string('C', 64) + "\"}," +
                    "{\"name\":\"tka-AudioSwitcher-" + n + "-Portable-x64.zip\",\"browser_download_url\":\"https://example.invalid/portable.zip\",\"size\":10," + digest + "}]}"; }
                var portable = Updates.Parse(Release("v0.4.0.0", "\"digest\":\"sha256:" + new string('A', 64) + "\"")) ?? throw new Exception("Release not parsed");
                Assert(portable.Version == "0.4.0.0" && !portable.IsSetup && portable.AssetName == Updates.PortableAsset("0.4.0.0") && portable.AssetUrl.EndsWith("portable.zip", StringComparison.Ordinal) && portable.Sha256 == new string('a', 64), "Portable asset or digest wrong");
                Assert(portable.Changes.Count == 2 && portable.Changes[0] == "Tray menu: check for updates", "Changes of the release not read");
                var setup = Updates.Parse(Release("v0.4.0.0", "\"digest\":null"), installed: true) ?? throw new Exception("Setup not parsed");
                Assert(setup.IsSetup && setup.AssetName == "tka-AudioSwitcher-v0.4.0.0-Setup-x64.exe" && setup.Sha256 == new string('c', 64), "Installed copy does not update from the Setup");
                Assert(Updates.Parse(Release("v0.4.0.0", "\"digest\":null"))!.Sha256 is null, "Missing digest not detected");
                Assert(Updates.Parse(Release("nightly", "\"digest\":null")) is null, "Non-version tag accepted");
                Assert(Updates.Parse(Release("v0.4.0.0", "\"digest\":null", vNames: false)) is null, "File names without v accepted (spec 7: tka-AudioSwitcher-v<version>-...)");
                Assert(Updates.Repository == "7081k472/tka-AudioSwitcher" && Updates.IsRepository(Updates.Repository), "Update repository not set");
            });
            Test("Installed layout: marker, data folder, settings of the former per-user installation, silent Setup arguments", () =>
            {
                string root = Path.Combine(folder, "installed-test " + Guid.NewGuid().ToString("N")), program = Path.Combine(root, "Program Files", "tka-AudioSwitcher"), data = Path.Combine(root, "LocalAppData", "tka-AudioSwitcher"), former = Path.Combine(root, "LocalAppData", "Programs", "tka-AudioSwitcher");
                Directory.CreateDirectory(program); Directory.CreateDirectory(former);
                Assert(!AppPaths.IsInstalled(program), "Folder without marker counted as installed");
                File.WriteAllText(Path.Combine(program, AppPaths.InstalledMarker), "Installed by Setup"); Assert(AppPaths.IsInstalled(program), "Marker not detected");
                File.WriteAllText(Path.Combine(former, AppPaths.SettingsFile), "{\"former\":true}");
                Assert(AppPaths.PrepareInstalledData(data, former, program) && File.ReadAllText(Path.Combine(data, AppPaths.SettingsFile)) == "{\"former\":true}" && File.Exists(Path.Combine(former, AppPaths.SettingsFile)), "Former settings not copied (or moved)");
                File.WriteAllText(Path.Combine(data, AppPaths.SettingsFile), "{\"current\":true}");
                Assert(!AppPaths.PrepareInstalledData(data, former, program) && File.ReadAllText(Path.Combine(data, AppPaths.SettingsFile)) == "{\"current\":true}", "Existing settings replaced");
                string programFiles = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "tka-AudioSwitcher");
                Assert(Updates.SetupArguments(programFiles).Contains("/ALLUSERS") && Updates.SetupArguments(programFiles).Contains("/SILENT") && Updates.SetupArguments(programFiles).Contains("/DIR=\"" + programFiles + "\""), "Setup arguments for Program Files wrong");
                Assert(Updates.SetupArguments(program).Contains("/CURRENTUSER"), "Setup arguments for a per-user folder wrong");
                Assert(Updates.PersonalFiles.Contains(AppPaths.InstalledMarker), "A portable package could carry the installer marker");
                Directory.Delete(root, true);
            });
            Test("Updates: install replaces only program files, removes stale ones, keeps personal files and rolls back on failure", () =>
            {
                string root = Path.Combine(folder, "update-test " + Guid.NewGuid().ToString("N")), portable = Path.Combine(root, "Portable"), incoming = Path.Combine(root, "staged", "Portable");
                Directory.CreateDirectory(Path.Combine(portable, "Manual", "images")); Directory.CreateDirectory(Path.Combine(incoming, "Licenses")); Directory.CreateDirectory(Path.Combine(incoming, "Manual"));
                File.WriteAllText(Path.Combine(portable, "tka-AudioSwitcher.exe"), "old"); File.WriteAllText(Path.Combine(portable, "tka-AudioSwitcher.json"), "{\"personal\":true}"); File.WriteAllText(Path.Combine(portable, "tka-AudioSwitcher.log"), "log");
                File.WriteAllText(Path.Combine(portable, "gone.dll"), "stale"); File.WriteAllText(Path.Combine(portable, "Manual", "images", "old.png"), "stale"); File.WriteAllText(Path.Combine(portable, "my notes.txt"), "user");
                File.WriteAllText(Path.Combine(incoming, "tka-AudioSwitcher.exe"), "new"); File.WriteAllText(Path.Combine(incoming, "new.dll"), "dll"); File.WriteAllText(Path.Combine(incoming, "Licenses", "NET-LICENSE.txt"), "mit"); File.WriteAllText(Path.Combine(incoming, "Manual", "index.html"), "manual");
                Updates.ApplyFiles(incoming, portable);
                Assert(File.ReadAllText(Path.Combine(portable, "tka-AudioSwitcher.exe")) == "new" && File.Exists(Path.Combine(portable, "new.dll")) && File.Exists(Path.Combine(portable, "Licenses", "NET-LICENSE.txt")) && File.Exists(Path.Combine(portable, "Manual", "index.html")), "New files not installed");
                Assert(File.ReadAllText(Path.Combine(portable, "tka-AudioSwitcher.json")) == "{\"personal\":true}" && File.ReadAllText(Path.Combine(portable, "tka-AudioSwitcher.log")) == "log" && File.ReadAllText(Path.Combine(portable, "my notes.txt")) == "user", "Personal files changed");
                Assert(!File.Exists(Path.Combine(portable, "gone.dll")) && !File.Exists(Path.Combine(portable, "Manual", "images", "old.png")) && File.Exists(Path.Combine(portable, Updates.PreviousFolder, "gone.dll")), "Stale program files not removed (or not kept as fallback)");
                Assert(File.ReadAllText(Path.Combine(portable, Updates.PreviousFolder, "tka-AudioSwitcher.exe")) == "old", "Previous program not kept");
                // Failure halfway (a file where the package needs a folder): everything is put back.
                File.WriteAllText(Path.Combine(incoming, "tka-AudioSwitcher.exe"), "newer"); Directory.CreateDirectory(Path.Combine(incoming, "blocked")); File.WriteAllText(Path.Combine(incoming, "blocked", "x.dll"), "x");
                File.WriteAllText(Path.Combine(portable, "blocked"), "a file, not a folder");
                bool failed = false; try { Updates.ApplyFiles(incoming, portable); } catch (IOException) { failed = true; }
                Assert(failed && File.ReadAllText(Path.Combine(portable, "tka-AudioSwitcher.exe")) == "new" && File.Exists(Path.Combine(portable, "new.dll")) && File.ReadAllText(Path.Combine(portable, "tka-AudioSwitcher.json")) == "{\"personal\":true}", "Failed update not rolled back");
                // A package must hold this version (file version of the packaged EXE) and no personal file.
                string staged = Path.Combine(root, "staged"); File.Delete(Path.Combine(portable, "blocked")); Directory.Delete(Path.Combine(incoming, "blocked"), true);
                File.Copy(Environment.ProcessPath!, Path.Combine(incoming, "tka-AudioSwitcher.exe"), true);
                string exeVersion = System.Version.Parse(System.Diagnostics.FileVersionInfo.GetVersionInfo(Environment.ProcessPath!).FileVersion!).ToString();
                bool Refused(string version) { try { Updates.Check(staged, version); return false; } catch (InvalidDataException) { return true; } }
                Assert(Updates.PackageVersion(staged) == exeVersion && !Refused(exeVersion) && Refused("9.9.9.9"), "EXE version of a Portable package not checked");
                File.WriteAllText(Path.Combine(incoming, "tka-AudioSwitcher.json"), "{}");
                Assert(Refused(exeVersion), "Package with personal settings accepted");
                bool personalRefused = false; try { Updates.ApplyFiles(incoming, portable); } catch (InvalidDataException) { personalRefused = true; }
                Assert(personalRefused && File.ReadAllText(Path.Combine(portable, "tka-AudioSwitcher.json")) == "{\"personal\":true}", "Personal settings would be overwritten");
                File.Delete(Path.Combine(incoming, "tka-AudioSwitcher.json")); File.WriteAllText(Path.Combine(incoming, AppPaths.InstalledMarker), "x");
                Assert(Refused(exeVersion), "Package with the installer marker accepted");
                bool setupRefused = false; try { Updates.CheckSetup(Environment.ProcessPath!, "9.9.9.9"); } catch (InvalidDataException) { setupRefused = true; }
                Updates.CheckSetup(Environment.ProcessPath!, exeVersion);
                Assert(setupRefused, "Setup of another version accepted");
                Directory.Delete(root, true);
            });
            Test("Portable settings and duplicate IDs across flows", () =>
            {
                var path = Path.Combine(folder, "settings-test.json");
                var store = new SettingsStore(path); store.Value.Favorites.Add(new("same", "Duplicate name", Flow.Output)); store.Value.Favorites.Add(new("same", "Duplicate name", Flow.Input));
                Assert(store.Value.Density == "standard", "Standard is not default");
                store.Value.Theme = "dark"; store.Value.Density = "compact"; store.Save();
                var loaded = new SettingsStore(path); Assert(loaded.Value.Favorites.Count == 2 && loaded.Value.Theme == "dark" && loaded.Value.Density == "compact", "Settings lost values");
                loaded.Value.Density = "invalid"; loaded.Value.Normalize(); Assert(loaded.Value.Density == "standard", "Invalid layout not normalized");
                Assert(!Directory.GetFiles(folder, "*.tmp").Any(), "Temporary config leaked"); File.Delete(path);
            });
            Test("Malformed config preserved", () =>
            {
                var path = Path.Combine(folder, "invalid-test.json"); File.WriteAllText(path, "{invalid"); var store = new SettingsStore(path);
                Assert(store.LoadError is not null, "No load error");
                try { store.Save(); throw new Exception("Expected save rejection"); } catch (IOException) { }
                Assert(File.ReadAllText(path) == "{invalid", "Original changed"); File.Delete(path);
            });
            Test("Malformed favorite names and newer schemas block saves without data loss", () =>
            {
                foreach (string name in new[] { "null", "\"\"", "\"bad\\nname\"", JsonSerializer.Serialize(new string('x', 513)) })
                {
                    string json = "{\"Schema\":3,\"Favorites\":[{\"Id\":\"a\",\"Name\":" + name + ",\"Flow\":0}]}";
                    var path = Path.Combine(folder, "bad-favorite.json"); File.WriteAllText(path, json); var store = new SettingsStore(path);
                    Assert(store.LoadError is not null, "Invalid name accepted"); bool rejected = false;
                    try { store.Save(); } catch (IOException) { rejected = true; }
                    Assert(rejected && File.ReadAllText(path) == json, "Malformed favorite overwritten"); File.Delete(path);
                }
                var future = Path.Combine(folder, "future-config.json"); const string data = "{\"Schema\":99,\"Unknown\":\"keep\"}"; File.WriteAllText(future, data);
                var newer = new SettingsStore(future); bool blocked = false; try { newer.Save(); } catch (IOException) { blocked = true; }
                Assert(blocked && File.ReadAllText(future) == data, "Newer file overwritten"); File.Delete(future);
            });
            Test("Settings detect concurrent writers and permit explicit reload", () =>
            {
                var path = Path.Combine(folder, "concurrent-config.json"); var first = new SettingsStore(path); first.Save(); var stale = new SettingsStore(path);
                first.Value.Language = "en"; first.Save(); stale.Value.Density = "compact"; bool rejected = false;
                try { stale.Save(); } catch (IOException) { rejected = true; }
                Assert(rejected && stale.SaveError is not null && new SettingsStore(path).Value.Language == "en", "Overwrote newer data");
                var reloaded = new SettingsStore(path); reloaded.Value.Density = "compact"; reloaded.Save(); reloaded.Save();
                Assert(new SettingsStore(path).Value.Language == "en" && new SettingsStore(path).Value.Density == "compact", "Reload lost settings");
                Assert(!File.Exists(path + ".lock") && !Directory.GetFiles(folder, "concurrent-config.json.*.tmp").Any(), "Save artifacts remain"); File.Delete(path);
            });
            Test("First launch ignores example config and supports existing BOM encodings", () =>
            {
                string dir = Path.Combine(folder, "fresh-config-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string path = Path.Combine(dir, "tka-AudioSwitcher.json");
                File.WriteAllText(Path.Combine(dir, "tka-AudioSwitcher.default.json"), "{\"Language\":\"en\"}");
                var fresh = new SettingsStore(path); Assert(fresh.Value.Language == "de" && fresh.Value.Density == "standard" && !File.Exists(path), "Example treated as user data");
                fresh.Value.Density = "compact"; fresh.Save(); Assert(new SettingsStore(path).Value.Density == "compact", "First explicit save failed");
                foreach (var encoding in new[] { new System.Text.UTF8Encoding(true), (System.Text.Encoding)System.Text.Encoding.Unicode })
                { File.WriteAllText(path, "{\"Schema\":1,\"Language\":\"en\"}", encoding); var store = new SettingsStore(path); Assert(store.LoadError is null && store.Value.Language == "en", "BOM file rejected"); store.Save(); }
                Directory.Delete(dir, true);
            });
            Test("Failed favorite reassignment restores all in-memory metadata and file bytes", () =>
            {
                string path = Path.Combine(folder, "locked-reassignment.json"); var store = new SettingsStore(path);
                var favorite = new Favorite("old-input", "Microphone", Flow.Input);
                store.Value.Favorites.Add(favorite); store.Value.Aliases.Add(new("old-input", Flow.Input, "Desk")); store.Value.DeviceOrder.Add(new("old-input", Flow.Input)); store.Save();
                string before = File.ReadAllText(path), model = JsonSerializer.Serialize(store.Value); using var fake = new FakeAudio(true);
                var testWindow = new MainWindow(fake, store, new StartupService(Path.Combine(folder, "locked-startup"), Environment.ProcessPath)) { VerificationMode = true };
                try
                {
                    bool rejected = false;
                    using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                        try { testWindow.ReassignFavorite(favorite, fake.Devices.Single(d => d.Id == "c")); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { rejected = true; }
                    Assert(rejected && File.ReadAllText(path) == before && JsonSerializer.Serialize(store.Value) == model, "Failed save lost favorite data");
                    Assert(!File.Exists(path + ".lock") && !Directory.GetFiles(folder, "locked-reassignment.json.*.tmp").Any(), "Save artifacts remain");
                }
                finally { testWindow.Stop(); testWindow.Close(); File.Delete(path); }
            });
            Test("Existing schema migration preserves favorites and preferences", () =>
            {
                var path = Path.Combine(folder, "migration-test.json"); File.WriteAllText(path, "{\"Schema\":1,\"Theme\":\"dark\",\"KeepOpen\":true,\"Favorites\":[{\"Id\":\"a\",\"Name\":\"Old favorite\",\"Flow\":0}]}");
                var settings = new SettingsStore(path); settings.Save(); var loaded = new SettingsStore(path).Value;
                Assert(loaded.Schema == 3 && loaded.KeepOpen && loaded.Theme == "dark" && loaded.Favorites.Single().Name == "Old favorite", "Migration lost existing values"); File.Delete(path);
            });
            Test("Ordering preserves groups, directions, unknown IDs and aliases", () =>
            {
                var settings = new Settings { Favorites = new() { new("a", "A", Flow.Output), new("offline", "Offline", Flow.Output) }, DeviceOrder = new() { new("offline", Flow.Output), new("a", Flow.Output), new("unplugged", Flow.Output), new("input", Flow.Input) } };
                var devices = new List<Endpoint> { new("a", "A", Flow.Output), new("b", "B", Flow.Output), new("offline", "Offline", Flow.Output), new("input", "Input", Flow.Input) };
                Assert(DeviceArrangement.Move(settings, devices, devices[0], -1), "Cannot move within favorites");
                Assert(DeviceArrangement.Ordered(settings, devices, Flow.Output).First().Id == "a", "Wrong order");
                Assert(!DeviceArrangement.MoveTo(settings, devices, devices[0], devices[1]), "Crossed favorite group");
                Assert(!DeviceArrangement.MoveTo(settings, devices, devices[0], devices[3]), "Crossed flow");
                Assert(settings.DeviceOrder.Contains(new DeviceKey("unplugged", Flow.Output)) && settings.DeviceOrder.Contains(new DeviceKey("input", Flow.Input)), "Lost disconnected/other-flow ID");
                settings.Aliases.Add(new("a", Flow.Output, "Desk")); settings.Aliases.Add(new("a", Flow.Input, "Mic"));
                Assert(DeviceArrangement.Name(settings, devices[0]) == "Desk" && DeviceArrangement.Name(settings, new("a", "Original", Flow.Input)) == "Mic", "Alias flow collision");
                var path = Path.Combine(folder, "order-test.json"); var store = new SettingsStore(path); store.Value.DeviceOrder = settings.DeviceOrder; store.Value.Aliases = settings.Aliases; store.Save();
                var loaded = new SettingsStore(path); Assert(loaded.Value.DeviceOrder.SequenceEqual(settings.DeviceOrder) && loaded.Value.Aliases.Count == 2, "Order/aliases not persisted"); File.Delete(path);
            });
            Test("Device classification uses form factor and neutral fallback", () =>
            {
                Assert(DeviceGlyph.Detect(new("x", "Headphones misleading name", Flow.Output, 9)) == DeviceKind.Monitor, "Known metadata lost to name heuristic");
                Assert(DeviceGlyph.Detect(new("x", "USB Webcam", Flow.Input, 4)) == DeviceKind.Camera, "Webcam was not identified");
                Assert(DeviceGlyph.Detect(new("x", "S/PDIF", Flow.Output)) == DeviceKind.Digital, "Digital device not identified");
                Assert(DeviceGlyph.Detect(new("x", "Unknown hardware", Flow.Output)) == DeviceKind.Generic, "Unknown hardware misrepresented");
            });
            Test("Peak display states and measured peak hold", () =>
            {
                var meter = new PeakMeter(); var now = DateTimeOffset.UtcNow;
                meter.Update(0, false, now); Assert(meter.State == SignalState.NoSignal, "Silence not distinguished");
                meter.Update(.5f, false, now); meter.Update(.1f, false, now.AddMilliseconds(200)); Assert(meter.State == SignalState.Signal && meter.HeldPeak == .5f, "Peak hold missing");
                meter.Update(.1f, false, now.AddSeconds(1)); Assert(meter.HeldPeak < .5f && meter.HeldPeak >= .1f, "Peak did not decay");
                meter.Update(.8f, true, now); Assert(meter.State == SignalState.Muted && meter.Value == 0, "Muted input incorrectly shows activity");
                meter.Update(null, false, now); Assert(meter.State == SignalState.Unavailable, "Unavailable incorrectly labeled silence");
                meter.Update(float.NaN, false, now); Assert(meter.State == SignalState.Unavailable, "Invalid peak accepted");
            });
            Test("Off-screen companion placement is clamped", () =>
            {
                var bounds = MainWindow.ClampWindow(-20000, 30000, 900, 700, 0, 0, 1280, 720);
                Assert(bounds.Left >= 0 && bounds.Top >= 0 && bounds.Right <= 1280 && bounds.Bottom <= 720, "Window remains off screen");
                bounds = MainWindow.ClampWindow(0, 0, 5000, 5000, -1920, 0, 0, 1080);
                Assert(bounds.Left >= -1920 && bounds.Right <= 0 && bounds.Bottom <= 1080, "Negative-coordinate monitor broken");
            });
            Test("Real startup shortcut creation, moved path detection and removal in isolated folder", () =>
            {
                string startupFolder = Path.Combine(folder, "Isolated startup"); var service = new StartupService(startupFolder, Path.Combine(folder, "App with spaces", "tka-AudioSwitcher.exe"));
                Assert(!service.Inspect().Exists, "Unexpected shortcut"); service.SetEnabled(true); Assert(service.Inspect().Current, "Shortcut target/args not confirmed");
                var moved = new StartupService(startupFolder, Path.Combine(folder, "Moved app", "tka-AudioSwitcher.exe")); Assert(!moved.Inspect().Current, "Moved app not detected");
                moved.SetEnabled(true); Assert(moved.Inspect().Current && !service.Inspect().Current, "Shortcut did not update");
                moved.SetEnabled(false); Assert(!File.Exists(moved.LinkPath), "Shortcut not removed"); Directory.Delete(startupFolder);
            });
            Test("Real Windows endpoints and levels (read only)", () =>
            {
                using var real = new CoreAudio(); var endpoints = real.Enumerate();
                foreach (var flow in Enum.GetValues<Flow>()) foreach (var role in Enum.GetValues<Role>()) real.Default(flow, role);
                var peakChecks = new List<object>();
                foreach (var endpoint in endpoints)
                {
                    var level = real.GetLevel(endpoint.Id); Assert(level.Volume is >= 0 and <= 1, "Invalid volume");
                    try { float peak = real.GetPeak(endpoint.Id); Assert(float.IsFinite(peak) && peak is >= 0 and <= 1, "Invalid real endpoint peak"); peakChecks.Add(new { endpoint.Id, available = true, peak }); }
                    catch (System.Runtime.InteropServices.COMException error) { peakChecks.Add(new { endpoint.Id, available = false, error = error.HResult }); }
                }
                real.ReleaseMeters();
                var sessions = Enum.GetValues<Flow>().SelectMany(real.ActiveSessions).ToList();
                // Read-only probe of the per-app routing interface (validates the undocumented vtable layout).
                var appRouting = Enum.GetValues<Flow>().SelectMany(flow => Enum.GetValues<Role>().Select(role => new { flow, role, endpoint = real.GetAppEndpoint((uint)Environment.ProcessId, flow, role) })).ToList();
                Assert(appRouting.All(x => x.endpoint is null), "Unexpected per-app assignment for verification process");
                Assert(real.NotificationsRegistered, "CoreAudio device notifications could not be registered");
                var bluetoothState = real.BluetoothConnectionState();
                File.WriteAllText(Path.Combine(folder, "live-audio.json"), JsonSerializer.Serialize(new { endpoints, peakChecks, sessions, appRouting, notifications = real.NotificationsRegistered, bluetoothState, readOnly = true }, new JsonSerializerOptions { WriteIndented = true }));
            });
            Test("Native tray icon creation and disposal", () =>
            {
                using var iconStream = Theme.Resource("Assets/App-quiet.ico");
                using var icon = new System.Drawing.Icon(iconStream);
                using var notify = new System.Windows.Forms.NotifyIcon { Icon = icon, Text = "tka-AudioSwitcher verification", Visible = true };
                using var menu = new System.Windows.Forms.ContextMenuStrip();
                menu.Items.Add("Verification"); notify.ContextMenuStrip = menu; notify.Visible = false;
            });
            Test("EXE icons: default (index 0) is A classic, B quiet is selectable as index 1", () =>
            {
                string exe = Environment.ProcessPath!;
                Assert(NativeIcons.Count(exe) == 2, $"EXE has {NativeIcons.Count(exe)} icons instead of 2");
                Assert(NativeIcons.Dominant(exe, 0) == "#026FA9", $"Icon 0 is {NativeIcons.Dominant(exe, 0)}, not A base color");
                Assert(NativeIcons.Dominant(exe, 1) == "#3E7273", $"Icon 1 is {NativeIcons.Dominant(exe, 1)}, not B base color");
            });
            Test("Design 1.6.9: speaker logo (proposal 2) without background, radius 6, filling the width, base color + one accent, ICO with alpha", () =>
            {
                foreach (var scheme in new[] { "classic", "quiet" })
                {
                    using var stream = Theme.Resource($"Assets/App-{scheme}.svg");
                    var shapes = System.Xml.Linq.XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName is "rect" or "path").Select(e => (Kind: e.Name.LocalName, Fill: (string)e.Attribute("fill")!,
                        R: e.Name.LocalName == "rect" ? (double)e.Attribute("rx")! : 6,
                        Bounds: e.Name.LocalName == "path" ? Geometry.Parse((string)e.Attribute("d")!).Bounds : new Rect((double)e.Attribute("x")!, (double)e.Attribute("y")!, (double)e.Attribute("width")!, (double)e.Attribute("height")!))).ToList();
                    var light = Theme.Palette(scheme, false);
                    string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
                    string primary = Hex(light["action-primary"]), accent = Hex(light["attention"]);
                    // Speaker (one path, base color) + two sound bars (rects radius 6, accent), the right bar taller; width fills 0..256.
                    var speaker = shapes.Where(s => s.Kind == "path").ToList(); var bars = shapes.Where(s => s.Kind == "rect").OrderBy(s => s.Bounds.X).ToList();
                    Assert(speaker.Count == 1 && speaker[0].Fill.ToUpperInvariant() == primary && bars.Count == 2 && bars.All(b => b.R == 6 && b.Fill.ToUpperInvariant() == accent) && bars[1].Bounds.Height > bars[0].Bounds.Height, "Logo motif differs from proposal 2: " + scheme);
                    double left = shapes.Min(s => s.Bounds.Left), right = shapes.Max(s => s.Bounds.Right), top = shapes.Min(s => s.Bounds.Top), bottom = shapes.Max(s => s.Bounds.Bottom);
                    Assert(Math.Abs(left) < .5 && Math.Abs(right - 256) < .5 && top >= 0 && bottom <= 256 && bottom - top >= 220 && Math.Abs((top + bottom) / 2 - 128) < 2, "Logo does not fill the 256 grid centered: " + scheme);
                    Assert(!shapes.Any(s => s.Bounds.Width >= 250 && s.Bounds.Height >= 250), "Logo has a background tile: " + scheme);
                    foreach (var background in new[] { "#F3F3F3", "#FFFFFF", "#1A1A1A", "#121212" })
                        foreach (var fill in shapes.Select(r => r.Fill).Distinct())
                            Assert(Theme.Contrast((Color)ColorConverter.ConvertFromString(fill), (Color)ColorConverter.ConvertFromString(background)) >= 3, $"Logo color {fill} below 3:1 on {background}");
                    using var icoStream = Theme.Resource($"Assets/App-{scheme}.ico");
                    var decoder = new IconBitmapDecoder(icoStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    var sizes = decoder.Frames.Select(f => f.PixelWidth).ToHashSet();
                    Assert(new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 }.All(sizes.Contains), "ICO sizes missing: " + scheme);
                    var big = decoder.Frames.First(f => f.PixelWidth == 32); var pixels = new byte[32 * 32 * 4];
                    new FormatConvertedBitmap(big, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, 32 * 4, 0);
                    Assert(pixels[3] == 0, "ICO corner is not transparent: " + scheme);
                }
            });
            if (args.Contains("--verify-live-idempotent"))
                Test("Real COM setters with unchanged values", () =>
                {
                    using var real = new CoreAudio();
                    foreach (var flow in Enum.GetValues<Flow>()) foreach (var role in Enum.GetValues<Role>())
                    {
                        var id = real.Default(flow, role); if (id is null) continue;
                        real.SetDefault(id, role); Assert(real.Default(flow, role) == id, "Default readback differs");
                    }
                    foreach (var endpoint in real.Enumerate())
                    {
                        var before = real.GetLevel(endpoint.Id); real.SetVolume(endpoint.Id, before.Volume); real.SetMute(endpoint.Id, before.Muted);
                        var after = real.GetLevel(endpoint.Id); Assert(Math.Abs(after.Volume - before.Volume) < .011 && after.Muted == before.Muted, "Level changed");
                    }
                });
            // Each pass gets an independent fixture: companion close now persists language and placement.
            var config = new SettingsStore(Path.Combine(folder, "capture-settings-" + Guid.NewGuid().ToString("N") + ".json"));
            using var demo = new FakeAudio(true);
            config.Value.Favorites = new() { new("a", "Kopfhörer · USB Audio", Flow.Output), new("c", "Mikrofon · USB Audio", Flow.Input), new("offline", "Bluetooth-Headset", Flow.Output) };
            Theme.Apply(config.Value);
            window = new MainWindow(demo, config, new StartupService(Path.Combine(folder, "UI startup"), Path.Combine(folder, "tka-AudioSwitcher.exe"))) { VerificationMode = true, ShowActivated = false, Left = 60, Top = 60, MaxHeight = Math.Max(240, SystemParameters.WorkArea.Height - 16) };
            Window S() => window!.SettingsView ?? throw new Exception("Settings window not open");
            window.Show();
            window.RefreshMeters();
            int readsBeforeHide = demo.PeakReads; window.Hide(); await Task.Delay(250); window.RefreshMeters();
            Test("Hidden popup stops metering and releases interfaces", () => Assert(demo.PeakReads == readsBeforeHide && demo.MeterReleases > 0, "Hidden window still reads peaks"));
            window.Show(); window.ShowSettings(); int readsBeforeSettings = demo.PeakReads; window.RefreshMeters();
            Test("Settings open in their own window beside the popup: no meters, no exit controls, popup keeps the devices", () =>
            {
                var settingsView = window.SettingsView; Assert(settingsView is not null && !ReferenceEquals(settingsView, window) && ReferenceEquals(settingsView.Owner, window) && !Descendants(settingsView).OfType<PeakMeter>().Any() && Descendants(window).OfType<PeakMeter>().Count() == 2, "Settings are not a separate window beside the device popup");
                Assert(!Descendants(settingsView!).OfType<Button>().Any(b => AutomationProperties.GetName(b).Contains("beenden")), "Settings still contain exit action");
            });
            window.CloseSettings(); window.ShowDevices(); window.RefreshMeters();
            Test("Visible device popup reads current peaks", () => Assert(demo.PeakReads > readsBeforeSettings && Descendants(window).OfType<PeakMeter>().Count() == 2, "Visible meters missing"));
            Test("Every popup button is hit-testable at its center; a click on the logo opens the manual", () =>
            {
                window.UpdateLayout(); var size = new Rect(0, 0, window.ActualWidth, window.ActualHeight);
                foreach (var button in Descendants(window).OfType<Button>().Where(b => b.IsVisible && b.IsEnabled && b.ActualWidth > 0))
                {
                    var center = button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight / 2), window); if (!size.Contains(center)) continue;
                    bool inside = false;
                    for (var node = window.InputHitTest(center) as DependencyObject; node is not null && !inside; node = VisualTreeHelper.GetParent(node)) inside = ReferenceEquals(node, button);
                    Assert(inside, "Button does not receive the mouse at its center: " + AutomationProperties.GetName(button));
                }
                var logo = Descendants(window).OfType<Button>().Single(b => b.Style == Application.Current.FindResource("LogoButton"));
                Assert(AutomationProperties.GetName(logo) == "Handbuch öffnen", "Logo is not the manual button");
                logo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var opened = Application.Current.Windows.OfType<ManualWindow>().SingleOrDefault(); Assert(opened is not null, "Logo click did not open the manual"); opened!.Close();
            });
            Test("Meters share section heading height and redundant hint is absent", () =>
            {
                window.UpdateLayout();
                var headings = Descendants(window).OfType<TextBlock>().Where(t => t.Text is "Lautsprecher" or "Mikrofon").ToArray();
                foreach (var meter in Descendants(window).OfType<PeakMeter>())
                {
                    double y = meter.TransformToAncestor(window).Transform(new Point(0, meter.ActualHeight / 2)).Y;
                    Assert(headings.Any(t => Math.Abs(t.TransformToAncestor(window).Transform(new Point(0, t.ActualHeight / 2)).Y - y) < 5), "Meter is outside heading");
                }
                Assert(!Descendants(window).OfType<TextBlock>().Any(t => t.Text.Contains("Griff: sortieren")), "Redundant hint remains");
            });
            Test("Wheel distance honors Windows line, page, disabled and fractional modes", () =>
            {
                Assert(DocumentWheelScroll.Distance(-120, 3, 20, 500) == 60, "Three-line notch");
                Assert(DocumentWheelScroll.Distance(120, 3, 20, 500) == -60, "Reverse direction");
                Assert(DocumentWheelScroll.Distance(-60, 3, 20, 500) == 30, "Fractional notch");
                Assert(DocumentWheelScroll.Distance(-120, -1, 20, 500) == 500, "Page mode");
                Assert(DocumentWheelScroll.Distance(-120, 0, 20, 500) == 0, "Disabled mode");
            });
            foreach (var variant in new[] { "quiet", "classic" }) foreach (var theme in new[] { "light", "dark" })
            {
                config.Value.Variant = variant; config.Value.Theme = theme; Theme.Apply(config.Value); window.ShowDevices();
                await Capture(window, Path.Combine(folder, $"devices-{variant}-{theme}.png"));
            }
            window.ShowDevices(); window.UpdateLayout();
            Test("Design 1.4: no visibly outlined buttons; tool groups tinted without border", () =>
            {
                var buttons = Descendants(window).OfType<Button>().ToList();
                Assert(buttons.Count > 8, "Too few buttons found");
                foreach (var button in buttons)
                {
                    bool outline = button.BorderThickness != new Thickness(0) && button.BorderBrush is SolidColorBrush brush && brush.Color.A > 0;
                    Assert(!outline, "Outlined button: " + AutomationProperties.GetName(button));
                    if (button.Template.FindName("Surface", button) is Border surface)
                        Assert(surface.BorderThickness == new Thickness(0) || surface.BorderBrush is not SolidColorBrush { Color.A: > 0 }, "Outlined template: " + AutomationProperties.GetName(button));
                }
                var groups = Descendants(window).OfType<Border>().Where(b => b.CornerRadius == new CornerRadius(8) && b.Child is StackPanel panel && panel.Children.OfType<Button>().Any()).ToList();
                Assert(groups.Count >= 1, "Header tool group missing");
                foreach (var group in groups)
                {
                    var tint = ((SolidColorBrush)group.Background).Color;
                    Assert(tint.A > 0 && tint.A <= 64 && group.BorderThickness == new Thickness(0) && group.Padding == new Thickness(2), "Tool group not a light tint without border");
                    // 1.4.1: buttons inside a bar 28 x 26, the bar 30 high.
                    Assert(Math.Abs(group.ActualHeight - 30) < .5 && ((StackPanel)group.Child).Children.OfType<Button>().All(b => Math.Abs(b.ActualHeight - 26) < .5 && Math.Abs(b.ActualWidth - 28) < .5), "Tool bar is not 30 with 28 x 26 buttons");
                }
                Assert(buttons.Where(b => b.Style is null || b.Style == Application.Current.FindResource("PrimaryButton")).All(b => Math.Abs(b.ActualHeight - 30) < .5), "Standard button not 30 high");
                Assert(Descendants(window).OfType<Button>().Any(b => b.Content is TextBlock { Text: var text } block && text == Theme.BuildId && block.FontFamily == Theme.UiFont && b.Style == Application.Current.FindResource("BuildButton")), "Build identity button missing or not in the UI font (spec 1.6.21: no monospace)");
                // GitHub updates: "Check for updates" beside the build identity, same quiet style; self-tests never go online.
                Assert(Descendants(window).OfType<Button>().Any(b => b.Content is TextBlock { Text: "Nach Updates suchen" } && b.Style == Application.Current.FindResource("BuildButton") && b.IsEnabled), "Update button missing beside the build identity");
                Assert(!window.DueForUpdateCheck(DateTimeOffset.UtcNow), "Verification window would ask GitHub");
                var stars = buttons.Where(b => AutomationProperties.GetName(b) is string n && (n.StartsWith("Favorit entfernen", StringComparison.Ordinal) || n.StartsWith("Als Favorit", StringComparison.Ordinal))).ToList();
                Assert(stars.Count > 0 && stars.All(b => b.Content is FrameworkElement { Width: MainWindow.StarSize } && Math.Abs(b.ActualHeight - 30) < .5), "Favorite stars are not 26 in a 30 button");
                var ranks = stars.Select(b => b.Content).OfType<Grid>().SelectMany(g => g.Children.OfType<System.Windows.Shapes.Path>()).ToList();
                Assert(ranks.Count > 0 && ranks.All(p => { var ink = p.Data.Bounds; double s = MainWindow.StarSize / 24; return Math.Abs(ink.Left + ink.Width / 2 - MainWindow.StarCenter.X * s) < .05 && Math.Abs(ink.Top + ink.Height / 2 - MainWindow.StarCenter.Y * s) < .05 && ink.Height > 6; }),
                    "Rank number is not centered on the star body");
            });
            Test("Design 1.6.12: logo ink has equal gaps to top frame, header line and left frame", () =>
            {
                window.UpdateLayout();
                var logo = Descendants(window).OfType<Button>().Single(b => AutomationProperties.GetName(b) == "Handbuch öffnen");
                var line = Descendants(window).OfType<Border>().First(b => b.BorderThickness == new Thickness(0, 0, 0, 1) && b.Child is DockPanel);
                int w = (int)Math.Ceiling(window.ActualWidth), h = (int)Math.Ceiling(window.ActualHeight);
                var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); bitmap.Render(window);
                var pixels = new byte[w * h * 4]; bitmap.CopyPixels(pixels, w * 4, 0);
                var bg = ((SolidColorBrush)Theme.Brush("header-bg")).Color;
                var box = logo.TransformToAncestor(window).TransformBounds(new Rect(0, 0, logo.ActualWidth, logo.ActualHeight));
                int minX = int.MaxValue, minY = int.MaxValue, maxY = -1;
                for (int y = (int)box.Top; y < (int)Math.Ceiling(box.Bottom); y++) for (int x = (int)box.Left; x < (int)Math.Ceiling(box.Right); x++)
                {
                    int i = (y * w + x) * 4;
                    if (Math.Abs(pixels[i + 2] - bg.R) + Math.Abs(pixels[i + 1] - bg.G) + Math.Abs(pixels[i] - bg.B) > 120) { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
                }
                double frameTop = window.BorderThickness.Top, frameLeft = window.BorderThickness.Left;
                double lineTop = line.TransformToAncestor(window).Transform(new Point(0, line.ActualHeight - 1)).Y;
                double top = minY - frameTop, left = minX - frameLeft, bottom = lineTop - (maxY + 1);
                Assert(maxY > 0 && Math.Abs(top - bottom) <= 1 && Math.Abs(top - left) <= 1, $"Logo gaps differ: top {top}, bottom {bottom}, left {left}");
            });
            Test("Design 1.6.12: disconnected rows lighter grey, favorite stars in logo orange and paler when disconnected", () =>
            {
                var rows = Descendants(window).OfType<Button>().Where(b => b.Style == Application.Current.FindResource("GhostButton") && AutomationProperties.GetName(b).StartsWith("Verwenden: ", StringComparison.Ordinal)).ToList();
                var offline = rows.Where(b => AutomationProperties.GetItemStatus(b) == "Nicht verbunden").ToList();
                Assert(offline.Count > 0 && rows.Count > offline.Count, "Synthetic data lacks connected or disconnected rows");
                foreach (var row in rows)
                {
                    bool gone = offline.Contains(row);
                    var star = ((Grid)row.Parent).Children.OfType<Button>().Single(b => Grid.GetColumn(b) == 1);
                    Assert(((FrameworkElement)row.Content).Opacity == (gone ? MainWindow.UnavailableOpacity : 1) && ((FrameworkElement)star.Content).Opacity == (gone ? MainWindow.UnavailableOpacity : 1),
                        "Wrong availability opacity: " + AutomationProperties.GetName(row));
                }
                // The star of a connected favorite shows the exact logo orange (attention), not the darker text tone.
                var orange = ((SolidColorBrush)Theme.Brush("attention")).Color; var dark = ((SolidColorBrush)Theme.Brush("attention-text")).Color;
                var favorite = rows.Except(offline).Select(r => ((Grid)r.Parent).Children.OfType<Button>().Single(b => Grid.GetColumn(b) == 1)).First(b => AutomationProperties.GetName(b).StartsWith("Favorit entfernen", StringComparison.Ordinal));
                var content = (FrameworkElement)favorite.Content;
                var bitmap = new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth), (int)Math.Ceiling(content.ActualHeight), 96, 96, PixelFormats.Pbgra32); bitmap.Render(content);
                var pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4]; bitmap.CopyPixels(pixels, bitmap.PixelWidth * 4, 0);
                int Count(Color c) { int n = 0; for (int i = 0; i < pixels.Length; i += 4) if (pixels[i + 3] == 255 && Math.Abs(pixels[i + 2] - c.R) <= 2 && Math.Abs(pixels[i + 1] - c.G) <= 2 && Math.Abs(pixels[i] - c.B) <= 2) n++; return n; }
                Assert(Count(orange) > 40 && (orange == dark || Count(dark) == 0), $"Favorite star is not the logo orange #{orange.R:X2}{orange.G:X2}{orange.B:X2}");
            });
            double standardHeight = window.ActualHeight;
            var standardFonts = Descendants(window).OfType<TextBlock>().Where(t => t.Text.Length > 0).Select(t => t.FontSize).ToArray();
            config.Value.Density = "compact"; window.ShowDevices();
            await Capture(window, Path.Combine(folder, "devices-compact.png"));
            Test("Compact layout reduces height with identical text sizes and accessible targets", () =>
            {
                Assert(window.ActualHeight < standardHeight - 20, "Compact layout did not reduce spacing");
                Assert(standardFonts.SequenceEqual(Descendants(window).OfType<TextBlock>().Where(t => t.Text.Length > 0).Select(t => t.FontSize)), "Compact changed text sizes/content");
                // Spec 1.6.21, 13.1: the build identity button is 24 high by design.
                var small = Descendants(window).OfType<Button>().Where(b => b.ActualHeight < (b.Style == Application.Current.FindResource("HeaderIconButton") ? 26 : b.Style == Application.Current.FindResource("BuildButton") ? 24 : 28)).Select(b => AutomationProperties.GetName(b) + " " + b.ActualHeight).ToList();
                Assert(small.Count == 0, "Compact buttons are too small: " + string.Join(", ", small));
            });
            config.Value.Density = "standard"; window.ShowDevices();
            {
                // Priority highlighting: output "a" is active although favorite "b" ranks first (attention), microphone "c" follows the order (accent).
                var favorites = config.Value.Favorites.ToList(); var order = config.Value.DeviceOrder.ToList(); var (variant, theme) = (config.Value.Variant, config.Value.Theme);
                config.Value.AutoPriority = true; config.Value.Favorites.Insert(0, new("b", "Lautsprecher", Flow.Output));
                config.Value.DeviceOrder = new() { new("b", Flow.Output), new("a", Flow.Output) };
                foreach (var t in new[] { "light", "dark" })
                {
                    config.Value.Variant = "classic"; config.Value.Theme = t; Theme.Apply(config.Value); window.ShowDevices(); // manual image: primary scheme A
                    await Capture(window, Path.Combine(folder, $"devices-priority-{t}.png"));
                }
                Test("Priority highlighting marks override and priority choices", () =>
                {
                    var texts = Descendants(window).OfType<TextBlock>().Select(t => t.Text).ToList();
                    Assert(texts.Any(t => t.Contains("manuell gewählt")) && texts.Any(t => t.Contains("nach Priorität")), "Priority state captions missing");
                    // App palette (2026-12-08): by priority = accent-muted, manual = attention-muted, never the green success tint.
                    Color Role(string key) => ((SolidColorBrush)Application.Current.FindResource(key)).Color;
                    var tints = Descendants(window).OfType<Button>().Select(b => b.Background).OfType<SolidColorBrush>().Select(b => b.Color).ToList();
                    Assert(tints.Contains(Role("accent-muted")) && tints.Contains(Role("attention-muted")) && !tints.Contains(Role("success-muted")), "Active rows are not accent (automatic) / attention (manual)");
                });
                // Sound on headset P, microphone on headset A: the active microphone row warns.
                demo.Bluetooth["a"] = "P"; demo.Bluetooth["c"] = "A"; window.ShowDevices();
                await Capture(window, Path.Combine(folder, "devices-mixed-bluetooth.png"));
                Test("Two Bluetooth headsets for sound and microphone show a warning", () =>
                    Assert(Descendants(window).OfType<TextBlock>().Count(t => t.Text.Contains("zwei Bluetooth-Headsets")) == 2 && demo.Writes == 0, "Mixed Bluetooth warning missing or audio written"));
                Test("Mixed Bluetooth detection needs two different headsets", () =>
                {
                    Assert(AutoPriority.MixedBluetooth(demo, "c", "a"), "Different headsets not detected");
                    demo.Bluetooth["c"] = "P"; Assert(!AutoPriority.MixedBluetooth(demo, "c", "a"), "Same headset reported as mixed");
                    demo.Bluetooth.Remove("c"); Assert(!AutoPriority.MixedBluetooth(demo, "c", "a"), "Wired microphone reported as mixed");
                });
                demo.Bluetooth.Clear();
                Test("Automation checks fully only on notification, Bluetooth change or fallback interval", () =>
                {
                    var start = DateTimeOffset.UtcNow; int writes = demo.Writes;
                    Assert(window.AutoWatch(start, force: true), "Forced check skipped");
                    Assert(window.AutoWatch(start.AddSeconds(1.5)), "No full check while a headset is still settling");
                    var quiet = start + MainWindow.SettleWindow;
                    Assert(!window.AutoWatch(quiet.AddSeconds(1)), "Full check without a reason after settling");
                    demo.ConnectionState = "AABBCCDDEEFF=0";
                    Assert(window.AutoWatch(quiet.AddSeconds(3)), "Bluetooth connection change ignored");
                    Assert(window.AutoWatch(quiet.AddSeconds(4.5)), "Settling period after a Bluetooth change missing");
                    var calm = quiet.AddSeconds(3) + MainWindow.SettleWindow;
                    Assert(!window.AutoWatch(calm.AddSeconds(1)), "Repeated check for the same Bluetooth state");
                    Assert(window.AutoWatch(quiet.AddSeconds(4.5) + MainWindow.FullCheckInterval), "Fallback check missing");
                    Assert(demo.Writes == writes, "Checks without device changes wrote audio settings");
                    demo.ConnectionState = "";
                });
                config.Value.AutoPriority = false; config.Value.Favorites = favorites; config.Value.DeviceOrder = order;
                config.Value.Variant = variant; config.Value.Theme = theme; Theme.Apply(config.Value); window.ShowDevices();
            }
            Test("Same-named microphone stays separate until confirmed reassignment", () =>
            {
                var original = config.Value.Favorites.ToList();
                config.Value.Favorites = config.Value.Favorites.Select(f => f.Id == "c" ? f with { Id = "previous-microphone-id" } : f).ToList();
                config.Value.Aliases.Add(new("previous-microphone-id", Flow.Input, "Webcam")); config.Save();
                window.Refresh(true); window.UpdateLayout();
                Assert(config.Value.Favorites.Any(f => f.Id == "previous-microphone-id") && !config.Value.Favorites.Any(f => f.Id == "c"), "Refresh silently reassigned a name");
                int writes = demo.Writes;
                void OpenConfirmation()
                {
                    Click(window, "Gerät sortieren oder umbenennen: Mikrofon · USB Audio");
                    var menu = window.ActiveDeviceMenu ?? throw new Exception("Missing menu");
                    menu.Items.OfType<MenuItem>().Single(m => AutomationProperties.GetName(m).StartsWith("Getrennten Favoriten zuordnen:", StringComparison.Ordinal)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    menu.IsOpen = false;
                }
                void Review(bool transfer)
                {
                    Exception? failure = null;
                    window.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        Window? dialog = null;
                        try
                        {
                            dialog = Application.Current.Windows.OfType<Window>().Single(w => w.Title == "Favorit zuordnen");
                            SaveCapture(dialog, Path.Combine(folder, "favorite-reassignment.png"));
                            Click(dialog, transfer ? "Favorit übernehmen" : "Abbrechen");
                        }
                        catch (Exception error) { failure = error; }
                        finally { if (dialog?.IsVisible == true) dialog.Close(); }
                    }));
                    OpenConfirmation();
                    if (failure is not null) throw failure;
                }
                Review(false);
                Assert(config.Value.Favorites.Any(f => f.Id == "previous-microphone-id"), "Cancel reassigned favorite");
                Review(true); window.UpdateLayout();
                Assert(DeviceArrangement.Name(config.Value, demo.Devices.Single(d => d.Id == "c")) == "Webcam", "Lost custom name");
                Assert(Descendants(window).OfType<Button>().Count(b => AutomationProperties.GetName(b) == "Verwenden: Webcam") == 1, "Duplicate microphone row remains");
                Assert(new SettingsStore(config.Path).Value.Favorites.Any(f => f.Id == "c") && !config.Value.Favorites.Any(f => f.Id == "previous-microphone-id"), "Confirmed ID not saved");
                Assert(demo.Writes == writes, "Reassignment switched actual audio");
                config.Value.Aliases.RemoveAll(a => a.Flow == Flow.Input); config.Value.Favorites = original; config.Save(); window.Refresh(true); window.UpdateLayout();
                Assert(Descendants(window).OfType<Button>().Count(b => AutomationProperties.GetName(b) == "Verwenden: Mikrofon · USB Audio") == 1, "Duplicate microphone row remains");
            });
            Test("Configuration warning remains visible after a successful audio action", () =>
            {
                var path = Path.Combine(folder, "blocked-ui.json"); const string invalid = "{invalid"; File.WriteAllText(path, invalid);
                var blockedStore = new SettingsStore(path); using var fake = new FakeAudio();
                var blockedWindow = new MainWindow(fake, blockedStore, new StartupService(Path.Combine(folder, "blocked-ui-startup"), Environment.ProcessPath)) { VerificationMode = true, ShowActivated = false };
                try
                {
                    blockedWindow.Show(); blockedWindow.UpdateLayout(); Click(blockedWindow, "Verwenden: Lautsprecher · Monitor");
                    Assert(fake.Default(Flow.Output, Role.Multimedia) == "b", "Fake audio did not switch");
                    var warning = Descendants(blockedWindow).OfType<TextBlock>().Single(t => AutomationProperties.GetName(t) == "Configuration warning");
                    Assert(warning.Visibility == Visibility.Visible && warning.Text.Contains("Einstellungen nicht verfügbar"), "Load warning disappeared");
                    SaveCapture(blockedWindow, Path.Combine(folder, "configuration-warning.png"));
                    Assert(File.ReadAllText(path) == invalid, "Malformed settings overwritten by device action");
                }
                finally { blockedWindow.Stop(); blockedWindow.Close(); File.Delete(path); }
            });
            Test("WPF device selection, expansion and favorite persistence", () =>
            {
                Click(window, "Weitere Geräte"); window.UpdateLayout();
                Click(window, "Verwenden: Lautsprecher · Monitor");
                Assert(demo.Default(Flow.Output, Role.Multimedia) == "b", "Device button did not switch");
                Click(window, "Als Favorit markieren: Lautsprecher · Monitor");
                Assert(new SettingsStore(config.Path).Value.Favorites.Any(f => f.Id == "b"), "Star did not persist");
                Click(window, "Favorit entfernen: Lautsprecher · Monitor");
                Assert(!new SettingsStore(config.Path).Value.Favorites.Any(f => f.Id == "b"), "Star did not remove");
                Click(window, "Verwenden: Kopfhörer · USB Audio"); window.Refresh(true);
            });
            Test("WPF grip menu reorders and aliases preserve original tooltip", () =>
            {
                window.UpdateLayout(); Click(window, "Gerät sortieren oder umbenennen: Kopfhörer");
                var menu = window.ActiveDeviceMenu ?? throw new Exception("Grip did not open menu");
                var move = menu.Items.OfType<MenuItem>().First(m => m.IsEnabled && AutomationProperties.GetName(m) is "Nach oben" or "Nach unten");
                move.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); menu.IsOpen = false;
                Assert(new SettingsStore(config.Path).Value.DeviceOrder.Any(k => k.Id == "a"), "Menu order not saved");
                window.SetAlias(demo.Devices[0], "Schreibtisch"); window.UpdateLayout();
                var deviceButton = Descendants(window).OfType<Button>().Single(b => AutomationProperties.GetName(b) == "Verwenden: Schreibtisch");
                Assert(deviceButton.ToolTip?.ToString()?.Contains(demo.Devices[0].Name) == true, "Original name lost");
                window.SetAlias(demo.Devices[0], "");
            });
            config.Value.Variant = "quiet"; config.Value.Theme = "dark"; Theme.Apply(config.Value); window.ShowSettings();
            Test("Density selector offers only Normal (default) and Compact", () =>
            {
                var combo = Descendants(S()).OfType<ComboBox>().Single(c => AutomationProperties.GetName(c) == "Abstände");
                Assert(combo.Items.Cast<string>().SequenceEqual(new[] { "Normal (Standard)", "Kompakt" }) && combo.SelectedIndex == 0, "Unexpected density choices/default");
                combo.SelectedIndex = 1;
                Assert(new SettingsStore(config.Path).Value.Density == "compact", "Layout selection not persisted");
            });
            await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            await Capture(S(), Path.Combine(folder, "settings-compact.png"));
            config.Value.Density = "standard"; window.ShowSettings();
            await Capture(S(), Path.Combine(folder, "settings.png"));
            if (Descendants(S()).OfType<ScrollViewer>().FirstOrDefault(s => s.ScrollableHeight > 0) is ScrollViewer settingsScroll)
            {
                settingsScroll.ScrollToEnd(); S().UpdateLayout();
                await Capture(S(), Path.Combine(folder, "settings-end.png"));
                settingsScroll.ScrollToHome(); S().UpdateLayout();
            }
            // tka App-Designspezifikation 1.4.0, chapter 19: measured contrast, flat controls, drop-down family, scheme switch, changelog format.
            Test("Design 1.4: measured contrast of all approved color pairs in all four palettes", () =>
            {
                var failures = new List<string>();
                foreach (var scheme in new[] { "quiet", "classic" }) foreach (var dark in new[] { false, true })
                {
                    var r = Theme.Derived(scheme, dark); string name = scheme + (dark ? "-dark" : "-light");
                    void Pair(string label, Color fore, Color back, double minimum) { double ratio = Theme.Contrast(fore, back); if (ratio < minimum) failures.Add($"{name} {label}: {ratio:0.00} < {minimum}"); }
                    Color On(string tint, Color under) => Theme.Over(r[tint], under);
                    foreach (var surface in new[] { "bg-base", "bg-surface", "bg-elevated" })
                        foreach (var text in new[] { "text-primary", "text-muted", "accent-text", "attention-text", "error-text" }) Pair(text + "/" + surface, r[text], r[surface], 4.5);
                    foreach (var tint in new[] { "ToolGroup", "ToolHover", "ToolPressed" }) { Pair("text-primary/" + tint, r["text-primary"], On(tint, r["bg-base"]), 4.5); Pair("text-muted/" + tint, r["text-muted"], On(tint, r["bg-base"]), 4.5); }
                    Pair("accent-text/accent-muted", r["accent-text"], r["accent-muted"], 4.5);
                    Pair("attention-text/attention-muted", r["attention-text"], r["attention-muted"], 4.5);
                    Pair("success-text/success-muted", r["success-text"], On("success-muted", r["bg-base"]), 4.5);
                    Pair("text-on-action/action-primary", r["text-on-action"], r["action-primary"], 4.5);
                    Pair("text-on-action/action-hover", r["text-on-action"], r["action-hover"], 4.5);
                    // Header: title in header-text on header-bg; tools in HeaderInk on the bar (A: white on 20 % darker orange, exception EX-01).
                    Pair("header-text/header-bg", r["header-text"], r["header-bg"], 4.5);
                    var bar = On("HeaderGroup", r["header-bg"]);
                    Pair("HeaderInk/HeaderGroup", r["HeaderInk"], bar, 4.5);
                    Pair("HeaderInk/HeaderHover", r["HeaderInk"], Theme.Over(r["HeaderHover"], bar), 4.5);
                    Pair("HeaderInk/HeaderPressed", r["HeaderInk"], Theme.Over(r["HeaderPressed"], bar), 4.5);
                    // Non-text: focus ring, input borders, slider fill/handle, switch knob: at least 3:1.
                    foreach (var surface in new[] { "bg-base", "bg-surface" }) { Pair("accent ring/" + surface, r["accent"], r[surface], 3); Pair("text-muted handle/" + surface, r["text-muted"], r[surface], 3); }
                    Pair("border-control/bg-base", r["border-control"], r["bg-base"], 3);
                    Pair("OnAccent/accent", r["OnAccent"], r["accent"], 3);
                }
                Assert(failures.Count == 0, string.Join("; ", failures));
            });
            Test("Design 1.6: neutral header in A and B (header-bg = bg-surface, header text on 7 % bars)", () =>
            {
                foreach (var scheme in new[] { "quiet", "classic" }) foreach (var dark in new[] { false, true })
                {
                    var r = Theme.Derived(scheme, dark);
                    Assert(r["header-bg"] == r["bg-surface"] && r["HeaderInk"] == r["header-text"] && r["header-text"] == r["text-primary"] && Math.Abs(r["HeaderGroup"].A - 18) <= 1 && r["HeaderLine"] == r["border-default"], "Header rule 2.6 differs: " + scheme + (dark ? "-dark" : "-light"));
                }
            });
            Test("Design 1.6: palettes have exactly the 23 roles; tool states are fixed grey steps; one base color per scheme", () =>
            {
                var roles = new[] { "bg-base", "bg-surface", "bg-elevated", "bg-active", "border-default", "border-control", "text-primary", "text-muted", "action-primary", "action-hover", "text-on-action", "accent", "accent-muted", "accent-text", "attention", "attention-muted", "attention-text", "success", "success-text", "error", "error-text", "header-bg", "header-text" };
                foreach (var (name, palette) in Theme.Palettes) Assert(palette.Count == 23 && roles.All(palette.ContainsKey), "Palette roles differ: " + name);
                foreach (var scheme in new[] { "quiet", "classic" }) foreach (var dark in new[] { false, true })
                {
                    var r = Theme.Derived(scheme, dark);
                    Assert(r["ToolGroup"] == r["bg-elevated"] && r["ToolHover"] == r["bg-active"] && r["ToolPressed"] == r["border-default"], "Tool states are not the fixed grey steps");
                    Assert(r["action-primary"] == Theme.Palette(scheme, false)["action-primary"], "Base color differs between light and dark");
                }
                Assert(new Settings().Variant == "classic" && Theme.Palette("classic", false)["action-primary"] == Color.FromRgb(0x02, 0x6F, 0xA9) && Theme.Palette("quiet", false)["action-primary"] == Color.FromRgb(0x3E, 0x72, 0x73), "Default scheme or base colors differ");
            });
            Test("Design 1.4: drop-down fields 30 high with shared chevron, menu rows with check mark, defaults marked", () =>
            {
                S().UpdateLayout();
                var combos = Descendants(S()).OfType<ComboBox>().ToList();
                Assert(combos.Count == 5 && combos.All(c => Math.Abs(c.ActualHeight - 30) < .5), "Drop-down height is not 30");
                foreach (var combo in combos)
                {
                    var chevron = combo.Template.FindName("Chevron", combo) as System.Windows.Shapes.Path;
                    var shape = chevron?.Data is Geometry g ? PathGeometry.CreateFromGeometry(g) : null; var points = shape?.Figures.SingleOrDefault() is PathFigure figure ? new[] { figure.StartPoint }.Concat(figure.Segments.OfType<PolyLineSegment>().SelectMany(s => s.Points).Concat(figure.Segments.OfType<LineSegment>().Select(s => s.Point))).ToArray() : Array.Empty<Point>();
                    Assert(chevron is not null && points.SequenceEqual(new[] { new Point(0, 0), new Point(4, 4), new Point(8, 0) }) && chevron.Width == 8 && chevron.Height == 4 && chevron.StrokeThickness == 1.75, "Chevron differs: " + AutomationProperties.GetName(combo));
                    Assert(combo.Items.Cast<string>().Count(i => i.EndsWith("(Standard)", StringComparison.Ordinal)) == 1, "Default not marked: " + AutomationProperties.GetName(combo));
                }
                var item = new ComboBoxItem { Content = "x" }; var host = new StackPanel(); host.Children.Add(item); window.UpdateLayout();
                item.Style = (Style)Application.Current.FindResource(typeof(ComboBoxItem)); item.ApplyTemplate();
                Assert(item.Template.FindName("Check", item) is System.Windows.Shapes.Path && item.MinHeight >= 30, "Menu row without check mark or below 30");
                Assert(Descendants(window).OfType<TextBlock>().Any(t => t.Text == Theme.BuildId && t.FontFamily == Theme.UiFont && t.FontSize == 12), "Build identity is not 12 in the UI font");
                Assert(Descendants(S()).OfType<CheckBox>().All(c => c.Template.FindName("Track", c) is Border), "Immediate options are not switches");
                // 1.4.1 "D1": the field is a ToolGroup surface without a visible border (EXCEPTIONS), the focus ring stays.
                foreach (var combo in combos)
                {
                    var toggle = combo.Template.FindName("Toggle", combo) as System.Windows.Controls.Primitives.ToggleButton; toggle?.ApplyTemplate();
                    var surface = toggle?.Template.FindName("SelectSurface", toggle) as Border;
                    Assert(surface?.Background is SolidColorBrush { Color: var fill } && fill == ((SolidColorBrush)Application.Current.Resources["ToolGroup"]).Color && surface.BorderBrush is SolidColorBrush { Color.A: 0 }, "Drop-down is not a borderless ToolGroup surface");
                    Assert(combo.Template.FindName("FocusRing", combo) is Border { BorderThickness.Left: 2 }, "Drop-down focus ring missing");
                }
                Assert(combos[0].Items.Cast<string>().First().StartsWith("A ·", StringComparison.Ordinal) && combos[0].Items.Cast<string>().First().EndsWith("(Standard)", StringComparison.Ordinal), "Scheme A is not the first, default entry");
            });
            Test("Design 1.4: scheme switch keeps mode, window and settings page", () =>
            {
                bool dark = Theme.Dark; int windows = Application.Current.Windows.Count;
                var scheme = Descendants(S()).OfType<ComboBox>().Single(c => AutomationProperties.GetName(c) == "Farbschema");
                scheme.SelectedIndex = 0;
                Assert(Theme.Scheme == "classic" && Theme.Dark == dark && Application.Current.Windows.Count == windows, "Scheme switch changed mode or windows");
                Assert(((SolidColorBrush)Application.Current.Resources["header-bg"]).Color == Theme.Palette("classic", dark)["header-bg"], "Header did not follow the scheme");
                Assert(Descendants(S()).OfType<ComboBox>().Any(c => AutomationProperties.GetName(c) == "Farbschema"), "Settings page lost");
                scheme.SelectedIndex = 1; Assert(Theme.Scheme == "quiet", "Scheme did not switch back");
            });
            Test("Selected ComboBox labels are vertically centered", () =>
            {
                S().UpdateLayout();
                foreach (var combo in Descendants(S()).OfType<ComboBox>())
                {
                    var label = Descendants(combo).OfType<TextBlock>().First(t => t.Text == combo.SelectedItem?.ToString());
                    double center = label.TransformToAncestor(combo).Transform(new Point(0, 0)).Y + label.ActualHeight / 2;
                    Assert(Math.Abs(center - combo.ActualHeight / 2) <= 4, "Selection not centered: " + AutomationProperties.GetName(combo) + " offset=" + (center - combo.ActualHeight / 2));
                }
            });
            Test("Design 1.4: embedded changelogs use the strict bullet format, newest first", () =>
            {
                foreach (var language in Loc.Codes)
                {
                    var blocks = ChangelogWindow.Parse(ChangelogWindow.Text(language));
                    Assert(blocks.Count >= 21 && blocks[^1].Version == "0.1.0.0", "History incomplete: " + language);
                    if (Theme.BuildTime != "Entwicklungsbuild") Assert(blocks[0].Header == Theme.BuildId, "Newest changelog block differs from the app build: " + language);
                }
                foreach (var broken in new[] { "v1.0.0.0 2026-01-01 10:00 CET\n- x\n", "v1.0.0.0 2026-01-01 10:00 CET\n\nText\n", "v1.0.0.0 2026-01-01 10:00 CET\n\n- x\n\nv0.9.0.0 2026-01-01 09:00 CET\n\n- y\n", "v0.9.0.0 2026-01-01 10:00 CET\n\n- x\n\n\nv1.0.0.0 2026-01-01 09:00 CET\n\n- y\n", "v1.0.0.0 2026-01-01 10:00 CET\r\n\r\n- x\r\n" })
                {
                    bool rejected = false; try { ChangelogWindow.Parse(broken); } catch (FormatException) { rejected = true; }
                    Assert(rejected, "Invalid changelog accepted: " + broken.Replace("\n", "\\n"));
                }
            });
            Test("Design 1.4: embedded manual carries the app build identity", () =>
            {
                foreach (var name in Loc.Codes.Select(Loc.ManualFile))
                {
                    using var stream = Theme.Resource("Manual/" + name); var html = System.Xml.Linq.XDocument.Load(stream);
                    var meta = html.Descendants().FirstOrDefault(e => e.Name.LocalName == "meta" && (string?)e.Attribute("name") == "app-build");
                    Assert(meta is not null, "Manual without build identity: " + name);
                    if (Theme.BuildTime != "Entwicklungsbuild") Assert((string?)meta!.Attribute("content") == Theme.Version + "|" + Theme.BuildTime, "Manual build identity differs: " + name);
                }
            });
            Test("Settings: recent actions collapsed group, manual next to reset, no changelog button", () =>
            {
                S().UpdateLayout();
                var buttons = Descendants(S()).OfType<Button>().ToList();
                Assert(!buttons.Any(b => AutomationProperties.GetName(b) == "Versionsverlauf anzeigen"), "Settings still has a changelog button");
                var reset = buttons.Single(b => AutomationProperties.GetName(b) == "Reihenfolge zurücksetzen"); var manualButton = buttons.Single(b => AutomationProperties.GetName(b) == "Handbuch öffnen" && b.Style != Application.Current.FindResource("LogoButton"));
                Assert(ReferenceEquals(VisualTreeHelper.GetParent(reset), VisualTreeHelper.GetParent(manualButton)) && ((Panel)VisualTreeHelper.GetParent(reset)).Children.IndexOf(manualButton) == ((Panel)VisualTreeHelper.GetParent(reset)).Children.IndexOf(reset) + 1, "Manual button is not next to reset");
                var toggle = buttons.Single(b => AutomationProperties.GetName(b) == "Letzte automatische Aktionen");
                Assert(AutomationProperties.GetItemStatus(toggle) == "Eingeklappt", "Recent actions not collapsed by default");
                var box = Descendants(S()).OfType<Border>().Single(b => AutomationProperties.GetName(b) == "Letzte automatische Aktionen");
                int VisibleLines() => ((StackPanel)box.Child).Children.OfType<TextBlock>().Count(t => t.Visibility == Visibility.Visible && !t.Text.StartsWith("Protokoll: ", StringComparison.Ordinal));
                int all = ((StackPanel)box.Child).Children.OfType<TextBlock>().Count(t => !t.Text.StartsWith("Protokoll: ", StringComparison.Ordinal));
                Assert(box.Visibility == Visibility.Visible && VisibleLines() == Math.Min(all, MainWindow.RecentVisibleLines), "Recent actions box does not show up to four lines while collapsed");
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Assert(AutomationProperties.GetItemStatus(toggle) == "Ausgeklappt" && VisibleLines() == all, "Recent actions do not expand to all entries");
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Assert(AutomationProperties.GetItemStatus(toggle) == "Eingeklappt" && VisibleLines() == Math.Min(all, MainWindow.RecentVisibleLines), "Recent actions do not collapse");
                Assert(Math.Abs(toggle.ActualHeight - 30) < 2, "Group header is not 30 high");
            });
            Test("Settings window: beside the popup, Apply is the primary action and closes, options stay live", () =>
            {
                var settings = S(); settings.UpdateLayout();
                Assert(settings.Title.StartsWith("Einstellungen", StringComparison.Ordinal) && settings.ResizeMode != ResizeMode.NoResize && settings.WindowStyle != WindowStyle.None, "Settings window lacks a normal title bar with X");
                var main = MainWindow.BoundsOf(window); var own = MainWindow.BoundsOf(settings);
                Assert(own.Right <= main.Left + 1 || own.Left >= main.Right - 1, "Settings window overlaps the popup instead of opening beside it");
                var apply = Descendants(settings).OfType<Button>().Single(b => AutomationProperties.GetName(b) == "Übernehmen und schließen");
                Assert(apply.Style == Application.Current.FindResource("PrimaryButton") && apply.IsDefault, "Apply is not the primary default button");
                apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert(window.SettingsView is null && window.IsVisible, "Apply did not close the settings window or closed the popup");
            });
            Test("Changelog button opens complete embedded history", () =>
            {
                window.UpdateLayout(); Click(window, "Version und Builddatum – Versionsverlauf anzeigen");
                var changes = Application.Current.Windows.OfType<ChangelogWindow>().Single(); changes.UpdateLayout();
                var viewer = changes.Viewer;
                var text = new System.Windows.Documents.TextRange(viewer.Document.ContentStart, viewer.Document.ContentEnd).Text;
                Assert(text.Contains("0.1.0.0") && text.Contains(Theme.Version), "Missing old or current release"); changes.Close();
            });
            // Manual screenshots always use the primary scheme A (classic) in light mode (user decision 2026-12-08).
            config.Value.Variant = "classic"; config.Value.Theme = "light"; Theme.Apply(config.Value);
            window.OpenChangelog();
            var changelogCapture = Application.Current.Windows.OfType<ChangelogWindow>().Single();
            await Capture(changelogCapture, Path.Combine(folder, "changelog.png"));
            await VerifyWheel(changelogCapture); changelogCapture.Close();
            window.OpenManual();
            var wheelManual = Application.Current.Windows.OfType<ManualWindow>().Single();
            await Capture(wheelManual, Path.Combine(folder, "manual.png"));
            Test("Design 1.4: manual renders start cards, table of contents, tables and anchors", () =>
            {
                var blocks = wheelManual.Viewer.Document.Blocks;
                var text = new System.Windows.Documents.TextRange(wheelManual.Viewer.Document.ContentStart, wheelManual.Viewer.Document.ContentEnd).Text;
                Assert(text.Contains("In 5 Minuten starten") && text.Contains("Begriffe") && text.Contains("Grenzen und Datenschutz") && text.Contains("Häufige Fragen"), "Manual chapters missing");
                Assert(blocks.OfType<System.Windows.Documents.Table>().Count() >= 6, "Manual tables/cards missing");
                Assert(Descendants(wheelManual).OfType<Button>().Any(b => AutomationProperties.GetName(b) == "Handbuch schließen"), "Manual close button missing");
            });
            await VerifyWheel(wheelManual); wheelManual.Close();
            await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            var frameBefore = window.PhysicalBounds;
            var restoredPositions = new List<bool>(); var restoreDetails = new List<string>();
            for (int cycle = 0; cycle < 3; cycle++)
            {
                window.OpenChangelog(); await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                var companion = Application.Current.Windows.OfType<ChangelogWindow>().Single();
                if(cycle > 0)
                {
                    var remembered = new SettingsStore(config.Path).Value.Windows["changelog"];
                    var actual = MainWindow.BoundsOf(companion);
                    bool same = Math.Abs(actual.Left-remembered.X) <= 1 && Math.Abs(actual.Top-remembered.Y) <= 1;
                    if (!same) restoreDetails.Add($"remembered {remembered.X},{remembered.Y} {remembered.Width}x{remembered.Height}, actual {actual.Left},{actual.Top}-{actual.Right},{actual.Bottom}");
                    restoredPositions.Add(same);
                }
                if(cycle == 0) { companion.Left += 20; companion.Top -= 12; /* 1.6.12: the companion may sit exactly at the left work-area edge; move inward */ /* stay inside the work area: the taller 1.4 changelog already touches the bottom edge, where clamping (not restore) would apply */ companion.UpdateLayout(); }
                companion.Close(); await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                window.OpenManual(); await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                Application.Current.Windows.OfType<ManualWindow>().Single().Close();
                await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            }
            // 1.6.12: settings and manual appear directly at their final place (no jump after the first frame).
            var jumps = new List<string>();
            foreach (var open in new (string Name, Func<Window> Show)[] {
                ("settings", () => { window.ShowSettings(); return window.SettingsView!; }),
                ("manual", () => { window.OpenManual(); return Application.Current.Windows.OfType<ManualWindow>().Single(); }) })
            {
                var shown = open.Show(); var first = MainWindow.BoundsOf(shown);
                bool placed = MainWindow.CompanionTarget.TryGetValue(shown, out var target);
                await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle); await Task.Delay(150);
                await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
                var settled = MainWindow.BoundsOf(shown);
                if (!placed || first.Left != target!.Value.Left || first.Top != target.Value.Top || settled.Left != first.Left || settled.Top != first.Top)
                    jumps.Add($"{open.Name}: target {(placed ? $"{target!.Value.Left},{target.Value.Top}" : "none")}, shown {first.Left},{first.Top}, settled {settled.Left},{settled.Top}");
                shown.Close(); await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            }
            Test("Design 1.6.12: settings and manual open at their final place beside the popup without jumping", () => Assert(jumps.Count == 0, string.Join("; ", jumps)));
            Test("Companion close cycles preserve physical popup frame and save placement", () =>
            {
                var frameAfter = window.PhysicalBounds;
                Assert(frameBefore.Left == frameAfter.Left && frameBefore.Top == frameAfter.Top && frameBefore.Right == frameAfter.Right && frameBefore.Bottom == frameAfter.Bottom && window.BorderThickness == new Thickness(1), "Popup frame shifted after companion close");
                var restored = new SettingsStore(config.Path).Value;
                Assert(restored.Windows.ContainsKey("manual") && restored.Windows.ContainsKey("changelog"), "Companion positions not saved");
                Assert(restoredPositions.Count == 2 && restoredPositions.All(p => p), "Companion did not restore remembered pixel position: " + string.Join("; ", restoreDetails));
            });
            config.Value.Variant = "classic"; config.Value.Theme = "light"; Theme.Apply(config.Value); window.ShowSettings();
            await Capture(S(), Path.Combine(folder, "settings-classic-light.png"));
            config.Value.Variant = "quiet"; config.Value.Theme = "dark"; Theme.Apply(config.Value);
            config.Value.TextScale = 2; window.ShowSettings();
            await Capture(S(), Path.Combine(folder, "settings-200.png"));
            // English and foreign-language captures (README, manuals) use English sample device names (user request 2026-12-13).
            var englishNames = new Dictionary<string, string> { ["Kopfhörer · USB Audio"] = "Headphones · USB Audio", ["Lautsprecher · Monitor"] = "Speakers · Monitor", ["Mikrofon · USB Audio"] = "Microphone · USB Audio", ["Bluetooth-Headset"] = "Bluetooth headset" };
            void RenameSamples(Func<string, string> rename)
            {
                for (int i = 0; i < demo.Devices.Count; i++) demo.Devices[i] = demo.Devices[i] with { Name = rename(demo.Devices[i].Name) };
                config.Value.Favorites = config.Value.Favorites.Select(f => f with { Name = rename(f.Name) }).ToList();
            }
            RenameSamples(n => englishNames.GetValueOrDefault(n, n));
            config.Value.TextScale = 1; config.Value.Language = "en"; config.Value.Variant = "classic"; config.Value.Theme = "light"; Theme.Apply(config.Value); window.CloseSettings(); window.ShowDevices(); // manual image: scheme A
            await Capture(window, Path.Combine(folder, "devices-english.png"));
            window.ShowSettings(); await Capture(S(), Path.Combine(folder, "settings-english.png")); window.CloseSettings();
            // Further English pictures for the GitHub page and the English manual (tka Build & Release Spec 5.4): dark theme, compact
            // spacing, changelog and manual - all scheme A with sample devices.
            config.Value.Theme = "dark"; Theme.Apply(config.Value); window.ShowDevices();
            await Capture(window, Path.Combine(folder, "devices-english-dark.png"));
            window.ShowSettings(); await Capture(S(), Path.Combine(folder, "settings-english-dark.png")); window.CloseSettings();
            config.Value.Theme = "light"; Theme.Apply(config.Value); config.Value.Density = "compact"; window.ShowDevices();
            await Capture(window, Path.Combine(folder, "devices-english-compact.png"));
            config.Value.Density = "standard"; window.ShowDevices();
            window.OpenChangelog(); var englishChangelog = Application.Current.Windows.OfType<ChangelogWindow>().Single();
            await Capture(englishChangelog, Path.Combine(folder, "changelog-english.png")); englishChangelog.Close();
            window.OpenManual(); var englishManual = Application.Current.Windows.OfType<ManualWindow>().Single();
            await Capture(englishManual, Path.Combine(folder, "manual-english.png")); englishManual.Close();
            await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
            // 7 UI languages (user decision 2026-12-12): every text of popup and settings is translated; captures for the manuals.
            Loc.Missing.Clear();
            foreach (var language in Loc.Codes)
            {
                config.Value.Language = language; Loc.Current = language; window.ShowDevices(); window.UpdateLayout();
                if (language is not ("de" or "en")) await Capture(window, Path.Combine(folder, $"devices-{language}.png"));
                window.ShowSettings(); S().UpdateLayout();
                if (language is not ("de" or "en")) await Capture(S(), Path.Combine(folder, $"settings-{language}.png"));
                window.CloseSettings();
            }
            var germanNames = englishNames.ToDictionary(p => p.Value, p => p.Key); RenameSamples(n => germanNames.GetValueOrDefault(n, n));
            config.Value.Language = "en"; Loc.Current = "en"; window.ShowDevices();
            Test("Languages: popup and settings have no untranslated text in any of the 7 languages", () =>
                Assert(Loc.Missing.Count == 0, "Missing translations: " + string.Join(" | ", Loc.Missing.Take(12))));
            Test("Languages: Strings.json is complete for es/fr/pt/zh/ja with the same placeholders", () =>
            {
                var problems = new List<string>();
                foreach (var key in Loc.Keys) foreach (var language in new[] { "es", "fr", "pt", "zh", "ja" })
                {
                    var text = Loc.T(language, key, key);
                    int Count(string s) => System.Text.RegularExpressions.Regex.Matches(s, @"\{\d\}").Count;
                    if (text == key && language is not ("es" or "fr" or "pt")) problems.Add(language + ": " + key);
                    if (Count(text) != Count(key)) problems.Add(language + " placeholders: " + key);
                }
                Assert(Loc.Codes.SequenceEqual(new[] { "de", "en", "es", "fr", "pt", "zh", "ja" }), "Language list differs");
                Assert(problems.Count == 0, string.Join(" | ", problems.Take(12)));
            });
            Test("Languages: manual and changelog exist in every language", () =>
            {
                foreach (var language in Loc.Codes)
                {
                    using var manual = Theme.Resource("Manual/" + Loc.ManualFile(language));
                    var html = System.Xml.Linq.XDocument.Load(manual);
                    Assert((string?)html.Root!.Attribute("lang") is string lang && lang.StartsWith(language, StringComparison.Ordinal), "Manual language attribute differs: " + language);
                    Assert(ChangelogWindow.Parse(ChangelogWindow.Text(language)).Count >= 21, "Changelog incomplete: " + language);
                    var opened = new ManualWindow(language); opened.Show(); opened.UpdateLayout(); opened.Close();
                }
            });
            Test("Design 1.6.22: logo hover is the grey HeaderHover surface like the header tools, no frame", () =>
            {
                var style = (Style)Application.Current.FindResource("LogoButton");
                var template = (ControlTemplate)style.Setters.OfType<Setter>().Single(s => s.Property == Control.TemplateProperty).Value;
                var triggers = template.Triggers.OfType<Trigger>().ToList();
                string? Target(DependencyProperty trigger) => triggers.Single(t => t.Property == trigger).Setters.OfType<Setter>().Single().TargetName;
                object? Value(DependencyProperty trigger) => triggers.Single(t => t.Property == trigger).Setters.OfType<Setter>().Single().Value;
                Assert(Target(UIElement.IsMouseOverProperty) == "Surface" && Value(UIElement.IsMouseOverProperty) is DynamicResourceExtension { ResourceKey: "HeaderHover" }, "Logo hover is not the HeaderHover surface");
                Assert(Target(System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty) == "Surface" && Value(System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty) is DynamicResourceExtension { ResourceKey: "HeaderPressed" }, "Logo pressed is not the HeaderPressed surface");
                Assert(triggers.All(t => t.Setters.OfType<Setter>().All(s => s.TargetName != "Ring" || t.Property == UIElement.IsKeyboardFocusedProperty)), "Logo shows a frame other than the keyboard focus ring");
                var logo = Descendants(window).OfType<Button>().Single(b => b.Style == style); logo.ApplyTemplate();
                Assert(logo.Template.FindName("Ring", logo) is Border { Visibility: Visibility.Collapsed } && logo.BorderThickness == new Thickness(0), "Logo frame visible at rest");
            });            Test("Native embedded manual", () => { var manual = new ManualWindow("de"); manual.Show(); manual.UpdateLayout(); manual.Close(); });
            Test("Manual reopens after closing", () =>
            {
                for (int attempt = 0; attempt < 2; attempt++)
                { window.OpenManual(); var manual = Application.Current.Windows.OfType<ManualWindow>().Single(); manual.UpdateLayout(); manual.Close(); }
            });
            Test("Manual pictures show only the primary scheme A (blue/orange)", () =>
            {
                var allowed = new[] { "devices-classic-light.png", "devices-classic-dark.png", "devices-priority-light.png", "devices-english.png", "settings-classic-light.png", "settings-english.png", "changelog.png", "devices-english-dark.png", "settings-english-dark.png", "devices-english-compact.png", "changelog-english.png", "manual-english.png" }.Concat(Loc.Codes.Where(c => c is not ("de" or "en")).SelectMany(c => new[] { $"devices-{c}.png", $"settings-{c}.png" })).ToArray();
                foreach (var name in Loc.Codes.Select(Loc.ManualFile))
                {
                    using var stream = Theme.Resource("Manual/" + name);
                    var sources = System.Xml.Linq.XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName == "img").Select(e => Path.GetFileName((string?)e.Attribute("src") ?? "")).ToList();
                    Assert(sources.Count > 0 && sources.All(allowed.Contains), "Manual uses a picture outside scheme A: " + string.Join(", ", sources.Except(allowed)));
                }
                // The captures of this run (copied into the manual by Build-Manual) contain no B base/accent color, but the A base color.
                foreach (var picture in allowed)
                {
                    var frame = BitmapFrame.Create(new Uri(Path.Combine(folder, picture)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    var bgra = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0); var pixels = new byte[bgra.PixelWidth * bgra.PixelHeight * 4]; bgra.CopyPixels(pixels, bgra.PixelWidth * 4, 0);
                    int Count(byte r, byte g, byte b) { int n = 0; for (int i = 0; i < pixels.Length; i += 4) if (pixels[i + 2] == r && pixels[i + 1] == g && pixels[i] == b) n++; return n; }
                    Assert(Count(0x3E, 0x72, 0x73) == 0 && Count(0x92, 0x60, 0x1F) == 0, "Manual picture shows scheme B: " + picture);
                    if (picture.StartsWith("devices", StringComparison.Ordinal)) Assert(Count(0x02, 0x6F, 0xA9) > 0, "Manual picture lacks the A base color: " + picture);
                }
            });
            Test("Design 1.6.12: manual pictures are 2x captures shown at original size, never enlarged", () =>
            {
                foreach (var picture in new[] { "devices-classic-light.png", "settings-classic-light.png", "changelog.png" })
                {
                    var frame = BitmapFrame.Create(new Uri(Path.Combine(folder, picture)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    Assert(Math.Abs(frame.DpiX - 96 * CaptureScale) < 1 && Math.Abs(frame.Width * CaptureScale - frame.PixelWidth) < 1.5, $"Capture is not 2x: {picture} {frame.PixelWidth}px @ {frame.DpiX} DPI");
                }
                // HTML: every <img> carries width/height = its DIP size, so browsers never stretch it beyond the original.
                foreach (var name in Loc.Codes.Select(Loc.ManualFile))
                {
                    using var stream = Theme.Resource("Manual/" + name);
                    foreach (var img in System.Xml.Linq.XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName == "img"))
                    {
                        var src = (string?)img.Attribute("src") ?? "";
                        using var picture = Theme.Resource("Manual/" + src);
                        var frame = BitmapFrame.Create(picture, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        Assert((string?)img.Attribute("width") == Math.Round(frame.Width).ToString(System.Globalization.CultureInfo.InvariantCulture), $"{name}: {src} has width '{(string?)img.Attribute("width")}', expected {Math.Round(frame.Width)}");
                    }
                }
                // Native manual: images at most their DIP size, scale down only, high-quality sampling.
                var manual = new ManualWindow("de"); manual.Show(); manual.UpdateLayout();
                try
                {
                    var images = new List<Image>();
                    void Walk(object node) { if (node is Image image) images.Add(image); if (node is DependencyObject d) foreach (var child in LogicalTreeHelper.GetChildren(d)) Walk(child); }
                    Walk(manual.Viewer.Document);
                    Assert(images.Count >= 4, "Manual shows too few pictures: " + images.Count);
                    foreach (var image in images)
                        Assert(image.StretchDirection == StretchDirection.DownOnly && image.ActualWidth <= image.Source.Width + 0.5 && image.ActualWidth > 100
                            && RenderOptions.GetBitmapScalingMode(image) == BitmapScalingMode.HighQuality, $"Manual picture enlarged or blurry: {image.ActualWidth} > {image.Source.Width}");
                }
                finally { manual.Close(); }
            });
            results.Add(new { name = "Actual WPF captures using explicitly synthetic endpoint data", passed = true, noHardwareNamesInScreenshots = true });
        }
        catch (Exception e) { failed++; results.Add(new { name = "Verification runner", passed = false, error = e.ToString() }); }
        finally { window?.Stop(); window?.Close(); }
        File.WriteAllText(Path.Combine(folder, "verification.json"), JsonSerializer.Serialize(new { passed = failed == 0, version = Theme.Version, buildTime = Theme.BuildTime, results, limits = "Cross-device audible routing, physical tray clicks, physical monitor/DPI changes and screen-reader QA are not automated. Screenshots use synthetic examples. No captured SMT assets are used." }, new JsonSerializerOptions { WriteIndented = true }));
        return failed == 0 ? 0 : 1;
    }
    private static async Task Capture(Window window, string path)
    {
        window.UpdateLayout(); await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        SaveCapture(window, path);
    }
    internal const int CaptureScale = 2;
    private static void SaveCapture(Window window, string path)
    {
        window.UpdateLayout();
        // Windows with a system frame (settings): capture the client content only, without the empty frame margin.
        Visual target = window.WindowStyle != WindowStyle.None && window.Content is FrameworkElement client ? client : window;
        // RenderTargetBitmap draws the content at its margin offset; the picture includes that margin, otherwise the right and
        // bottom edge (changelog/manual close button) were cut off.
        var size = target is FrameworkElement element ? new Size(element.ActualWidth + element.Margin.Left + element.Margin.Right, element.ActualHeight + element.Margin.Top + element.Margin.Bottom) : new Size(window.ActualWidth, window.ActualHeight);
        // Captures are rendered at 2x (192 DPI): the manual shows them at their DIP size and only ever scales down, so they stay sharp up to 200 % display scaling.
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * CaptureScale), (int)Math.Ceiling(size.Height * CaptureScale), 96 * CaptureScale, 96 * CaptureScale, PixelFormats.Pbgra32);
        if (target != window && window.Background is { } background)
        {
            // The margin belongs to the window background, not to the content: paint it first so the picture has no transparent rim.
            var fill = new DrawingVisual(); using (var context = fill.RenderOpen()) context.DrawRectangle(background, null, new Rect(size));
            bitmap.Render(fill);
        }
        bitmap.Render(target);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap)); using var file = File.Create(path); png.Save(file);
    }
    private static async Task VerifyWheel(Window window)
    {
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        var viewer = window switch { ManualWindow manual => manual.Viewer, ChangelogWindow changes => changes.Viewer, _ => throw new Exception("No document viewer") };
        viewer.ApplyTemplate();
        var scroll = viewer.Template.FindName("PART_ContentHost", viewer) as ScrollViewer ?? throw new Exception("Missing document scroll host");
        window.UpdateLayout(); scroll.ScrollToTop(); window.UpdateLayout();
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        double lineHeight = viewer.Document.LineHeight;
        if (!double.IsFinite(lineHeight) || lineHeight <= 0) lineHeight = viewer.Document.FontSize * viewer.Document.FontFamily.LineSpacing;
        double expected = Math.Min(scroll.ScrollableHeight, DocumentWheelScroll.Distance(-120, SystemParameters.WheelScrollLines, lineHeight * viewer.Zoom / 100, scroll.ViewportHeight));
        var wheel = new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, -120) { RoutedEvent = System.Windows.Input.Mouse.PreviewMouseWheelEvent };
        viewer.RaiseEvent(wheel);
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout(); // scroll offsets settle in layout; measuring before it made this check flaky
        if (!wheel.Handled || Math.Abs(scroll.VerticalOffset - expected) > 1 || scroll.ScrollableHeight <= 0) throw new Exception("Native document wheel did not honor Windows setting: " + window.GetType().Name);
        scroll.ScrollToTop();
    }
    private static void Click(DependencyObject root, string name)
    {
        var button = Descendants(root).OfType<Button>().FirstOrDefault(b => AutomationProperties.GetName(b).StartsWith(name, StringComparison.Ordinal));
        if (button is null) throw new Exception("Button missing: " + name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i); yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
}
internal sealed class FakeAudio : IAudioService
{
    public List<Endpoint> Devices { get; } = new() { new("a", "Kopfhörer · USB Audio", Flow.Output), new("b", "Lautsprecher · Monitor", Flow.Output) };
    public Dictionary<Role, string> Defaults { get; } = Enum.GetValues<Role>().ToDictionary(r => r, _ => "a");
    public Role? FailRole, IgnoreRole;
    public bool FailRestore;
    public int Writes;
    public int PeakReads, MeterReleases;
    private readonly Dictionary<string, Level> levels = new();
    public FakeAudio(bool input = false) { if (input) Devices.Add(new("c", "Mikrofon · USB Audio", Flow.Input)); }
    public IReadOnlyList<Endpoint> Enumerate() => Devices;
    /// <summary>Optional modeled microphone default (otherwise "c" while it exists).</summary>
    public string? InputDefault;
    public bool ThrowOnceOnInputDefault;
    public string? Default(Flow flow, Role role) => flow == Flow.Input && ThrowOnceOnInputDefault && !(ThrowOnceOnInputDefault = false) ? throw new InvalidOperationException("Injected endpoint failure")
        : flow == Flow.Input ? InputDefault ?? (Devices.Any(d => d.Id == "c") ? "c" : null) : Defaults[role];
    public void SetDefault(string id, Role role)
    {
        if (InputDefault is not null && Devices.Any(d => d.Id == id && d.Flow == Flow.Input)) { Writes++; InputDefault = id; return; }
        Writes++; if (id == "b" && role == FailRole || id == "a" && FailRestore) throw new InvalidOperationException("Injected failure");
        if (role != IgnoreRole) Defaults[role] = id;
    }
    public Level GetLevel(string id) => levels.GetValueOrDefault(id, new Level(id == "c" ? .82f : .48f, false));
    public void SetVolume(string id, float volume) => levels[id] = GetLevel(id) with { Volume = volume };
    public void SetMute(string id, bool mute) => levels[id] = GetLevel(id) with { Muted = mute };
    public float GetPeak(string id) { PeakReads++; return id == "c" ? .065f : .24f; }
    public void ReleaseMeters() { MeterReleases++; }
    public Dictionary<string, string> Bluetooth { get; } = new();
    public string? BluetoothAddress(string endpointId) => Bluetooth.GetValueOrDefault(endpointId);
    public event Action? DevicesChanged;
    public void RaiseDevicesChanged() => DevicesChanged?.Invoke();
    public string ConnectionState { get; set; } = "";
    public string BluetoothConnectionState() => ConnectionState;
    public List<AppSession> Sessions { get; } = new();
    public Dictionary<(uint, Flow, Role), string> AppEndpoints { get; } = new();
    public int AppWrites;
    public IReadOnlyList<AppSession> ActiveSessions(Flow flow) => Sessions.Where(s => s.Flow == flow).ToList();
    public string? GetAppEndpoint(uint processId, Flow flow, Role role) => AppEndpoints.GetValueOrDefault((processId, flow, role));
    public void SetAppEndpoint(uint processId, Flow flow, Role role, string? endpointId)
    {
        AppWrites++;
        if (endpointId is null) AppEndpoints.Remove((processId, flow, role));
        else
        {
            AppEndpoints[(processId, flow, role)] = endpointId;
            // Model Windows stream migration for the moved process.
            for (int i = 0; i < Sessions.Count; i++) if (Sessions[i].ProcessId == processId && Sessions[i].Flow == flow) Sessions[i] = Sessions[i] with { EndpointId = endpointId };
        }
    }
    public void Dispose() { }
}

/// <summary>Reads the icon groups Explorer offers for the EXE (shell32, the same list as "Anderes Symbol").</summary>
internal static class NativeIcons
{
    [System.Runtime.InteropServices.DllImport("shell32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file, int index, IntPtr[]? large, IntPtr[]? small, uint count);
    [System.Runtime.InteropServices.DllImport("user32")] private static extern bool DestroyIcon(IntPtr icon);
    public static int Count(string exe) => (int)ExtractIconEx(exe, -1, null, null, 0);
    /// <summary>Most frequent opaque color of the large icon at <paramref name="index"/> as #RRGGBB.</summary>
    public static string Dominant(string exe, int index)
    {
        var large = new IntPtr[1];
        if (ExtractIconEx(exe, index, large, null, 1) != 1 || large[0] == IntPtr.Zero) return "none";
        try
        {
            using var icon = System.Drawing.Icon.FromHandle(large[0]); using var bitmap = icon.ToBitmap();
            var counts = new Dictionary<int, int>();
            for (int y = 0; y < bitmap.Height; y++)
                for (int x = 0; x < bitmap.Width; x++) { var c = bitmap.GetPixel(x, y); if (c.A == 255) counts[c.ToArgb() & 0xFFFFFF] = counts.GetValueOrDefault(c.ToArgb() & 0xFFFFFF) + 1; }
            return counts.Count == 0 ? "transparent" : $"#{counts.MaxBy(p => p.Value).Key:X6}";
        }
        finally { DestroyIcon(large[0]); }
    }
}
