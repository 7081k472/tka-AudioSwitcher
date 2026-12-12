using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Tka.AudioSwitcher;

public sealed partial class MainWindow
{
    private IntPtr anchorMonitor;
    private int companionDepth;
    private Rect mainPhysicalBounds;
    private double mainLeft, mainTop;
    private bool mainWasVisible;
    internal Rect PhysicalBounds { get { GetWindowRect(new WindowInteropHelper(this).Handle, out var bounds); return bounds; } }
    /// <summary>Where each companion was placed before it became visible (tests compare it with the shown frame).</summary>
    internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Window, System.Runtime.CompilerServices.StrongBox<Rect>> CompanionTarget = new();
    internal static Rect BoundsOf(Window window) { GetWindowRect(new WindowInteropHelper(window).Handle, out var bounds); return bounds; }
    private void AttachCompanion(Window window, string key, bool remember = true)
    {
        if (companionDepth++ == 0)
        {
            mainWasVisible = IsVisible; mainLeft = Left; mainTop = Top;
            if (!GetWindowRect(new WindowInteropHelper(this).Handle, out mainPhysicalBounds) || mainPhysicalBounds.Right <= mainPhysicalBounds.Left)
            {
                GetCursorPos(out var cursor); var work = Forms.Screen.FromPoint(new System.Drawing.Point(cursor.X, cursor.Y)).WorkingArea;
                mainPhysicalBounds = new Rect { Left = work.Right-380, Top = Math.Max(work.Top,work.Bottom-500), Right = work.Right, Bottom = work.Bottom };
            }
        }
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        // remember = false: always open beside the popup and keep no size (settings window sizes to its content).
        CompanionPlacement? placement = null; bool saved = remember && Config.Windows.TryGetValue(key, out placement);
        if (saved) { window.Width = placement!.Width; window.Height = placement.Height; }
        // Placed once, while the HWND exists but is not visible yet (SourceInitialized runs inside Show() before ShowWindow):
        // the window appears directly at its final place beside the popup instead of jumping there after the first frame.
        window.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            GetWindowRect(hwnd, out var rect);
            // Size in physical pixels of the popup's monitor (the companion opens there). Settings size their height to the content:
            // measure it now so the bottom clamp is already right and nothing moves afterwards.
            double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
            int width = double.IsNaN(window.Width) ? rect.Right - rect.Left : (int)Math.Round(window.Width * scale);
            int height = rect.Bottom - rect.Top;
            if (window.SizeToContent == SizeToContent.Height && !double.IsNaN(window.Width))
            {
                window.Measure(new Size(window.Width, double.IsInfinity(window.MaxHeight) ? double.PositiveInfinity : window.MaxHeight));
                if (window.DesiredSize.Height > 50) height = (int)Math.Round(Math.Min(window.DesiredSize.Height, window.MaxHeight) * scale);
            }
            else if (!double.IsNaN(window.Height)) height = (int)Math.Round(window.Height * scale);
            int x = saved ? placement!.X : mainPhysicalBounds.Left - Math.Max(0, width - (mainPhysicalBounds.Right-mainPhysicalBounds.Left)) - 12;
            if (!remember)
            {
                // Beside the popup: left of it, or right of it when the screen has no room on the left.
                var screen = Forms.Screen.FromPoint(new System.Drawing.Point(mainPhysicalBounds.Left, mainPhysicalBounds.Top)).WorkingArea;
                x = mainPhysicalBounds.Left - width - 12;
                if (x < screen.Left) x = mainPhysicalBounds.Right + 12;
            }
            int y = saved ? placement!.Y : mainPhysicalBounds.Top;
            var work = Forms.Screen.FromPoint(new System.Drawing.Point(x, y)).WorkingArea;
            var bounds = ClampWindow(x, y, Math.Min(width, work.Width), Math.Min(height, work.Height), work.Left, work.Top, work.Right, work.Bottom);
            CompanionTarget.AddOrUpdate(window, new(bounds));
            // Settings keep sizing their height to the content: move only (the HWND size follows the layout); others get their size too.
            SetWindowPos(hwnd, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Right-bounds.Left, bounds.Bottom-bounds.Top, 0x0014 | (window.SizeToContent == SizeToContent.Height ? 0x0001u : 0u));
            // Moving onto a monitor with another DPI lets Windows/WPF apply a suggested rectangle: put the corner back while still hidden.
            if (GetWindowRect(hwnd, out var now) && (now.Left != bounds.Left || now.Top != bounds.Top)) SetWindowPos(hwnd, IntPtr.Zero, bounds.Left, bounds.Top, 0, 0, 0x0015);
        };
        // Safety net only: if the final layout still leaves the work area (e.g. content grew), pull it back in; otherwise nothing moves.
        window.ContentRendered += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            GetWindowRect(hwnd, out var rect);
            // A late DPI adjustment may still have moved the corner: restore the planned place (no-op in the normal case).
            if (CompanionTarget.TryGetValue(window, out var planned) && (rect.Left != planned.Value.Left || rect.Top != planned.Value.Top))
            { SetWindowPos(hwnd, IntPtr.Zero, planned.Value.Left, planned.Value.Top, 0, 0, 0x0015); GetWindowRect(hwnd, out rect); }
            var work = Forms.Screen.FromPoint(new System.Drawing.Point(rect.Left, rect.Top)).WorkingArea;
            var bounds = ClampWindow(rect.Left, rect.Top, rect.Right-rect.Left, rect.Bottom-rect.Top, work.Left, work.Top, work.Right, work.Bottom);
            if (!bounds.Equals(rect)) SetWindowPos(hwnd, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Right-bounds.Left, bounds.Bottom-bounds.Top, 0x0014);
        };
        window.Closing += (_, _) =>
        {
            if (!remember || window.WindowState != WindowState.Normal) return;
            if (!GetWindowRect(new WindowInteropHelper(window).Handle, out var rect)) return;
            Config.Windows[key] = new CompanionPlacement(rect.Left, rect.Top, window.ActualWidth, window.ActualHeight);
            try { store.Save(); } catch (Exception error) { if (!stopped) Error(error); }
        };
        window.Closed += (_, _) =>
        {
            companionDepth = Math.Max(0, companionDepth-1);
            if (companionDepth != 0 || stopped || !mainWasVisible || !IsVisible) return;
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
            {
                if (companionDepth != 0 || stopped || !IsVisible) return;
                Left = mainLeft; Top = mainTop; UpdateLayout();
                var work = Forms.Screen.FromPoint(new System.Drawing.Point(mainPhysicalBounds.Left, mainPhysicalBounds.Top)).WorkingArea;
                var bounds = ClampWindow(mainPhysicalBounds.Left, mainPhysicalBounds.Top, mainPhysicalBounds.Right-mainPhysicalBounds.Left, mainPhysicalBounds.Bottom-mainPhysicalBounds.Top, work.Left, work.Top, work.Right, work.Bottom);
                // Restore the exact physical-pixel frame after Windows transfers activation back from an owned HWND.
                SetWindowPos(new WindowInteropHelper(this).Handle, IntPtr.Zero, bounds.Left, bounds.Top, bounds.Right-bounds.Left, bounds.Bottom-bounds.Top, 0x0014);
                InvalidateVisual(); shell.InvalidateVisual();
            }));
        };
    }
    internal static Rect ClampWindow(int x, int y, int width, int height, int left, int top, int right, int bottom)
    {
        width = Math.Clamp(width, 1, Math.Max(1, right-left)); height = Math.Clamp(height, 1, Math.Max(1, bottom-top));
        x = Math.Clamp(x, left, right-width); y = Math.Clamp(y, top, bottom-height);
        return new Rect { Left = x, Top = y, Right = x+width, Bottom = y+height };
    }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect rectangle);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}
