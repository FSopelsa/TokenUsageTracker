using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace TokenUsageTracker;

public sealed class UsageRing : FrameworkElement
{
    private static readonly Pen Track = new(new SolidColorBrush(Color.FromRgb(42, 51, 61)), 2.5);
    private static readonly Pen FocusOutline = new(Brushes.White, 1);
    private static readonly Typeface NumberTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private double? remaining;
    private Brush numberBrush = Brushes.White;
    private Brush arcBrush = Brushes.White;

    static UsageRing()
    {
        Track.Freeze();
        FocusOutline.Freeze();
    }

    public UsageRing()
    {
        Focusable = true;
        ToolTipService.SetShowsToolTipOnKeyboardFocus(this, true);
    }

    internal void SetReading(double? remaining, Brush numberBrush, Brush arcBrush, string details)
    {
        this.remaining = remaining;
        this.numberBrush = numberBrush;
        this.arcBrush = arcBrush;
        ToolTip = details;
        AutomationProperties.SetName(this, details.Split('\n', 2)[0]);
        AutomationProperties.SetHelpText(this, details);
        InvalidateVisual();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    protected override void OnRender(DrawingContext drawing)
    {
        var bounds = new Rect(RenderSize);
        drawing.DrawRectangle(Brushes.Transparent, null, bounds);
        var center = new Point(bounds.Width / 2, bounds.Height / 2);
        double radius = Math.Min(center.X, center.Y) - 2;
        if (radius <= 0) return;

        drawing.DrawEllipse(null, Track, center, radius, radius);
        if (remaining is > 0)
        {
            double fraction = remaining.Value / 100;
            var pen = new Pen(arcBrush, Track.Thickness);
            if (fraction >= 1)
            {
                drawing.DrawEllipse(null, pen, center, radius, radius);
            }
            else
            {
                double angle = fraction * 2 * Math.PI;
                var end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
                var arc = new StreamGeometry();
                using (var path = arc.Open())
                {
                    path.BeginFigure(new Point(center.X, center.Y - radius), isFilled: false, isClosed: false);
                    path.ArcTo(end, new Size(radius, radius), 0, fraction > 0.5, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
                }
                drawing.DrawGeometry(null, pen, arc);
            }
        }

        string value = remaining is { } available ? Math.Floor(available).ToString(CultureInfo.CurrentCulture) + "%" : "—";
        var text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            NumberTypeface, 9.5, numberBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        drawing.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
        if (IsKeyboardFocused)
            drawing.DrawRoundedRectangle(null, FocusOutline, new Rect(0.5, 0.5, bounds.Width - 1, bounds.Height - 1), 4, 4);
    }

    protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusedChanged(e);
        InvalidateVisual();
    }
}
