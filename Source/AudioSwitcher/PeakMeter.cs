using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;

namespace Tka.AudioSwitcher;

public enum SignalState { NoSignal, Signal, Muted, Unavailable }
/// <summary>
/// Read-only endpoint peak meter in the base color (spec 2.5 "Pegel"), without a background box (spec 1.5.0).
/// Bars = 7 rising bars 3 wide, gap 4, height 18 (spec appendix C); otherwise a 24-segment line.
/// </summary>
public sealed class PeakMeter : FrameworkElement
{
    public SignalState State { get; private set; } = SignalState.NoSignal;
    public float Value { get; private set; }
    public float HeldPeak { get; private set; }
    public bool Bars { get; init; }
    private DateTimeOffset holdUntil;
    public PeakMeter() { Height = 10; MinWidth = 40; VerticalAlignment = VerticalAlignment.Center; }
    public static PeakMeter Create(bool bars) => bars ? new PeakMeter { Bars = true, Width = 7 * 3 + 6 * 4, MinWidth = 0, Height = 18 } : new PeakMeter { Width = 120 };
    public void Update(float? peak, bool muted, DateTimeOffset now)
    {
        State = peak is null || !float.IsFinite(peak.Value) ? SignalState.Unavailable : muted ? SignalState.Muted : peak > 0.0001f ? SignalState.Signal : SignalState.NoSignal;
        Value = State is SignalState.Muted or SignalState.Unavailable ? 0 : Math.Clamp(peak ?? 0, 0, 1);
        if (State is SignalState.Muted or SignalState.Unavailable) HeldPeak = 0;
        else if (Value >= HeldPeak) { HeldPeak = Value; holdUntil = now.AddMilliseconds(550); }
        else if (now >= holdUntil) HeldPeak = Math.Max(Value, HeldPeak - .08f);
        InvalidateVisual();
    }
    // A logarithmic display makes quiet speech visible. The data remain endpoint peaks, not frequency bands.
    private static double Scale(float value) => value <= 0 ? 0 : Math.Clamp((20 * Math.Log10(value) + 60) / 60, 0, 1);
    protected override void OnRender(DrawingContext drawing)
    {
        base.OnRender(drawing);
        double width = ActualWidth, height = ActualHeight, fraction = Scale(Value), held = Scale(HeldPeak);
        if (Bars)
        {
            for (int i = 0; i < 7; i++)
            {
                double level = (i + 1) / 7.0, barHeight = height * (0.3 + 0.7 * level);
                bool lit = level <= fraction + 1e-9, peak = !lit && held > 0 && level <= held + 1e-9 && level > held - 1 / 7.0;
                var brush = Theme.Brush(lit ? i == 6 ? "attention" : "action-primary" : peak ? "text-muted" : "border-default");
                drawing.DrawRectangle(brush, null, new Rect(i * 7, height - barHeight, 3, barHeight));
            }
            return;
        }
        double gap = Math.Min(2, width / 72), segment = Math.Max(0, (width - 23 * gap) / 24);
        for (int i = 0; i < 24; i++)
        {
            var brush = Theme.Brush((i + 1) / 24.0 <= fraction ? i >= 22 ? "attention" : "action-primary" : "border-default");
            drawing.DrawRectangle(brush, null, new Rect(i * (segment + gap), 1, Math.Min(segment, Math.Max(0, width - i * (segment + gap))), Math.Max(1, height - 2)));
        }
        if (held > 0) drawing.DrawRectangle(Theme.Brush("text-muted"), null, new Rect(Math.Max(0, (width - 2) * held), 0, 2, height));
    }
}
