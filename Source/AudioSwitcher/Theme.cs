using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Xml.Linq;
using Microsoft.Win32;

namespace Tka.AudioSwitcher;

/// <summary>
/// tka App-Designspezifikation 1.6.3: all colors come from the embedded token file; tool states are fixed grey steps, the only derived
/// values are alpha steps of existing tokens (spec appendix B). Two independent choices: color scheme
/// (classic = A Orange/Blue, default since 1.6.1; quiet = B Petrol/Amber) and appearance (system, light, dark).
/// </summary>
public static class Theme
{
    public static bool Dark { get; private set; }
    public static string Scheme { get; private set; } = "classic";
    public static readonly FontFamily UiFont = new("Segoe UI Variable Text, Segoe UI");
    // Spec 1.6.21 (4): one typeface only; build identity, paths and changelog versions use the UI font as well.
    public static readonly FontFamily MonoFont = UiFont;
    // Embedded subfolders keep MSBuild's RecursiveDir separator ("Manual/images\x.png"): accept the web form "Manual/images/x.png" as well.
    public static Stream Resource(string name)
    {
        var assembly = Assembly.GetExecutingAssembly(); int first = name.IndexOf('/');
        return assembly.GetManifestResourceStream(name)
            ?? (first >= 0 ? assembly.GetManifestResourceStream(name[..(first + 1)] + name[(first + 1)..].Replace('/', '\\')) : null)
            ?? throw new FileNotFoundException(name);
    }

    // Since 1.5.0 tool surfaces are fixed grey steps; only the (neutral, since 1.6.0) header still uses alpha (appendix B).
    public static readonly (string Key, string Token)[] Fixed = { ("ToolGroup", "bg-elevated"), ("ToolHover", "bg-active"), ("ToolPressed", "border-default") };
    public static readonly (string Key, string Token, double Alpha)[] Tints =
    {
        ("HeaderGroup", "header-text", .07), ("HeaderHover", "header-text", .14), ("HeaderPressed", "header-text", .26), ("HeaderTrack", "header-text", .35),
        // Muted success: success · 14 % (spec 1.6.3 appendix B).
        ("success-muted", "success", .14),
    };

