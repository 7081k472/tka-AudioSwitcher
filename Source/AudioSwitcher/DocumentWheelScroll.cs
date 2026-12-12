using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Tka.AudioSwitcher;

public static class DocumentWheelScroll
{
    public static void Attach(FlowDocumentScrollViewer viewer)
    {
        viewer.PreviewMouseWheel += (_, e) =>
        {
            // Keep document zoom and modified-wheel gestures under their native handlers.
            if (e.Handled || (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0) return;
            viewer.ApplyTemplate();
            if (viewer.Template.FindName("PART_ContentHost", viewer) is not ScrollViewer scroll) return;
            int lines = SystemParameters.WheelScrollLines;
            double lineHeight = viewer.Document?.LineHeight ?? double.NaN;
            if (!double.IsFinite(lineHeight) || lineHeight <= 0) lineHeight = (viewer.Document?.FontSize ?? 14) * (viewer.Document?.FontFamily.LineSpacing ?? 1.4);
            double distance = Distance(e.Delta, lines, lineHeight * viewer.Zoom / 100, scroll.ViewportHeight);
            if (lines != 0) scroll.ScrollToVerticalOffset(scroll.VerticalOffset + distance);
            e.Handled = true;
        };
    }
    internal static double Distance(int delta, int windowsLines, double lineHeight, double viewportHeight)
    {
        if (windowsLines == 0 || delta == 0) return 0;
        double step = windowsLines < 0 ? viewportHeight : windowsLines * lineHeight;
        // Preserve fractional/high-resolution wheel input and the Windows page-scroll setting.
        return -delta / 120.0 * step;
    }
}

