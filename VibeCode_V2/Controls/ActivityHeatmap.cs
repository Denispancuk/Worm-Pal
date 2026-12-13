using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using VibeCode_V2.Models;

namespace VibeCode_V2.Controls;

public sealed class ActivityHeatmap : FrameworkElement
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(IReadOnlyList<DailyCompletionStat>), typeof(ActivityHeatmap), new FrameworkPropertyMetadata(Array.Empty<DailyCompletionStat>(), FrameworkPropertyMetadataOptions.AffectsRender));
    private int _hoveredIndex = -1;

    public ActivityHeatmap()
    {
        MinHeight = 86;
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
        if (Data.Count == 0 || ActualWidth <= 0)
        {
            return;
        }

        var accent = Application.Current.FindResource("AccentBrush") as SolidColorBrush ?? Brushes.MediumSeaGreen;
        var empty = Application.Current.FindResource("ElevatedBrush") as Brush ?? Brushes.DimGray;
        const double cellSize = 9;
        const double gap = 4;
        var columns = (int)Math.Ceiling(Data.Count / 7d);
        var totalWidth = columns * (cellSize + gap) - gap;
        var offsetX = Math.Max(0, (ActualWidth - totalWidth) / 2);
        var maxCount = Math.Max(1, Data.Max(item => item.Count));
        for (var index = 0; index < Data.Count; index++)
        {
            var column = index / 7;
            var row = (int)Data[index].Date.DayOfWeek;
            var intensity = Data[index].Count == 0 ? 0 : 0.3 + 0.7 * Data[index].Count / maxCount;
            var color = Color.FromArgb((byte)(255 * intensity), accent.Color.R, accent.Color.G, accent.Color.B);
            var brush = index == _hoveredIndex ? Brushes.White : Data[index].Count == 0 ? empty : new SolidColorBrush(color);
            drawingContext.DrawRoundedRectangle(brush, null, new Rect(offsetX + column * (cellSize + gap), 4 + row * (cellSize + gap), cellSize, cellSize), 2, 2);
        }

        var label = new FormattedText("12 тижнів", CultureInfo.GetCultureInfo("uk-UA"), FlowDirection.LeftToRight, new Typeface("Segoe UI"), 10, Application.Current.FindResource("TextSecondaryBrush") as Brush ?? Brushes.LightGray, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        drawingContext.DrawText(label, new Point(offsetX, 4 + 7 * (cellSize + gap)));
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (Data.Count == 0 || ActualWidth <= 0)
        {
            return;
        }

        const double cellSize = 9;
        const double gap = 4;
        var columns = (int)Math.Ceiling(Data.Count / 7d);
        var totalWidth = columns * (cellSize + gap) - gap;
        var offsetX = Math.Max(0, (ActualWidth - totalWidth) / 2);
        var position = e.GetPosition(this);
        var column = (int)((position.X - offsetX) / (cellSize + gap));
        var row = (int)((position.Y - 4) / (cellSize + gap));
        var index = column * 7 + row;
        if (column < 0 || row < 0 || row > 6 || index >= Data.Count || index == _hoveredIndex)
        {
            return;
        }

        _hoveredIndex = index;
        var item = Data[index];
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
