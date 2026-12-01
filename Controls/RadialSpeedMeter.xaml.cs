using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using ModelCopier.Services;

namespace ModelCopier.Controls
{
    /// <summary>
    /// Automotive RPM-style radial gauge displaying live file replication throughput (MB/s).
    /// Uses a piecewise scale (0, 25, 50, 100, 250, 500, 1000 MB/s) so both LAN shares
    /// and local NVMe transfers animate expressively across the dial.
    /// </summary>
    public partial class RadialSpeedMeter : UserControl
    {
        private const double CenterX = 74.0;
        private const double CenterY = 66.0;
        private const double ArcRadius = 49.0;
        private const double StartAngleDeg = -120.0; // 8 o'clock (0 MB/s)
        private const double EndAngleDeg = 120.0;    // 4 o'clock (1000 MB/s)

        private static readonly double[] ScaleStops = { 0, 25, 50, 100, 250, 500, 1000 };
        private static readonly string[] ScaleLabels = { "0", "25", "50", "100", "250", "500", "1K" };

        private double _currentDisplayAngle = StartAngleDeg;

        public static readonly DependencyProperty SpeedMBpsProperty =
            DependencyProperty.Register(
                nameof(SpeedMBps),
                typeof(double),
                typeof(RadialSpeedMeter),
                new PropertyMetadata(0.0, OnSpeedChanged));

        public double SpeedMBps
        {
            get => (double)GetValue(SpeedMBpsProperty);
            set => SetValue(SpeedMBpsProperty, value);
        }

        public RadialSpeedMeter()
        {
            InitializeComponent();
            Loaded += (_, _) =>
            {
                BuildStaticDial();
                UpdateGaugeVisual(SpeedMBps, animate: false);
            };
            Unloaded += (_, _) => ThemeService.ThemeChanged -= OnThemeChanged;
            ThemeService.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged()
        {
            Dispatcher.InvokeAsync(() =>
            {
                BuildStaticDial();
                UpdateGaugeVisual(SpeedMBps, animate: false);
            });
        }

        private static void OnSpeedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RadialSpeedMeter meter)
            {
                meter.UpdateGaugeVisual((double)e.NewValue, animate: true);
            }
        }

        private void BuildStaticDial()
        {
            TrackArcPath.Data = CreateArcGeometry(StartAngleDeg, EndAngleDeg, ArcRadius);
            RedlineArcPath.Data = CreateArcGeometry(80.0, EndAngleDeg, ArcRadius);

            TicksCanvas.Children.Clear();
            int intervals = ScaleStops.Length - 1;
            double degPerInterval = (EndAngleDeg - StartAngleDeg) / intervals; // 40 deg

            for (int i = 0; i <= intervals * 4; i++)
            {
                bool isMajor = i % 4 == 0;
                bool isRedline = i >= (intervals - 1) * 4;
                double angleDeg = StartAngleDeg + i * (degPerInterval / 4.0);

                double outerR = ArcRadius - 5.0;
                double innerR = isMajor ? outerR - 6.5 : outerR - 3.5;

                Point p1 = PolarToPoint(angleDeg, innerR);
                Point p2 = PolarToPoint(angleDeg, outerR);

                var tick = new Line
                {
                    X1 = p1.X,
                    Y1 = p1.Y,
                    X2 = p2.X,
                    Y2 = p2.Y,
                    StrokeThickness = isMajor ? 1.6 : 0.9,
                    SnapsToDevicePixels = true
                };

                string brushKey = isRedline ? "DangerBrush" : (isMajor ? "PrimaryLightBrush" : "MutedTextBrush");
                tick.SetResourceReference(Shape.StrokeProperty, brushKey);
                TicksCanvas.Children.Add(tick);

                if (isMajor)
                {
                    int stopIndex = i / 4;
                    Point labelPt = PolarToPoint(angleDeg, outerR - 12.5);
                    var lbl = new TextBlock
                    {
                        Text = ScaleLabels[stopIndex],
                        FontSize = 7.5,
                        FontWeight = FontWeights.Bold
                    };
                    lbl.SetResourceReference(TextBlock.ForegroundProperty, isRedline ? "DangerBrush" : "SecondaryTextBrush");
                    lbl.Measure(new Size(40, 20));
                    Canvas.SetLeft(lbl, labelPt.X - lbl.DesiredSize.Width / 2.0);
                    Canvas.SetTop(lbl, labelPt.Y - lbl.DesiredSize.Height / 2.0);
                    TicksCanvas.Children.Add(lbl);
                }
            }
        }

        private void UpdateGaugeVisual(double speedMBps, bool animate)
        {
            double clampedSpeed = Math.Max(0.0, speedMBps);
            double targetAngle = SpeedToAngle(clampedSpeed);

            SpeedReadoutText.Text = clampedSpeed >= 100.0
                ? $"{clampedSpeed:F0}"
                : $"{clampedSpeed:F1}";

            if (clampedSpeed <= 0.05)
            {
                ValueArcPath.Data = Geometry.Empty;
            }
            else
            {
                ValueArcPath.Data = CreateArcGeometry(StartAngleDeg, targetAngle, ArcRadius);
                ValueArcPath.SetResourceReference(
                    Shape.StrokeProperty,
                    clampedSpeed >= 500.0 ? "DangerBrush" : "AccentCyanBrush");
            }

            if (animate)
            {
                var anim = new DoubleAnimation
                {
                    From = _currentDisplayAngle,
                    To = targetAngle,
                    Duration = TimeSpan.FromMilliseconds(160),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                NeedleRotate.BeginAnimation(RotateTransform.AngleProperty, anim);
            }
            else
            {
                NeedleRotate.BeginAnimation(RotateTransform.AngleProperty, null);
                NeedleRotate.Angle = targetAngle;
            }

            _currentDisplayAngle = targetAngle;
        }

        private static double SpeedToAngle(double speedMBps)
        {
            if (speedMBps <= ScaleStops[0]) return StartAngleDeg;
            if (speedMBps >= ScaleStops[^1]) return EndAngleDeg;

            int intervals = ScaleStops.Length - 1;
            double degPerInterval = (EndAngleDeg - StartAngleDeg) / intervals;

            for (int i = 0; i < intervals; i++)
            {
                if (speedMBps <= ScaleStops[i + 1])
                {
                    double t = (speedMBps - ScaleStops[i]) / (ScaleStops[i + 1] - ScaleStops[i]);
                    return StartAngleDeg + (i + t) * degPerInterval;
                }
            }

            return EndAngleDeg;
        }

        private static Point PolarToPoint(double degFromTop, double radius)
        {
            double rad = (degFromTop - 90.0) * Math.PI / 180.0;
            return new Point(CenterX + radius * Math.Cos(rad), CenterY + radius * Math.Sin(rad));
        }

        private static Geometry CreateArcGeometry(double startDeg, double endDeg, double radius)
        {
            if (endDeg - startDeg <= 0.1)
                return Geometry.Empty;

            Point start = PolarToPoint(startDeg, radius);
            Point end = PolarToPoint(endDeg, radius);
            bool isLargeArc = (endDeg - startDeg) > 180.0;

            var figure = new PathFigure
            {
                StartPoint = start,
                IsClosed = false,
                Segments =
                {
                    new ArcSegment
                    {
                        Point = end,
                        Size = new Size(radius, radius),
                        IsLargeArc = isLargeArc,
                        SweepDirection = SweepDirection.Clockwise
                    }
                }
            };

            return new PathGeometry(new[] { figure });
        }
    }
}
