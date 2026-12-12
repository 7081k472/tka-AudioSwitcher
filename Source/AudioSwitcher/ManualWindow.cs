using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace Tka.AudioSwitcher;

/// <summary>
/// "Kurzvorstellung &amp; Anleitung": renders the offline HTML manual natively in the app theme
/// (tka design spec 12). The external HTML is used when its build identity matches the app,
/// otherwise the embedded copy.
/// </summary>
public sealed class ManualWindow : Window
{
    public FlowDocumentScrollViewer Viewer { get; }
    public bool UsesExternalFile { get; }
    private readonly Dictionary<string, Block> anchors = new();
    public ManualWindow(string language)
    {
        string L(string de, string en) => Loc.T(language, de, en);
        Title = L("Kurzvorstellung & Anleitung", "Introduction & Manual") + " · tka-AudioSwitcher";
        Width = Math.Min(960, SystemParameters.WorkArea.Width * .95); Height = SystemParameters.WorkArea.Height * .9; MinWidth = 420; MinHeight = 320;
        Theme.Prepare(this);
        var name = Loc.ManualFile(language);
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Description und Manual"));
        XDocument html;
        try
        {
            html = XDocument.Load(Path.Combine(root, name));
            if (html.Descendants("meta").Any(m => (string?)m.Attribute("name") == "app-build" && (string?)m.Attribute("content") == Theme.Version + "|" + Theme.BuildTime)) UsesExternalFile = true;
            else throw new IOException("Manual version differs.");
        }
        catch
        {
            using var resource = Theme.Resource("Manual/" + name); html = XDocument.Load(resource);
        }
        bool external = UsesExternalFile;

        var layout = new DockPanel { Margin = new Thickness(16) };
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var close = new Button { Content = L("Schließen", "Close"), IsCancel = true, MinWidth = 88 };
        close.Click += (_, _) => Close(); AutomationProperties.SetName(close, L("Handbuch schließen", "Close manual"));
        DockPanel.SetDock(close, Dock.Right); top.Children.Add(close);
        var heading = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis };
        heading.Inlines.Add(new Run("tka-AudioSwitcher") { FontSize = 20, FontWeight = FontWeights.SemiBold });
        var id = new Run("  " + Theme.BuildId) { FontSize = 12 }; id.SetResourceReference(TextElement.ForegroundProperty, "text-muted"); heading.Inlines.Add(id);
        heading.SetResourceReference(TextBlock.ForegroundProperty, "text-primary");
        top.Children.Add(heading);
        DockPanel.SetDock(top, Dock.Top); layout.Children.Add(top);

