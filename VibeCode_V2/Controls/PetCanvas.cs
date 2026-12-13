using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace VibeCode_V2.Controls;

public sealed class PetCanvas : FrameworkElement
{
    public static readonly DependencyProperty MoodProperty = DependencyProperty.Register(nameof(Mood), typeof(string), typeof(PetCanvas), new FrameworkPropertyMetadata("Звичайний", FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty StageProperty = DependencyProperty.Register(nameof(Stage), typeof(string), typeof(PetCanvas), new FrameworkPropertyMetadata("Яйце", FrameworkPropertyMetadataOptions.AffectsRender, OnStageChanged));

    private readonly ScaleTransform _scale = new(1, 1);
    private readonly RotateTransform _sway = new();
    private readonly DispatcherTimer _blinkTimer;
    private double _blinkRemaining;

    public PetCanvas()
    {
        RenderTransformOrigin = new Point(0.5, 0.5);
        RenderTransform = new TransformGroup { Children = new TransformCollection { _scale, _sway } };
        _scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 1.025, TimeSpan.FromSeconds(3.2))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        _sway.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-1.1, 1.1, TimeSpan.FromSeconds(6.5))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        _blinkTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(90), DispatcherPriority.Render, OnBlinkTick, Dispatcher);
        _blinkTimer.Start();
    }

    public string Mood
    {
        get => (string)GetValue(MoodProperty);
        set => SetValue(MoodProperty, value);
    }

    public string Stage
    {
        get => (string)GetValue(StageProperty);
        set => SetValue(StageProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var scale = Math.Min(width / 240, height / 240);
        drawingContext.PushTransform(new TranslateTransform((width - 240 * scale) / 2, (height - 240 * scale) / 2));
        drawingContext.PushTransform(new ScaleTransform(scale, scale));
        DrawAtmosphere(drawingContext);
        if (Stage == "Яйце")
        {
            DrawEgg(drawingContext);
        }
        else
        {
            DrawCreature(drawingContext);
        }

        drawingContext.Pop();
        drawingContext.Pop();
    }

    private void DrawAtmosphere(DrawingContext context)
    {
        var glow = FindBrush("PetGlowBrush");
        var shadow = FindBrush("PetShadowBrush");
        context.DrawEllipse(glow, null, new Point(120, 126), 92, 92);
        var breathing = 1 - Math.Abs(_scale.ScaleY - 1) * 2.5;
        context.PushTransform(new TranslateTransform(120, 218));
        context.PushTransform(new ScaleTransform(breathing, 1));
        context.DrawEllipse(shadow, null, new Point(0, 0), 52, 9);
        context.Pop();
        context.Pop();
    }

    private void DrawEgg(DrawingContext context)
    {
        var shell = new PathGeometry(
        [
            new PathFigure(new Point(120, 43),
            [
                new BezierSegment(new Point(154, 43), new Point(174, 89), new Point(172, 137), true),
                new BezierSegment(new Point(171, 183), new Point(150, 203), new Point(120, 203), true),
                new BezierSegment(new Point(90, 203), new Point(69, 183), new Point(68, 137), true),
                new BezierSegment(new Point(66, 89), new Point(86, 43), new Point(120, 43), true)
            ], true)
        ]);
        context.DrawGeometry(FindBrush("PetShellBrush"), new Pen(FindBrush("BorderBrush"), 2), shell);
        var rimPen = CreatePen(FindBrush("PetHighlightBrush"), 2, 0.55);
        context.DrawLine(rimPen, new Point(89, 73), new Point(101, 61));
        context.DrawLine(rimPen, new Point(87, 81), new Point(92, 74));
        var crackPen = CreatePen(FindBrush("PetInkBrush"), 1.4, 0.2);
        context.DrawGeometry(null, crackPen, new PathGeometry(
        [
            new PathFigure(new Point(119, 124), [new LineSegment(new Point(111, 137), true), new LineSegment(new Point(121, 142), true), new LineSegment(new Point(113, 154), true)], false),
            new PathFigure(new Point(121, 142), [new LineSegment(new Point(131, 135), true)], false)
        ]));
        context.DrawEllipse(FindBrush("PetHighlightBrush"), null, new Point(96, 76), 3, 5);
    }

    private void DrawCreature(DrawingContext context)
    {
        var ink = FindBrush("PetInkBrush");
        var bodyBrush = FindBrush("PetBodyBrush");
        var bodyPen = new Pen(FindBrush("BorderBrush"), 2.2);
        var mature = Stage is "Підліток" or "Дорослий" or "Легенда";
        var legendary = Stage == "Легенда";
        if (Stage is "Дорослий" or "Легенда")
        {
            DrawCrownTail(context, bodyBrush, bodyPen);
        }
        else
        {
            DrawTail(context, bodyBrush, bodyPen);
        }

        if (mature)
        {
            DrawHorns(context, bodyBrush, bodyPen);
        }

        var body = new PathGeometry(
        [
            new PathFigure(new Point(120, 52),
            [
                new BezierSegment(new Point(162, 50), new Point(181, 84), new Point(177, 127), true),
                new BezierSegment(new Point(175, 177), new Point(153, 204), new Point(120, 205), true),
                new BezierSegment(new Point(87, 204), new Point(65, 177), new Point(63, 127), true),
                new BezierSegment(new Point(59, 84), new Point(78, 50), new Point(120, 52), true)
            ], true)
        ]);
        context.DrawGeometry(bodyBrush, bodyPen, body);
        var rim = CreatePen(FindBrush("PetHighlightBrush"), 1.5, 0.45);
        context.DrawGeometry(null, rim, new PathGeometry([new PathFigure(new Point(83, 76), [new BezierSegment(new Point(97, 60), new Point(115, 58), new Point(130, 62), true)], false)]));

        if (legendary)
        {
            DrawAura(context);
        }

        DrawFace(context, ink);
    }

    private void DrawTail(DrawingContext context, Brush brush, Pen pen)
    {
        var tail = new PathGeometry([new PathFigure(new Point(154, 175), [new BezierSegment(new Point(185, 183), new Point(191, 157), new Point(179, 147), true), new BezierSegment(new Point(171, 142), new Point(165, 153), new Point(171, 157), true)], false)]);
        context.DrawGeometry(brush, pen, tail);
    }

    private void DrawCrownTail(DrawingContext context, Brush brush, Pen pen)
    {
        var tail = new PathGeometry([new PathFigure(new Point(148, 181), [new BezierSegment(new Point(190, 193), new Point(199, 157), new Point(176, 142), true), new BezierSegment(new Point(164, 135), new Point(157, 151), new Point(171, 158), true)], false)]);
        context.DrawGeometry(brush, pen, tail);
        context.DrawEllipse(FindBrush("AccentBrush"), null, new Point(191, 153), 4, 4);
    }

    private void DrawHorns(DrawingContext context, Brush brush, Pen pen)
    {
        var horns = new PathGeometry(
        [
            new PathFigure(new Point(78, 79), [new BezierSegment(new Point(69, 65), new Point(69, 49), new Point(80, 46), true), new BezierSegment(new Point(84, 59), new Point(91, 63), new Point(98, 66), true)], true),
            new PathFigure(new Point(162, 79), [new BezierSegment(new Point(171, 65), new Point(171, 49), new Point(160, 46), true), new BezierSegment(new Point(156, 59), new Point(149, 63), new Point(142, 66), true)], true)
        ]);
        context.DrawGeometry(brush, pen, horns);
    }

    private void DrawAura(DrawingContext context)
    {
        var accent = FindBrush("AccentBrush");
        var gold = FindBrush("GoldBrush");
        context.DrawEllipse(accent, null, new Point(52, 102), 3, 3);
        context.DrawEllipse(gold, null, new Point(185, 91), 2.5, 2.5);
        context.DrawEllipse(accent, null, new Point(185, 181), 2, 2);
        context.DrawEllipse(gold, null, new Point(57, 169), 2, 2);
        context.DrawEllipse(accent, null, new Point(113, 30), 2.5, 2.5);
    }

    private void DrawFace(DrawingContext context, Brush ink)
    {
        var sleepy = Mood == "Сонний";
        var sad = Mood == "Сумний";
        var blink = _blinkRemaining > 0;
        var eyePen = new Pen(ink, 1.4);
        if (sleepy || blink)
        {
            var lidPen = new Pen(ink, 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            context.DrawLine(lidPen, new Point(88, 116), new Point(105, 117));
            context.DrawLine(lidPen, new Point(135, 117), new Point(152, 116));
        }
        else
        {
            var leftEye = CreateEye(new Point(85, 113), -1);
            var rightEye = CreateEye(new Point(135, 113), 1);
            context.DrawGeometry(FindBrush("PetHighlightBrush"), eyePen, leftEye);
            context.DrawGeometry(FindBrush("PetHighlightBrush"), eyePen, rightEye);
            context.DrawEllipse(ink, null, new Point(96, 115), 4, 6);
            context.DrawEllipse(ink, null, new Point(146, 115), 4, 6);
            context.DrawEllipse(FindBrush("PetHighlightBrush"), null, new Point(97, 113), 1.3, 1.3);
            context.DrawEllipse(FindBrush("PetHighlightBrush"), null, new Point(147, 113), 1.3, 1.3);
        }

        var browPen = CreatePen(ink, 1.5, 0.55);
        if (sad)
        {
            context.DrawLine(browPen, new Point(87, 101), new Point(101, 105));
            context.DrawLine(browPen, new Point(137, 105), new Point(151, 101));
        }
        else if (sleepy)
        {
            context.DrawLine(browPen, new Point(88, 106), new Point(101, 104));
            context.DrawLine(browPen, new Point(137, 104), new Point(150, 106));
        }

        var mouthPen = CreatePen(ink, 1.8, 0.82);
        var mouthCurve = sad
            ? new BezierSegment(new Point(107, 151), new Point(132, 151), new Point(140, 157), true)
            : new BezierSegment(new Point(107, 158), new Point(132, 158), new Point(140, 151), true);
        context.DrawGeometry(null, mouthPen, new PathGeometry([new PathFigure(new Point(100, 151), [mouthCurve], false)]));
    }

    private static PathGeometry CreateEye(Point start, int direction)
    {
        var path = direction < 0
            ? new PathFigure(start, [new BezierSegment(new Point(90, 105), new Point(101, 105), new Point(106, 113), true), new BezierSegment(new Point(102, 122), new Point(91, 123), new Point(86, 117), true)], true)
            : new PathFigure(start, [new BezierSegment(new Point(140, 105), new Point(151, 105), new Point(156, 113), true), new BezierSegment(new Point(152, 122), new Point(141, 123), new Point(136, 117), true)], true);
        return new PathGeometry([path]);
    }

    private Brush FindBrush(string key) => TryFindResource(key) as Brush ?? Brushes.Transparent;

    private static Pen CreatePen(Brush source, double thickness, double opacity)
    {
        var brush = (Brush)source.Clone();
        brush.Opacity = opacity;
        return new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    }

    private void OnBlinkTick(object? sender, EventArgs e)
    {
        if (_blinkRemaining > 0)
        {
            _blinkRemaining -= 0.09;
            if (_blinkRemaining < 0)
            {
                _blinkRemaining = 0;
            }

            InvalidateVisual();
            return;
        }

        if (Stage != "Яйце" && Random.Shared.NextDouble() < 0.012)
        {
            _blinkRemaining = 0.18;
            InvalidateVisual();
        }
    }

    private static void OnStageChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs eventArgs)
    {
        if (dependencyObject is PetCanvas pet)
        {
            pet.InvalidateVisual();
            pet._scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 1.06, TimeSpan.FromMilliseconds(220))
            {
                AutoReverse = true,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
            });
        }
    }
}
