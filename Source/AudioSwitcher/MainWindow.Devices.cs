using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tka.AudioSwitcher;

public sealed partial class MainWindow
{
    private bool deviceMenuOpen, dragging;
    internal ContextMenu? ActiveDeviceMenu { get; private set; }
    private const string DeviceDragFormat = "tka.AudioSwitcher.DeviceKey";
    internal const double StarSize = 26;
    /// <summary>Opacity of unavailable (disconnected) rows and their stars: the disabled opacity of the design spec.</summary>
    internal const double UnavailableOpacity = 0.55;
    /// <summary>Optical center of the star for the rank number: 12 / 12 on the 24-unit artboard (spec 1.6.21, 8).</summary>
    internal static readonly Point StarCenter = new(12, 12);
    /// <summary>Rank digits as geometry whose ink bounds are centered exactly on the star body (a TextBlock centers its line box incl. descender space, which looks too high).</summary>
    internal static Geometry RankGlyph(int rank)
    {
        var text = new FormattedText(rank.ToString(System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(Theme.UiFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 12, Brushes.Black, 1.0);
        var glyph = text.BuildGeometry(new Point()); var ink = glyph.Bounds; double scale = StarSize / 24;
        glyph.Transform = new TranslateTransform(StarCenter.X * scale - (ink.Left + ink.Width / 2), StarCenter.Y * scale - (ink.Top + ink.Height / 2));
        return glyph;
    }
    private void DeviceRow(StackPanel parent, Endpoint device, bool active, bool communication, bool connected, List<Endpoint> all, AutoPriority.Match match = AutoPriority.Match.None, bool mixed = false)
    {
        string displayName = DeviceArrangement.Name(Config, device);
        // Active row colors in the app palette (user decision 2026-12-08): accent (A light blue) = chosen automatically / by priority order,
        string tone = match switch { AutoPriority.Match.Override => "attention", _ => "accent" };
        string toneText = tone + "-text", toneMuted = tone + "-muted";
        string matchText = match switch { AutoPriority.Match.Priority => T(" · nach Priorität", " · by priority"), AutoPriority.Match.Override => T(" · manuell gewählt", " · manual choice"), _ => "" };
        var row = new Grid { Margin = new Thickness(0, Compact ? 0 : 1, 0, Compact ? 0 : 1), MinHeight = Compact ? 32 : 36, AllowDrop = true };
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var label = new Grid(); label.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) }); label.ColumnDefinitions.Add(new ColumnDefinition());
        var icon = DeviceGlyph.Create(device, active ? toneText : "text-muted", filled: active); icon.HorizontalAlignment = HorizontalAlignment.Left; label.Children.Add(icon);
        var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var name = Text(displayName); name.TextTrimming = TextTrimming.CharacterEllipsis; name.TextWrapping = TextWrapping.NoWrap;
        if (active) { name.FontWeight = FontWeights.SemiBold; name.SetResourceReference(TextBlock.ForegroundProperty, toneText); }
        else if (!connected) name.SetResourceReference(TextBlock.ForegroundProperty, "text-muted");
        lines.Children.Add(name);
        if (!connected || active || communication)
        {
            var detail = Text(!connected ? T("Nicht verbunden", "Disconnected") : active && communication ? T("✓ Standard · Kommunikation", "✓ Default · Communications") + matchText : active ? T("✓ Standard", "✓ Default") + matchText : T("Kommunikationsstandard", "Communications default"), 12, match != AutoPriority.Match.None ? toneText : "text-muted");
            detail.TextTrimming = TextTrimming.CharacterEllipsis; lines.Children.Add(detail);
        }
        if (active && mixed)
        {
            var warning = Text(T("⚠ Ton und Mikrofon auf zwei Bluetooth-Headsets", "⚠ Sound and microphone on two Bluetooth headsets"), 12, "attention-text");
            warning.TextTrimming = TextTrimming.CharacterEllipsis; lines.Children.Add(warning);
        }
        Grid.SetColumn(lines, 1); label.Children.Add(lines);
        // Disconnected devices are not available: a lighter grey (muted text at the disabled opacity, spec 8.x: 55 %), user decision 2026-12-08.
        if (!connected) label.Opacity = UnavailableOpacity;
        var choose = Button(label, T("Verwenden: ", "Use: ") + displayName, () =>
        {
            try { DeviceSwitch.Apply(audio, device, Config.LinkCommunications); }
            catch (Exception error) { AppLog.Write("Manuell", FlowName(device.Flow) + " → " + displayName + ": " + T("fehlgeschlagen – ", "failed – ") + error.Message); throw; }
            AppLog.Write("Manuell", FlowName(device.Flow) + " → " + displayName); persistentError = false;
            autoPriority.ManualChoice(device.Flow);
            switchWatch.Track(device, Config.LinkCommunications, DateTimeOffset.UtcNow);
            DeviceSwitch.MoveResult? moved = null;
            if (Config.MoveRunningApps)
                try { moved = DeviceSwitch.MoveRunningApps(audio, device, Config.LinkCommunications); } catch { /* reported by the follow-up check below */ }
            status.SetResourceReference(TextBlock.ForegroundProperty, "text-muted"); Refresh(true);
            if (!persistentError) status.Text = T("Gewechselt: ", "Switched: ") + displayName + (moved is { Moved: > 0 } m ? F(" · {0} App(s) mitgenommen", " · {0} app(s) moved", m.Moved) : "");
            if (!persistentError && MixedBluetoothNow())
            {
                // Most Bluetooth adapters serve only one headset at a time: say so right away instead of letting apps fail silently.
                status.SetResourceReference(TextBlock.ForegroundProperty, "attention-text");
                status.Text = T("Achtung: Ton und Mikrofon liegen auf zwei Bluetooth-Headsets. Das funktioniert mit den meisten Adaptern nicht – ein Gerät bleibt dann stumm.",
                    "Warning: sound and microphone are on two Bluetooth headsets. Most adapters cannot do this – one device then stays silent.");
                return;
            }
            CheckStragglers(device, displayName);
        }, "GhostButton");
        choose.Padding = new Thickness(6, Compact ? 1 : 3, 5, Compact ? 1 : 3); choose.HorizontalContentAlignment = HorizontalAlignment.Stretch; choose.IsEnabled = connected;
        choose.ToolTip = displayName == device.Name ? device.Name : displayName + "\n" + device.Name;
        // Rows without outlines (spec 7.1): the active device is a tinted row (accent automatic or by priority / attention manual), others ghost rows.
        if (active) choose.SetResourceReference(Control.BackgroundProperty, toneMuted); else choose.Background = Brushes.Transparent;
        choose.SetResourceReference(Control.BorderBrushProperty, "accent");
        AutomationProperties.SetHelpText(choose, device.Name + " · " + DeviceGlyph.Detect(device));
        AutomationProperties.SetItemStatus(choose, !connected ? T("Nicht verbunden", "Disconnected") : active ? T("Standardgerät", "Default device") + matchText : T("Verbunden", "Connected")); row.Children.Add(choose);
        bool favorite = DeviceArrangement.IsFavorite(Config, device);
        // Rank = position among the favorites of this list (the priority used for automatic switching).
        int rank = favorite ? DeviceArrangement.Ordered(Config, all, device.Flow).Where(d => DeviceArrangement.IsFavorite(Config, d)).ToList().FindIndex(d => d.Id == device.Id) + 1 : 0;
        // Star 26 (3 DIP more on every side than the 20 icon, user decisions 2026-12-07) so the rank number inside stays legible.
        // Favorite star in the logo orange (attention, like the logo bars), paler while the device is disconnected (user decision 2026-12-08).
        FrameworkElement starContent = Theme.Icon("star-favorite", favorite ? "attention" : "text-muted", StarSize, filled: favorite);
        if (rank > 0)
        {
            var number = new System.Windows.Shapes.Path { Data = RankGlyph(rank), Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
            number.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "bg-base");
            var badge = new Grid { Width = StarSize, Height = StarSize, IsHitTestVisible = false }; badge.Children.Add(starContent); badge.Children.Add(number);
            starContent = badge;
        }
        if (!connected) starContent.Opacity = UnavailableOpacity;
        var star = Button(starContent, T(favorite ? "Favorit entfernen: " : "Als Favorit markieren: ", favorite ? "Remove favorite: " : "Add favorite: ") + displayName, () =>
        {
            var previous = Config.Favorites.ToList(); Config.Favorites.RemoveAll(f => f.Id == device.Id && f.Flow == device.Flow);
            if (!favorite) Config.Favorites.Add(new(device.Id, device.Name, device.Flow));
            try { store.Save(); } catch { Config.Favorites = previous; throw; } Refresh(true);
            ApplyPriorityNow();
        }, "IconButton");
        star.Padding = new Thickness(2); star.Margin = new Thickness(2, 0, 0, 0);
        star.ToolTip = rank > 0 ? F("Favorit · Rang {0}\nKlicken entfernt den Favoriten. Die Reihenfolge der Favoriten ist die Priorität für den automatischen Wechsel.", "Favorite · rank {0}\nClick to remove the favorite. The order of the favorites is the priority for automatic switching.", rank)
                                : T("Als Favorit markieren\nFavoriten stehen oben und bleiben sichtbar, auch wenn sie nicht verbunden sind.", "Add favorite\nFavorites are listed first and stay visible while disconnected.");
        AutomationProperties.SetItemStatus(star, favorite ? F("Favorit, Rang {0}", "Favorite, rank {0}", rank) : T("Kein Favorit", "Not a favorite")); Grid.SetColumn(star, 1); row.Children.Add(star);
        var grip = Button(GripIcon(), T("Gerät sortieren oder umbenennen: ", "Reorder or rename device: ") + displayName, () => OpenDeviceMenu(gripTarget: row, device, all), "IconButton");
        grip.Margin = new Thickness(0); grip.Padding = new Thickness(3); grip.Cursor = Cursors.SizeAll;
        grip.ToolTip = T("Sortieren oder umbenennen\nZiehen ändert die Reihenfolge, Klick öffnet das Menü, Alt+Pfeil auf/ab verschiebt.", "Reorder or rename\nDrag to reorder, click opens the menu, Alt+Up/Down moves.");
        AutomationProperties.SetHelpText(grip, T("Ziehen zum Sortieren. Klick öffnet Menü. Alt+Pfeil auf/ab verschiebt innerhalb der Gruppe.", "Drag to reorder. Click opens menu. Alt+Up/Down moves within the group."));
        Point? start = null;
        grip.PreviewMouseLeftButtonDown += (_, e) => start = e.GetPosition(grip);
        grip.PreviewMouseMove += (_, e) =>
        {
            if (start is not Point first || e.LeftButton != MouseButtonState.Pressed) return;
            var point = e.GetPosition(grip);
            if (Math.Abs(point.X-first.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(point.Y-first.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            start = null; dragging = true; grip.ReleaseMouseCapture();
            try { DragDrop.DoDragDrop(grip, new DataObject(DeviceDragFormat, new DeviceKey(device.Id, device.Flow)), DragDropEffects.Move); }
            finally { dragging = false; }
            e.Handled = true;
        };
        grip.PreviewKeyDown += (_, e) =>
        {
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0 && e.Key is Key.Up or Key.Down)
            { try { MoveDevice(device, all, e.Key == Key.Up ? -1 : 1); } catch (Exception error) { Error(error); } e.Handled = true; }
        };
        Grid.SetColumn(grip, 2); row.Children.Add(grip);
        Endpoint? DragSource(DragEventArgs e) => e.Data.GetData(DeviceDragFormat) is DeviceKey key ? all.FirstOrDefault(d => d.Id == key.Id && d.Flow == key.Flow) : null;
        row.DragOver += (_, e) =>
        {
            var source = DragSource(e); bool allowed = source is not null && source.Flow == device.Flow && source.Id != device.Id && DeviceArrangement.IsFavorite(Config, source) == favorite;
            e.Effects = allowed ? DragDropEffects.Move : DragDropEffects.None;
            choose.BorderThickness = new Thickness(allowed ? 2 : 0); e.Handled = true;
        };
        row.DragLeave += (_, _) => choose.BorderThickness = new Thickness(0);
        row.Drop += (_, e) =>
        {
            choose.BorderThickness = new Thickness(0);
            if (DragSource(e) is Endpoint source) try { ChangeOrder(() => DeviceArrangement.MoveTo(Config, all, source, device)); } catch (Exception error) { Error(error); }
            e.Handled = true;
        };
        parent.Children.Add(row);
    }
    /// <summary>True when the current Windows defaults put sound and microphone on two different Bluetooth headsets.</summary>
    private bool MixedBluetoothNow()
    {
        try { return AutoPriority.MixedBluetooth(audio, audio.Default(Flow.Input, Role.Multimedia), audio.Default(Flow.Output, Role.Multimedia)); }
        catch { return false; }
    }
    private System.Windows.Threading.DispatcherTimer? stragglerTimer;
    /// <summary>Reports apps that kept streaming on another device after a switch (they usually pick their own device).</summary>
    private void CheckStragglers(Endpoint device, string displayName)
    {
        stragglerTimer?.Stop();
        stragglerTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        stragglerTimer.Tick += (_, _) =>
        {
            stragglerTimer?.Stop(); stragglerTimer = null;
            if (stopped || persistentError) return;
            try
            {
                if (audio.Default(device.Flow, Role.Multimedia) != device.Id) return; // a later switch/external change wins
                var names = DeviceSwitch.StillElsewhere(audio, device).Select(ProcessName).Where(n => n.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (names.Count == 0) return;
                status.SetResourceReference(TextBlock.ForegroundProperty, "attention-text");
                status.Text = T("Gewechselt: ", "Switched: ") + displayName + T(" · Noch auf anderem Gerät: ", " · Still on another device: ") + string.Join(", ", names);
                status.ToolTip = T("Diese Apps verwenden ein eigenes Audiogerät (App-Einstellung) oder unterstützen keinen Wechsel im laufenden Betrieb. Gerät in der App wählen oder Wiedergabe neu starten.",
                                   "These apps use their own audio device (app setting) or do not support switching while playing. Select the device in the app or restart playback.");
            }
            catch { }
        };
        stragglerTimer.Start();
    }
    private static string ProcessName(uint pid)
    {
        try { using var process = System.Diagnostics.Process.GetProcessById((int)pid); return process.ProcessName; }
        catch { return ""; }
    }
    private FrameworkElement GripIcon()
    {
        var grid = new Grid { Width = 14, Height = 18, IsHitTestVisible = false };
        for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++)
        {
            var dot = new System.Windows.Shapes.Ellipse { Width = 3, Height = 3, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(3+j*6, 2+i*6, 0, 0) };
            dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "text-muted"); grid.Children.Add(dot);
        }
        return grid;
    }
    private void ChangeOrder(Func<bool> change)
    {
        var previous = Config.DeviceOrder.ToList(); if (!change()) return;
        try { store.Save(); } catch { Config.DeviceOrder = previous; throw; }
        Refresh(true); status.Text = T("Reihenfolge gespeichert.", "Device order saved.");
        ApplyPriorityNow();
    }
    private void MoveDevice(Endpoint device, List<Endpoint> all, int delta) => ChangeOrder(() => DeviceArrangement.Move(Config, all, device, delta));
    private void OpenDeviceMenu(FrameworkElement gripTarget, Endpoint device, List<Endpoint> all)
    {
        var group = DeviceArrangement.Ordered(Config, all, device.Flow).Where(d => DeviceArrangement.IsFavorite(Config, d) == DeviceArrangement.IsFavorite(Config, device)).ToList();
        int index = group.FindIndex(d => d.Id == device.Id);
        var menu = new ContextMenu { PlacementTarget = gripTarget };
        void Item(string label, Action action, bool enabled = true)
        {
            var header = new TextBlock { Text = label, TextWrapping = TextWrapping.NoWrap, VerticalAlignment = VerticalAlignment.Center };
            var item = new MenuItem { Header = header, IsEnabled = enabled, VerticalContentAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(item, label); item.Click += (_, _) => { try { action(); } catch (Exception error) { Error(error); } }; menu.Items.Add(item);
        }
        Item(T("Nach oben", "Move up"), () => MoveDevice(device, all, -1), index > 0);
        Item(T("Nach unten", "Move down"), () => MoveDevice(device, all, 1), index >= 0 && index < group.Count-1);
        var connected = audio.Enumerate();
        if (!DeviceArrangement.IsFavorite(Config, device) && connected.Any(d => d.Id == device.Id && d.Flow == device.Flow))
        {
            var missing = Config.Favorites.Where(f => f.Flow == device.Flow && !connected.Any(d => d.Id == f.Id && d.Flow == f.Flow)).ToList();
            if (missing.Count > 0) menu.Items.Add(new Separator());
            foreach (var favorite in missing)
            {
                string label = Config.Aliases.FirstOrDefault(a => a.Id == favorite.Id && a.Flow == favorite.Flow)?.Name ?? favorite.Name;
                Item(T("Getrennten Favoriten zuordnen: ", "Reassign disconnected favorite: ") + label, () => ConfirmFavoriteReassignment(favorite, device));
            }
        }
        menu.Items.Add(new Separator()); Item(T("Eigenen Namen vergeben…", "Rename device…"), () => RenameDevice(device));
        if (Config.Aliases.Any(a => a.Id == device.Id && a.Flow == device.Flow)) Item(T("Originalnamen wiederherstellen", "Restore original name"), () => SetAlias(device, ""));
        menu.Items.Add(new Separator()); Item(T("Reihenfolge dieser Liste zurücksetzen", "Reset order of this list"), () => ChangeOrder(() => Config.DeviceOrder.RemoveAll(k => k.Flow == device.Flow) > 0));
        ActiveDeviceMenu = menu;
        deviceMenuOpen = true; menu.Closed += (_, _) => { deviceMenuOpen = false; };
        menu.IsOpen = true;
    }
    internal void ReassignFavorite(Favorite favorite, Endpoint target)
    {
        var favorites = Config.Favorites.ToList(); var order = Config.DeviceOrder.ToList(); var aliases = Config.Aliases.ToList();
        try { DeviceArrangement.ReassignFavorite(Config, favorite, target, audio.Enumerate()); store.Save(); }
        catch { Config.Favorites = favorites; Config.DeviceOrder = order; Config.Aliases = aliases; throw; }
        Refresh(true); status.Text = T("Favorit neu zugeordnet.", "Favorite reassigned.");
        ApplyPriorityNow();
    }
    private void ConfirmFavoriteReassignment(Favorite favorite, Endpoint target)
    {
        var dialog = new Window { Owner = this, Title = T("Favorit zuordnen", "Reassign favorite"), Width = 400, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        Theme.Prepare(dialog);
        var panel = new StackPanel { Margin = new Thickness(16) };
        string alias = Config.Aliases.FirstOrDefault(a => a.Id == favorite.Id && a.Flow == favorite.Flow)?.Name ?? favorite.Name;
        panel.Children.Add(Text(T("Getrennter Favorit: ", "Disconnected favorite: ") + alias));
        panel.Children.Add(Text(favorite.Name, 12, "text-muted"));
        var destination = Text(T("Verbundenes Gerät: ", "Connected device: ") + target.Name); destination.Margin = new Thickness(0, 12, 0, 8); panel.Children.Add(destination);
        panel.Children.Add(Text(T("Favorit, eigener Name und Reihenfolge werden diesem Gerät zugeordnet. Das Audiogerät wird dadurch nicht gewechselt.", "Transfer the favorite, custom name and order to this device. This does not switch audio devices."), 12, "text-muted"));
        if (Config.Aliases.Any(a => a.Id == favorite.Id && a.Flow == favorite.Flow) && Config.Aliases.Any(a => a.Id == target.Id && a.Flow == target.Flow))
            panel.Children.Add(Text(T("Der bisherige eigene Name des verbundenen Geräts wird ersetzt.", "The connected device's existing custom name will be replaced."), 12, "attention-text"));
        var confirm = Button(T("Favorit übernehmen", "Transfer favorite"), T("Favorit übernehmen", "Transfer favorite"), () => { ReassignFavorite(favorite, target); dialog.Close(); }, "PrimaryButton");
        var cancel = Button(T("Abbrechen", "Cancel"), T("Abbrechen", "Cancel"), dialog.Close); cancel.IsCancel = true;
        panel.Children.Add(DialogButtons(cancel, confirm));
        dialog.Content = panel; editor = dialog; dialog.Closed += (_, _) => editor = null;
        dialog.Loaded += (_, _) => cancel.Focus(); dialog.ShowDialog();
    }
    internal void SetAlias(Endpoint device, string name)
    {
        name = name.Trim(); if (name.Length > 80 || name.Any(char.IsControl)) throw new ArgumentException(T("Bitte höchstens 80 Zeichen ohne Zeilenumbrüche verwenden.", "Use at most 80 characters without line breaks."));
        var previous = Config.Aliases.ToList(); Config.Aliases.RemoveAll(a => a.Id == device.Id && a.Flow == device.Flow);
        if (name.Length > 0 && name != device.Name) Config.Aliases.Add(new(device.Id, device.Flow, name));
        try { store.Save(); } catch { Config.Aliases = previous; throw; } Refresh(true);
    }
    private void RenameDevice(Endpoint device)
    {
        var dialog = new Window { Owner = this, Title = T("Gerätename", "Device name"), Width = 390, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        Theme.Prepare(dialog);
        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(Text(T("Eigener Name (leer = Originalname)", "Custom name (empty = original name)")));
        var input = new TextBox { Text = Config.Aliases.FirstOrDefault(a => a.Id == device.Id && a.Flow == device.Flow)?.Name ?? "", MaxLength = 80, Margin = new Thickness(0, 8, 0, 8) };
        AutomationProperties.SetName(input, T("Eigener Gerätename", "Custom device name")); panel.Children.Add(input);
        panel.Children.Add(Text(T("Windows-Name: ", "Windows name: ") + device.Name, 12, "text-muted"));
        var save = Button(T("Speichern", "Save"), T("Gerätenamen speichern", "Save device name"), () => { SetAlias(device, input.Text); dialog.Close(); }, "PrimaryButton"); save.IsDefault = true;
        var cancel = Button(T("Abbrechen", "Cancel"), T("Abbrechen", "Cancel"), dialog.Close); cancel.IsCancel = true;
        panel.Children.Add(DialogButtons(cancel, save));
        dialog.Content = panel; editor = dialog; dialog.Closed += (_, _) => editor = null; dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); }; dialog.ShowDialog();
    }
    private void ResetOrder()
    {
        var dialog = new Window { Owner = this, Title = T("Reihenfolge zurücksetzen", "Reset device order"), Width = 340, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        Theme.Prepare(dialog); var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(Text(T("Alphabetische Reihenfolge wiederherstellen. Favoriten und eigene Namen bleiben erhalten.", "Restore alphabetical order. Favorites and custom names are kept.")));
        void Reset(Flow? flow) { ChangeOrder(() => Config.DeviceOrder.RemoveAll(k => flow is null || k.Flow == flow) > 0); dialog.Close(); }
        panel.Children.Add(Button(T("Lautsprecher", "Speakers"), T("Lautsprecher zurücksetzen", "Reset speaker order"), () => Reset(Flow.Output)));
        panel.Children.Add(Button(T("Mikrofone", "Microphones"), T("Mikrofone zurücksetzen", "Reset microphone order"), () => Reset(Flow.Input)));
        panel.Children.Add(Button(T("Beide Listen", "Both lists"), T("Beide Listen zurücksetzen", "Reset both lists"), () => Reset(null)));
        var cancel = Button(T("Abbrechen", "Cancel"), T("Abbrechen", "Cancel"), dialog.Close); cancel.IsCancel = true; panel.Children.Add(DialogButtons(cancel));
        foreach (var choice in panel.Children.OfType<Button>()) { choice.HorizontalAlignment = HorizontalAlignment.Stretch; choice.Margin = new Thickness(0, 8, 0, 0); }
        dialog.Content = panel; editor = dialog; dialog.Closed += (_, _) => editor = null; dialog.ShowDialog();
    }
    /// <summary>Dialog actions bottom right, primary action last (spec 6.3).</summary>
    private static StackPanel DialogButtons(params Button[] buttons)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        foreach (var button in buttons) { button.Margin = new Thickness(8, 0, 0, 0); row.Children.Add(button); }
        return row;
    }
    private void StartupOptions(StackPanel panel, Func<string, bool, Action<bool>, CheckBox> addSwitch, Action<string> explain)
    {
        try
        {
            var state = startup.Inspect();
            CheckBox? check = null;
            check = addSwitch(T("Mit Windows starten", "Start with Windows"), state.Exists && state.Owned, on =>
            { try { startup.SetEnabled(on); ShowSettings(); } catch (Exception error) { check!.IsChecked = state.Exists && state.Owned; Error(error); } });
            explain(T("Startet im Infobereich, ohne Popup. Gilt nur für dieses Windows-Benutzerkonto (Standard: aus). Nach dem Verschieben des Ordners hier erneut einschalten.", "Starts in the notification area, without a popup. Applies to this Windows account only (default: off). After moving the folder, enable it again here."));
            if (state.Exists && state.Owned && !state.Current)
            {
                var update = Button(T("Autostart-Verknüpfung aktualisieren", "Update startup shortcut"), T("Autostart-Verknüpfung aktualisieren", "Update startup shortcut"), () => { startup.SetEnabled(true); ShowSettings(); });
                update.HorizontalAlignment = HorizontalAlignment.Left; panel.Children.Add(update);
            }
            if (state.WindowsDisabled) panel.Children.Add(Text(T("Windows hat diesen Autostart deaktiviert. Im Task-Manager unter Autostart-Apps wieder aktivieren.", "Windows disabled this startup entry. Re-enable it in Task Manager under Startup apps."), 12, "attention-text"));
        }
        catch (Exception error) { panel.Children.Add(Text(T("Autostart nicht lesbar: ", "Could not read startup: ") + error.Message, 12, "error-text")); }
    }
}