using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Tka.AudioSwitcher;

/// <summary>One version of CHANGELOG.&lt;lang&gt;.txt (tka design spec 13.2).</summary>
public sealed record ChangelogBlock(string Header, string Version, IReadOnlyList<string> Items);

public sealed class ChangelogWindow : Window
{
    public static readonly Regex HeaderPattern = new(@"^v(\d+\.\d+\.\d+\.\d+) \d{4}-\d\d-\d\d \d\d:\d\d (CET|CEST)$");
    public static string Text(string language) { using var reader = new StreamReader(Theme.Resource($"Manual/changelog-{Loc.Normalize(language)}.txt")); return reader.ReadToEnd(); }
    /// <summary>Parses and validates the strict format: header, one blank line, "- " bullets, two blank lines between versions, LF, no tabs.</summary>
    public static List<ChangelogBlock> Parse(string text)
    {
        if (text.Contains('\r') || text.Contains('\t')) throw new FormatException("Changelog contains CR or tab.");
        if (!text.EndsWith('\n') || text.EndsWith("\n\n")) throw new FormatException("Changelog must end with exactly one line break.");
        var blocks = new List<ChangelogBlock>();
        foreach (var part in text.TrimEnd('\n').Split("\n\n\n"))
        {
            var lines = part.Split('\n');
            var match = HeaderPattern.Match(lines[0]);
            if (!match.Success) throw new FormatException("Invalid version header: " + lines[0]);
            if (lines.Length < 3 || lines[1].Length != 0) throw new FormatException("Exactly one blank line must follow " + lines[0]);
            var items = lines.Skip(2).ToList();
            if (items.Any(l => !l.StartsWith("- ", StringComparison.Ordinal) || l.Length < 3 || l != l.TrimEnd())) throw new FormatException("Only \"- \" bullets allowed in " + lines[0]);
            blocks.Add(new ChangelogBlock(lines[0], match.Groups[1].Value, items.Select(l => l[2..]).ToList()));
        }
        for (int i = 1; i < blocks.Count; i++)
            if (new Version(blocks[i].Version) >= new Version(blocks[i - 1].Version)) throw new FormatException("Newest version must come first: " + blocks[i].Header);
        return blocks;
    }

    public FlowDocumentScrollViewer Viewer { get; }
    public ChangelogWindow(string language)
    {
        string L(string de, string en) => Loc.T(language, de, en);
        Title = L("Versionsverlauf", "Changelog") + " · tka-AudioSwitcher";
        Width = 600; Height = Math.Min(640, SystemParameters.WorkArea.Height * .9); MinWidth = 360; MinHeight = 300;
        Theme.Prepare(this);
        var root = new DockPanel { Margin = new Thickness(16) };
        var title = new TextBlock { Text = L("Versionsverlauf", "Changelog"), FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) };
        title.SetResourceReference(TextBlock.ForegroundProperty, "text-primary");
        DockPanel.SetDock(title, Dock.Top); root.Children.Add(title);
        var close = new Button { Content = L("Schließen", "Close"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0), IsCancel = true, MinWidth = 88 };
        close.Style = (Style)FindResource("PrimaryButton"); close.Click += (_, _) => Close();
        AutomationProperties.SetName(close, L("Versionsverlauf schließen", "Close changelog"));
        DockPanel.SetDock(close, Dock.Bottom); root.Children.Add(close);

        var document = new FlowDocument { FontFamily = Theme.UiFont, FontSize = 14, LineHeight = 21, TextAlignment = TextAlignment.Left, PagePadding = new Thickness(20, 4, 20, 16), ColumnWidth = double.PositiveInfinity };
        document.SetResourceReference(FlowDocument.ForegroundProperty, "text-primary"); document.SetResourceReference(FlowDocument.BackgroundProperty, "bg-surface");
        foreach (var block in Parse(Text(language)))
        {
            // Version header: UI font 14 SemiBold accent (spec 1.6.21, 4: no second typeface), 18 above / 6 below.
            var heading = new Paragraph(new Run(block.Header)) { FontFamily = Theme.UiFont, FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 18, 0, 6) };
            heading.SetResourceReference(Paragraph.ForegroundProperty, "accent"); // spec 13.3; accent >= 4.5:1 on bg-surface in all palettes
            document.Blocks.Add(heading);
            var list = new List { MarkerStyle = TextMarkerStyle.Disc, Margin = new Thickness(0), Padding = new Thickness(18, 0, 0, 0) };
            foreach (var item in block.Items) list.ListItems.Add(new ListItem(new Paragraph(new Run(item)) { Margin = new Thickness(0, 0, 0, 2) }));
            document.Blocks.Add(list);
        }
        Viewer = new FlowDocumentScrollViewer { Document = document, IsToolBarVisible = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = true };
        AutomationProperties.SetName(Viewer, L("Versionsverlauf", "Changelog"));
        DocumentWheelScroll.Attach(Viewer);
        // Content card: radius 6, 1 border-default, bg-surface.
        var card = new Border { Child = Viewer, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(1) };
        card.SetResourceReference(Border.BackgroundProperty, "bg-surface"); card.SetResourceReference(Border.BorderBrushProperty, "border-default");
        root.Children.Add(card);
        Content = root;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } };
    }
}