        var document = new FlowDocument { FontFamily = Theme.UiFont, FontSize = 14, LineHeight = 21, TextAlignment = TextAlignment.Left, PagePadding = new Thickness(28, 20, 28, 28), ColumnWidth = double.PositiveInfinity };
        document.SetResourceReference(FlowDocument.ForegroundProperty, "text-primary");
        document.SetResourceReference(FlowDocument.BackgroundProperty, "bg-surface");
        var body = html.Descendants().FirstOrDefault(e => e.Name.LocalName == "body");
        if (body is not null) foreach (var element in body.Elements()) Add(document.Blocks, element);
        Viewer = new FlowDocumentScrollViewer { Document = document, IsToolBarVisible = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(Viewer, Title);
        DocumentWheelScroll.Attach(Viewer);
        var card = new Border { Child = Viewer, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(1) };
        card.SetResourceReference(Border.BackgroundProperty, "bg-surface"); card.SetResourceReference(Border.BorderBrushProperty, "border-default");
        layout.Children.Add(card); Content = layout;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } };

        string Css(XElement e) => (string?)e.Attribute("class") ?? "";
        void Anchor(XElement element, Block block) { if ((string?)element.Attribute("id") is string key && !anchors.ContainsKey(key)) anchors[key] = block; }
        Paragraph Para(XElement element, double bottom = 10)
        {
            var paragraph = new Paragraph { Margin = new Thickness(0, 0, 0, bottom) };
            foreach (var inline in Inlines(element.Nodes())) paragraph.Inlines.Add(inline);
            return paragraph;
        }
        void Add(BlockCollection blocks, XElement element)
        {
            var tag = element.Name.LocalName;
            if (tag is "style" or "script" or "meta" or "title") return;
            string css = Css(element);
            if (tag is "aside" || css.Contains("note"))
            {
                // Hint boxes: tinted, no shadow (spec 12.3).
                var box = new Section { Padding = new Thickness(14, 10, 14, 2), Margin = new Thickness(0, 4, 0, 14) };
                box.SetResourceReference(Block.BackgroundProperty, css.Contains("warn") ? "attention-muted" : "accent-muted");
                foreach (var child in element.Elements()) Add(box.Blocks, child);
                if (!element.HasElements) box.Blocks.Add(Para(element));
                Anchor(element, box); blocks.Add(box); return;
            }
            if (css.Contains("cards")) { var table = BuildCards(element); Anchor(element, table); blocks.Add(table); return; }
            if (css.Contains("flow")) { var table = BuildFlow(element); Anchor(element, table); blocks.Add(table); return; }
            if (tag is "section" or "main" or "header" or "footer" or "div" or "nav" or "article")
            {
                int before = blocks.Count;
                foreach (var child in element.Elements()) Add(blocks, child);
                if (blocks.Count > before) Anchor(element, blocks.ElementAt(before));
                return;
            }
            if (tag is "ul" or "ol")
            {
                var list = new List { MarkerStyle = tag == "ul" ? TextMarkerStyle.Disc : TextMarkerStyle.Decimal, Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(22, 0, 0, 0) };
                foreach (var item in element.Elements().Where(e => e.Name.LocalName == "li")) list.ListItems.Add(new ListItem(Para(item, 4)));
                Anchor(element, list); blocks.Add(list); return;
            }
            if (tag == "table") { var table = BuildTable(element); Anchor(element, table); blocks.Add(table); return; }
            if (tag == "img") { if (BuildImage(element) is Block image) { Anchor(element, image); blocks.Add(image); } return; }
            if (tag == "figure")
            {
                foreach (var child in element.Elements()) Add(blocks, child);
                return;
            }
            if (tag is "pre")
            {
                var code = new Paragraph(new Run(element.Value)) { FontSize = 12, Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 0, 12) };
                code.SetResourceReference(Block.BackgroundProperty, "bg-elevated"); blocks.Add(code); return;
            }
            var paragraph = Para(element);
            if (tag is "h1" or "h2" or "h3" or "h4")
            {
                paragraph.FontWeight = FontWeights.SemiBold;
                (paragraph.FontSize, paragraph.Margin) = tag switch
                {
                    "h1" => (20.0, new Thickness(0, 0, 0, 8)), // spec 1.6.21 (4): sizes 20 / 14 / 12 only
                    "h2" => (20.0, new Thickness(0, 26, 0, 8)),
                    _ => (14.0, new Thickness(0, 14, 0, 6)),
                };
            }
            if (tag is "figcaption" or "small" || css.Contains("muted") || css.Contains("eyebrow"))
            { paragraph.FontSize = 12; paragraph.SetResourceReference(TextElement.ForegroundProperty, "text-muted"); }
            if (css.Contains("lead")) paragraph.FontSize = 14;
            if (css.Contains("toc")) paragraph.LineHeight = 24;
            Anchor(element, paragraph); blocks.Add(paragraph);
        }
        IEnumerable<Inline> Inlines(IEnumerable<XNode> nodes)
        {
            foreach (var node in nodes)
            {
                if (node is XText text) { var value = System.Text.RegularExpressions.Regex.Replace(text.Value, @"\s+", " "); if (value.Length > 0) yield return new Run(value); continue; }
                if (node is not XElement element) continue;
                switch (element.Name.LocalName)
                {
                    case "br": yield return new LineBreak(); break;
                    case "strong" or "b": { var bold = new Bold(); foreach (var i in Inlines(element.Nodes())) bold.Inlines.Add(i); yield return bold; break; }
                    case "em" or "i": { var italic = new Italic(); foreach (var i in Inlines(element.Nodes())) italic.Inlines.Add(i); yield return italic; break; }
                    case "code" or "kbd" or "samp": yield return new Run(element.Value) { FontSize = 12 }; break;
                    case "a":
                    {
                        string href = (string?)element.Attribute("href") ?? "";
                        if (!href.StartsWith('#')) { foreach (var i in Inlines(element.Nodes())) yield return i; break; }
                        var link = new Hyperlink { TextDecorations = null, Cursor = Cursors.Hand };
                        foreach (var i in Inlines(element.Nodes())) link.Inlines.Add(i);
                        link.SetResourceReference(TextElement.ForegroundProperty, "accent-text");
                        if (Css(element).Contains("button")) link.FontWeight = FontWeights.SemiBold;
                        string target = href[1..];
                        link.Click += (_, _) => { if (anchors.TryGetValue(target, out var block)) block.BringIntoView(); };
                        AutomationProperties.SetName(link, element.Value.Trim());
                        yield return link; break;
                    }
                    default: foreach (var i in Inlines(element.Nodes())) yield return i; break;
                }
            }
        }
        Table BuildTable(XElement element)
        {
            var rows = element.Descendants().Where(e => e.Name.LocalName == "tr").ToList();
            int columns = rows.Count == 0 ? 1 : rows.Max(r => r.Elements().Count());
            var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 14) };
            for (int i = 0; i < columns; i++) table.Columns.Add(new TableColumn { Width = i == 0 && columns > 1 ? new GridLength(1, GridUnitType.Star) : new GridLength(columns > 2 ? 1.4 : 2.2, GridUnitType.Star) });
            var group = new TableRowGroup(); table.RowGroups.Add(group);
            foreach (var tr in rows)
            {
                var row = new TableRow(); group.Rows.Add(row);
                foreach (var td in tr.Elements())
                {
                    var cell = new TableCell(Para(td, 0)) { Padding = new Thickness(8, 6, 8, 6), BorderThickness = new Thickness(0, 0, 0, 1) };
                    cell.SetResourceReference(TableCell.BorderBrushProperty, "border-default");
                    if (td.Name.LocalName == "th") { cell.FontWeight = FontWeights.SemiBold; cell.SetResourceReference(TextElement.ForegroundProperty, "text-muted"); }
                    row.Cells.Add(cell);
                }
            }
            return table;
        }
        Table BuildCards(XElement element)
        {
            // Start page: 2-4 cards side by side (heading, one sentence, link to the chapter).
            var cards = element.Elements().ToList();
            var table = new Table { CellSpacing = 8, Margin = new Thickness(0, 0, 0, 10) };
            foreach (var _ in cards) table.Columns.Add(new TableColumn());
            var group = new TableRowGroup(); var row = new TableRow(); group.Rows.Add(row); table.RowGroups.Add(group);
            foreach (var card in cards)
            {
                var cell = new TableCell { Padding = new Thickness(14, 10, 14, 4), BorderThickness = new Thickness(1) };
                cell.SetResourceReference(TableCell.BorderBrushProperty, "border-default"); cell.SetResourceReference(TableCell.BackgroundProperty, "bg-base");
                foreach (var child in card.Elements()) Add(cell.Blocks, child);
                row.Cells.Add(cell);
            }
            return table;
        }
        Table BuildFlow(XElement element)
        {
            // Flow diagram: steps as tinted boxes joined by arrows, full width.
            var steps = element.Elements().ToList();
            var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 4, 0, 16) };
            var group = new TableRowGroup(); var row = new TableRow(); group.Rows.Add(row); table.RowGroups.Add(group);
            for (int i = 0; i < steps.Count; i++)
            {
                table.Columns.Add(new TableColumn());
                var cell = new TableCell(Para(steps[i], 0)) { Padding = new Thickness(10, 8, 10, 8), TextAlignment = TextAlignment.Center, FontSize = 14 };
                cell.SetResourceReference(TableCell.BackgroundProperty, "accent-muted"); cell.SetResourceReference(TextElement.ForegroundProperty, "accent-text");
                row.Cells.Add(cell);
                if (i < steps.Count - 1)
                {
                    table.Columns.Add(new TableColumn { Width = new GridLength(28) });
                    var arrow = new TableCell(new Paragraph(new Run("→")) { Margin = new Thickness(0) }) { TextAlignment = TextAlignment.Center, FontSize = 14 };
                    arrow.SetResourceReference(TextElement.ForegroundProperty, "text-muted"); row.Cells.Add(arrow);
                }
            }
            return table;
        }
        Block? BuildImage(XElement element)
        {
            var src = (string?)element.Attribute("src") ?? "";
            if (!src.StartsWith("images/", StringComparison.Ordinal) || src.Contains("..")) return null;
            try
            {
                using var stream = external ? File.OpenRead(Path.Combine(root, src)) : Theme.Resource("Manual/" + src);
                var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.StreamSource = stream; image.EndInit(); image.Freeze();
                // Original size (pixels / DPI = DIP; captures are 2x at 192 DPI), never enlarged: only scaled down when the
                // window is narrower or the picture exceeds the spec limit (420, class "wide" 900; spec 12.3). Sharp up to 200 %.
                var control = new Image { Source = image, MaxWidth = Math.Min(image.Width, Css(element).Contains("wide") ? 900 : 420), Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
                RenderOptions.SetBitmapScalingMode(control, BitmapScalingMode.HighQuality);
                AutomationProperties.SetName(control, (string?)element.Attribute("alt") ?? "Screenshot");
                return new BlockUIContainer(control) { Margin = new Thickness(0, 4, 0, 6) };
            }
            catch (IOException) { return new Paragraph(new Run((string?)element.Attribute("alt") ?? "Screenshot")); }
        }
    }
}