    private static Dictionary<string, Dictionary<string, Color>>? palettes;
    public static IReadOnlyDictionary<string, Dictionary<string, Color>> Palettes => palettes ??= LoadPalettes();
    public static Dictionary<string, Color> Palette(string scheme, bool dark) => Palettes[(scheme == "quiet" ? "quiet" : "classic") + (dark ? "-dark" : "-light")];
    private static Dictionary<string, Dictionary<string, Color>> LoadPalettes()
    {
        using var stream = Resource("Tokens.json");
        using var json = JsonDocument.Parse(stream);
        var result = new Dictionary<string, Dictionary<string, Color>>();
        foreach (var palette in json.RootElement.GetProperty("palettes").EnumerateObject())
            result[palette.Name] = palette.Value.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String && p.Value.GetString()!.StartsWith('#')).ToDictionary(p => p.Name, p => Parse(p.Value.GetString()!));
        return result;
    }
    private static Color Parse(string hex)
    {
        // Tokens use #RRGGBB or #RRGGBBAA; WPF expects #AARRGGBB.
        var text = hex.TrimStart('#'); byte B(int i) => Convert.ToByte(text.Substring(i, 2), 16);
        return text.Length == 8 ? Color.FromArgb(B(6), B(0), B(2), B(4)) : Color.FromRgb(B(0), B(2), B(4));
    }
    public static Color Alpha(Color c, double opacity) => Color.FromArgb((byte)Math.Round(255 * opacity), c.R, c.G, c.B);
    /// <summary>What the eye sees: a translucent color laid over an opaque one (used by the contrast tests).</summary>
    public static Color Over(Color top, Color under)
    {
        double a = top.A / 255.0; byte Mix(byte x, byte y) => (byte)Math.Round(x * a + y * (1 - a));
        return Color.FromRgb(Mix(top.R, under.R), Mix(top.G, under.G), Mix(top.B, under.B));
    }
    public static double Luminance(Color c) { double Channel(byte v) { double s = v / 255.0; return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); } return .2126 * Channel(c.R) + .7152 * Channel(c.G) + .0722 * Channel(c.B); }
    public static double Contrast(Color a, Color b) { double x = Luminance(a), y = Luminance(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }

    /// <summary>All derived roles of one palette (also used by the tests to measure every pair without a window).</summary>
    public static Dictionary<string, Color> Derived(string scheme, bool dark)
    {
        var p = Palette(scheme, dark); bool classic = scheme == "classic";
        var roles = new Dictionary<string, Color>(p);
        foreach (var (key, token) in Fixed) roles[key] = p[token];
        foreach (var (key, token, alpha) in Tints) roles[key] = Alpha(p[token], alpha);
        roles["HeaderInk"] = p["header-text"];
        roles["HeaderLine"] = p["border-default"];
        roles["Signal"] = classic ? p["accent"] : p["attention"];
        var black = Color.FromRgb(0x12, 0x12, 0x12); var white = Colors.White;
        roles["OnAccent"] = Contrast(p["accent"], black) >= Contrast(p["accent"], white) ? black : white;
        roles["Clear"] = Colors.Transparent;
        return roles;
    }

    public static void Apply(Settings settings)
    {
        bool systemDark = false;
        using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            systemDark = key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        Dark = settings.Theme == "dark" || (settings.Theme == "system" && systemDark);
        Scheme = settings.Variant == "quiet" ? "quiet" : "classic";
        var resources = Application.Current.Resources;
        foreach (var (role, color) in Derived(Scheme, Dark)) resources[role] = new SolidColorBrush(color);
        resources["UiFont"] = UiFont; resources["MonoFont"] = MonoFont;
        resources["native-text"] = SystemParameters.HighContrast ? SystemColors.WindowTextBrush : resources["text-primary"];
        resources["native-bg"] = SystemParameters.HighContrast ? SystemColors.WindowBrush : resources["bg-elevated"];
        if (SystemParameters.HighContrast)
        {
            foreach (var role in new[] { "bg-base", "bg-surface", "bg-elevated", "bg-active", "header-bg", "accent-muted", "attention-muted", "success-muted" }) resources[role] = SystemColors.WindowBrush;
            foreach (var role in new[] { "text-primary", "text-muted", "header-text", "HeaderInk", "accent-text", "attention-text", "success-text", "error-text" }) resources[role] = SystemColors.WindowTextBrush;
            foreach (var role in new[] { "border-control", "border-default", "accent", "attention", "success", "HeaderLine" }) resources[role] = SystemColors.HighlightBrush;
            foreach (var role in new[] { "ToolGroup", "HeaderGroup", "Clear" }) resources[role] = Brushes.Transparent;
            foreach (var role in new[] { "ToolHover", "ToolPressed", "HeaderHover", "HeaderPressed" }) resources[role] = SystemColors.HighlightBrush;
            resources["action-primary"] = SystemColors.HighlightBrush; resources["action-hover"] = SystemColors.HighlightBrush; resources["text-on-action"] = SystemColors.HighlightTextBrush;
        }
        RegisterWindows();
        foreach (Window window in Application.Current.Windows) Caption(window);
    }

    private static bool registered;
    /// <summary>Every window of the app (popup, manual, changelog, dialogs) gets the themed native caption (spec 3).</summary>
    private static void RegisterWindows()
    {
        if (registered) return; registered = true;
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) => { if (sender is Window window) { Caption(window); window.FontFamily = UiFont; } }));
    }
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
    /// <summary>Windows 11 DWM caption: dark mode flag, border, caption and caption text from the palette; small corners.</summary>
    public static void Caption(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        TitleWithoutIcon(window);
        if (SystemParameters.HighContrast) return;
        try
        {
            var roles = Derived(Scheme, Dark);
            int value = Dark ? 1 : 0; DwmSetWindowAttribute(handle, 20, ref value, sizeof(int));
            foreach (var (attribute, role) in new[] { (34, "border-default"), (35, "header-bg"), (36, "header-text") })
            { var c = roles[role]; value = c.R | (c.G << 8) | (c.B << 16); DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int)); }
            value = 3; DwmSetWindowAttribute(handle, 33, ref value, sizeof(int));
        }
        catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
    }
    [StructLayout(LayoutKind.Sequential)] private struct ThemeOptions { public uint Flags, Mask; }
    [DllImport("uxtheme.dll")] private static extern int SetWindowThemeAttribute(IntPtr window, int attribute, ref ThemeOptions options, int size);
    /// <summary>
    /// Spec 3 / 9.12: the title bar shows only the program name, flush left; no small logo and no gap for it
    /// (WTNCA_NODRAWICON | WTNCA_NOSYSMENU). Window.Icon stays for taskbar and Alt+Tab; Alt+Space still opens the menu.
    /// </summary>
    public static void TitleWithoutIcon(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero || window.WindowStyle == WindowStyle.None) return;
        try { var options = new ThemeOptions { Flags = 2 | 4, Mask = 2 | 4 }; SetWindowThemeAttribute(handle, 1, ref options, Marshal.SizeOf<ThemeOptions>()); }
        catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
    }

    /// <summary>Base surface, text color and UI font of a window (text inherits from here unless a role is set).</summary>
    public static void Prepare(Window window)
    {
        window.SetResourceReference(Window.BackgroundProperty, "bg-base");
        window.SetResourceReference(Window.ForegroundProperty, "text-primary");
        window.FontFamily = UiFont; window.UseLayoutRounding = true; window.SnapsToDevicePixels = true;
    }
    public static Brush Brush(string role) => (Brush)Application.Current.FindResource(role);
    /// <summary>Function icon (spec 1.6.21, 8): outline at rest; <paramref name="filled"/> only for switched-on toggles, chosen rows and set favorites.</summary>
    public static FrameworkElement Icon(string name, string role = "text-primary", double size = 16, bool filled = false)
    {
        using var source = Resource((filled ? "Icons/filled/" : "Icons/") + name + ".svg");
        var svg = XDocument.Load(source);
        var group = new GeometryGroup { FillRule = FillRule.EvenOdd };
        foreach (var path in svg.Descendants().Where(e => e.Name.LocalName == "path"))
            group.Children.Add(Geometry.Parse((string?)path.Attribute("d") ?? ""));
        // Keep the 24-unit artboard (spec 8: never normalize an icon to its bounding box).
        var shape = new System.Windows.Shapes.Path { Data = group, IsHitTestVisible = false };
        shape.SetResourceReference(Shape.FillProperty, role);
        return new Viewbox { Width = size, Height = size, Stretch = Stretch.Uniform, IsHitTestVisible = false, Child = new Canvas { Width = 24, Height = 24, Children = { shape } } };
    }
    /// <summary>App logo drawn from its master SVG (speaker path + two sound bars, radius 6, base color + one accent, no background; spec 9; icon proposal 2 from the user template, 2026-12-08).</summary>
    public static Image Logo(string variant, double size = 36)
    {
        using var stream = Resource($"Assets/App-{(variant == "quiet" ? "quiet" : "classic")}.svg");
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 256, 256))));
        foreach (var shape in XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName is "rect" or "path"))
        {
            double V(string name) => double.Parse((string?)shape.Attribute(name) ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            var fill = new SolidColorBrush(Parse((string)shape.Attribute("fill")!)); fill.Freeze();
            Geometry geometry = shape.Name.LocalName == "path" ? Geometry.Parse((string)shape.Attribute("d")!)
                : new RectangleGeometry(new Rect(V("x"), V("y"), V("width"), V("height")), V("rx"), V("rx"));
            group.Children.Add(new GeometryDrawing(fill, null, geometry));
        }
        group.Freeze(); var image = new DrawingImage(group); image.Freeze();
        return new Image { Source = image, Width = size, Height = size, IsHitTestVisible = false };
    }
    public static IReadOnlyList<Color> LogoColors(string variant)
    {
        using var stream = Resource($"Assets/App-{(variant == "quiet" ? "quiet" : "classic")}.svg");
        return XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName is "rect" or "path").Select(r => Parse((string)r.Attribute("fill")!)).Distinct().ToList();
    }
    /// <summary>Section title: 14 SemiBold, text-primary, normal spelling – no capitals, no tracking (spec 1.6.21, 4).</summary>
    public static TextBlock Section(string text)
    {
        var block = new TextBlock { Text = text, FontSize = 14, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.NoWrap, VerticalAlignment = VerticalAlignment.Center };
        block.SetResourceReference(TextBlock.ForegroundProperty, "text-primary");
        return block;
    }
    public static string BuildTime => Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "BuildTime")?.Value ?? "Entwicklungsbuild";
    public static string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.1.0.0";
    /// <summary>Build identity "v&lt;Version&gt; &lt;YYYY-MM-DD&gt; &lt;HH:MM&gt; &lt;CET|CEST&gt;" (spec 17).</summary>
    public static string BuildId => $"v{Version} {BuildTime}";
}
