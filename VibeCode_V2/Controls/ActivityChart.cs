using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using VibeCode_V2.Models;

namespace VibeCode_V2.Controls;

public sealed class ActivityChart : FrameworkElement
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(IReadOnlyList<DailyCompletionStat>), typeof(ActivityChart), new FrameworkPropertyMetadata(Array.Empty<DailyCompletionStat>(), FrameworkPropertyMetadataOptions.AffectsRender));
    private int _hoveredIndex = -1;

    public ActivityChart()
    {
        MinHeight = 150;
        MouseMove += OnMouseMove;
        MouseLeave += OnMouseLeave;
    }

    public IReadOnlyList<DailyCompletionStat> Data
    {
        get => (IReadOnlyList<DailyCompletionStat>)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var values = Data;
        if (values.Count == 0 || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var accent = Application.Current.FindResource("AccentBrush") as Brush ?? Brushes.MediumSeaGreen;
        var surface = Application.Current.FindResource("ElevatedBrush") as Brush ?? Brushes.DimGray;
        var labelBrush = Application.Current.FindResource("TextSecondaryBrush") as Brush ?? Brushes.LightGray;
        var left = 8d;
        var top = 8d;
        var bottom = ActualHeight - 22;
        var plotHeight = Math.Max(1, bottom - top);
        var gap = 4d;
        var barWidth = Math.Max(2, (ActualWidth - left * 2 - gap * (values.Count - 1)) / values.Count);
        var maximum = Math.Max(1, values.Max(item => item.Count));
        drawingContext.DrawLine(new Pen(surface, 1), new Point(left, bottom), new Point(ActualWidth - left, bottom));
        for (var index = 0; index < values.Count; index++)
        {
            var value = values[index];
            var height = value.Count == 0 ? 2 : Math.Max(4, plotHeight * value.Count / maximum);
            var x = left + index * (barWidth + gap);
            var y = bottom - height;
            var brush = index == _hoveredIndex ? Brushes.White : value.Count == 0 ? surface : accent;
            drawingContext.DrawRoundedRectangle(brush, null, new Rect(x, y, barWidth, height), 3, 3);
        }

        var typeface = new Typeface("Segoe UI");
        var first = values[0].Date.ToString("dd.MM", CultureInfo.GetCultureInfo("uk-UA"));
        var last = values[^1].Date.ToString("dd.MM", CultureInfo.GetCultureInfo("uk-UA"));
        var firstText = new FormattedText(first, CultureInfo.GetCultureInfo("uk-UA"), FlowDirection.LeftToRight, typeface, 10, labelBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var lastText = new FormattedText(last, CultureInfo.GetCultureInfo("uk-UA"), FlowDirection.LeftToRight, typeface, 10, labelBrush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        drawingContext.DrawText(firstText, new Point(left, bottom + 5));
        drawingContext.DrawText(lastText, new Point(Math.Max(left, ActualWidth - lastText.Width - left), bottom + 5));
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (Data.Count == 0)
        {
            return;
        }

        var barIndex = Math.Clamp((int)(e.GetPosition(this).X / ActualWidth * Data.Count), 0, Data.Count - 1);
        if (barIndex == _hoveredIndex)
        {
            return;
        }

        _hoveredIndex = barIndex;
        var item = Data[barIndex];
        ToolTip = $"{item.Date:dd.MM.yyyy}: {item.Count}";
        InvalidateVisual();
    }

    private void OnMouseLeave(object sender, MouseEventArgs e)
    {
        _hoveredIndex = -1;
        ToolTip = null;
        InvalidateVisual();
    }
}
