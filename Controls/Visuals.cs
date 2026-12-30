using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace NightWatch.Controls
{
    /// <summary>Falling-glyph "digital rain". Colors follow the nearest Accent resource.</summary>
    public class MatrixRain : FrameworkElement
    {
        public string Glyphs { get; set; } = "アイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワン0123456789ABCDEFZ:.=*+<>";

        /// <summary>Optional second color; trails alternate between Accent and this.</summary>
        public string AltBrushKey { get; set; }

        readonly Random rng = new Random();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
        const double Cell = 16;
        Col[] cols = Array.Empty<Col>();
        int rows;
        readonly Dictionary<string, FormattedText> cache = new Dictionary<string, FormattedText>();
        Color cacheA, cacheB;
        readonly Typeface face = new Typeface(
            new FontFamily("Yu Gothic UI, MS Gothic, Consolas"), FontStyles.Normal, FontWeights.Normal,
            FontStretches.Normal);

        class Col
        {
            public double Head, Speed;
            public int Len;
            public char[] G;
            public bool Alt;
        }

        public MatrixRain()
        {
            IsHitTestVisible = false;
            timer.Tick += (s, e) =>
            {
                Step();
                InvalidateVisual();
            };
            Loaded += (s, e) => timer.Start();
            Unloaded += (s, e) => timer.Stop();
            SizeChanged += (s, e) => Reset();
        }

        void Reset()
        {
            int n = (int)(ActualWidth / Cell) + 1;
            rows = (int)(ActualHeight / Cell) + 1;
            cols = new Col[n];
            for (int i = 0; i < n; i++)
            {
                cols[i] = new Col();
                Respawn(cols[i], true);
            }
        }

        void Respawn(Col c, bool first)
        {
            c.Head = first ? -rng.NextDouble() * rows : -rng.NextDouble() * 12;
            c.Speed = 0.25 + rng.NextDouble() * 0.7;
            c.Len = 8 + rng.Next(22);
            c.Alt = AltBrushKey != null && rng.NextDouble() < 0.4;
            c.G = new char[rows + 1];
            for (int i = 0; i < c.G.Length; i++) c.G[i] = Glyphs[rng.Next(Glyphs.Length)];
        }

        void Step()
        {
            foreach (var c in cols)
            {
                c.Head += c.Speed;
                if (c.Head - c.Len > rows) Respawn(c, false);
                if (rng.NextDouble() < 0.3) c.G[rng.Next(c.G.Length)] = Glyphs[rng.Next(Glyphs.Length)];
            }
        }

        FormattedText Glyph(char ch, int kind, Color a, Color b, double ppd)
        {
            string key = ch + "|" + kind;
            if (!cache.TryGetValue(key, out var ft))
            {
                Brush br = kind == 0 ? Brushes.White : new SolidColorBrush(kind == 1 ? a : b);
                ft = new FormattedText(
                    ch.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 14, br, ppd);
                cache[key] = ft;
            }
            return ft;
        }

        protected override void OnRender(DrawingContext dc)
        {
            var a = ((TryFindResource("Accent") as SolidColorBrush)?.Color) ?? Colors.Lime;
            var b = AltBrushKey != null ? (((TryFindResource(AltBrushKey) as SolidColorBrush)?.Color) ?? a) : a;
            if (a != cacheA || b != cacheB)
            {
                cache.Clear();
                cacheA = a;
                cacheB = b;
            }
            double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                int head = (int)c.Head;
                for (int k = 0; k < c.Len; k++)
                {
                    int row = head - k;
                    if (row < 0 || row >= c.G.Length) continue;
                    double op = k == 0 ? 1 : (1 - k / (double)c.Len) * 0.85;
                    dc.PushOpacity(op);
                    dc.DrawText(
                        Glyph(c.G[row], k == 0 ? 0 : (c.Alt ? 2 : 1), a, b, ppd), new Point(i * Cell, row * Cell));
                    dc.Pop();
                }
            }
        }
    }

    /// <summary>270° ring gauge.</summary>
    public class RingGauge : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value), typeof(double), typeof(RingGauge),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            nameof(Label), typeof(string), typeof(RingGauge),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));
        public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

        public RingGauge() { App.AccentChanged += InvalidateVisual; }

        protected override void OnRender(DrawingContext dc)
        {
            double s = Math.Min(ActualWidth, ActualHeight);
            if (s < 30) return;
            var c = new Point(ActualWidth / 2, ActualHeight / 2);
            double r = s / 2 - 6;
            var accent = (TryFindResource("Accent") as Brush) ?? Brushes.Cyan;
            var line = (TryFindResource("Line") as Brush) ?? Brushes.Gray;
            var dim = (TryFindResource("TextDim") as Brush) ?? Brushes.Gray;
            var text = (TryFindResource("Text") as Brush) ?? Brushes.White;
            double v = Math.Max(0, Math.Min(100, Value));
            double th = Math.Max(4, s * 0.055);

            dc.DrawGeometry(null, new Pen(line, th), Arc(c, r, 135, 270));
            if (v > 0.3) dc.DrawGeometry(null, new Pen(accent, th), Arc(c, r, 135, 270 * v / 100));

            var tick = new Pen(dim, 1);
            for (int i = 0; i <= 20; i++)
            {
                double ang = (135 + 270.0 * i / 20) * Math.PI / 180;
                double r1 = r - th - 3, r2 = r - th - (i % 5 == 0 ? 10 : 6);
                dc.DrawLine(
                    tick, new Point(c.X + Math.Cos(ang) * r1, c.Y + Math.Sin(ang) * r1),
                    new Point(c.X + Math.Cos(ang) * r2, c.Y + Math.Sin(ang) * r2));
            }

            double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var head = new Typeface(
                new FontFamily("Bahnschrift"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            var ft = new FormattedText(
                $"{v:0}%", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, head, s * 0.2, text, ppd);
            dc.DrawText(ft, new Point(c.X - ft.Width / 2, c.Y - ft.Height / 2 - 2));
            var lt = new FormattedText(
                Label ?? "", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Consolas"),
                Math.Max(9, s * 0.075), dim, ppd);
            dc.DrawText(lt, new Point(c.X - lt.Width / 2, c.Y + r * 0.58));
        }

        static Geometry Arc(Point c, double r, double startDeg, double sweepDeg)
        {
            double a0 = startDeg * Math.PI / 180, a1 = (startDeg + sweepDeg) * Math.PI / 180;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(new Point(c.X + r * Math.Cos(a0), c.Y + r * Math.Sin(a0)), false, false);
                ctx.ArcTo(
                    new Point(c.X + r * Math.Cos(a1), c.Y + r * Math.Sin(a1)), new Size(r, r), 0, sweepDeg > 180,
                    SweepDirection.Clockwise, true, false);
            }
            g.Freeze();
            return g;
        }
    }

    /// <summary>Scrolling bar chart.</summary>
    public class BarStream : FrameworkElement
    {
        readonly double[] vals = new double[44];

        public BarStream()
        {
            var r = new Random();
            for (int i = 0; i < vals.Length; i++) vals[i] = 0.3 + r.NextDouble() * 0.5;
        }

        public void Push(double v)
        {
            Array.Copy(vals, 1, vals, 0, vals.Length - 1);
            vals[vals.Length - 1] = Math.Max(0.04, Math.Min(1, v));
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 5 || h < 5) return;
            var ac = ((TryFindResource("Accent") as SolidColorBrush)?.Color) ?? Colors.Cyan;
            double bw = w / vals.Length;
            for (int i = 0; i < vals.Length; i++)
            {
                double bh = vals[i] * h;
                byte a = (byte)(50 + 205.0 * i / (vals.Length - 1));
                dc.DrawRectangle(
                    new SolidColorBrush(Color.FromArgb(a, ac.R, ac.G, ac.B)), null,
                    new Rect(i * bw + 1, h - bh, Math.Max(1, bw - 2), bh));
            }
        }
    }

    /// <summary>Animated relationship web for the Intel Profiler.</summary>
    public class NodeGraph : FrameworkElement
    {
        public class Node
        {
            public string Label, Sub;
            public double Angle, Dist, Speed;
            public bool Flag;
        }

        readonly List<Node> nodes = new List<Node>();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Typeface mono = new Typeface("Consolas");
        string center = "";
        double born;

        public NodeGraph()
        {
            ClipToBounds = true;
            Loaded += (s, e) => CompositionTarget.Rendering += Frame;
            Unloaded += (s, e) => CompositionTarget.Rendering -= Frame;
        }

        double last;

        void Frame(object s, EventArgs e)
        {
            double t = clock.Elapsed.TotalSeconds;
            if (t - last < 1.0 / 40) return;
            last = t;
            InvalidateVisual();
        }

        public void SetData(string centerLabel, IEnumerable<Node> list)
        {
            center = centerLabel;
            nodes.Clear();
            nodes.AddRange(list);
            born = clock.Elapsed.TotalSeconds;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 40 || h < 40) return;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
            var ac = ((TryFindResource("Accent") as SolidColorBrush)?.Color) ?? Colors.Cyan;
            var danger = ((TryFindResource("Danger") as SolidColorBrush)?.Color) ?? Colors.Red;
            var text = (TryFindResource("Text") as Brush) ?? Brushes.White;
            var dim = (TryFindResource("TextDim") as Brush) ?? Brushes.Gray;
            double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            double t = clock.Elapsed.TotalSeconds;
            double age = t - born;
            var c = new Point(w / 2, h / 2);
            double R = Math.Max(30, Math.Min(w / 2 - 92, h / 2 - 34));
            SolidColorBrush A(Color col, double a) =>
                new SolidColorBrush(Color.FromArgb((byte)(Math.Max(0, Math.Min(1, a)) * 255), col.R, col.G, col.B));

            // orbit rings
            for (int i = 1; i <= 3; i++)
                dc.DrawEllipse(
                    null, new Pen(A(ac, 0.08), 1) { DashStyle = new DashStyle(new double[] { 2, 4 }, t * 2) }, c,
                    R * i / 3, R * i / 3);

            var pts = new List<Point>();
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                double grow = Math.Min(1, Math.Max(0, (age - i * 0.12) / 0.6));
                double ang = n.Angle + t * n.Speed;
                double d = R * n.Dist * (1 - Math.Pow(1 - grow, 3));
                pts.Add(new Point(c.X + Math.Cos(ang) * d, c.Y + Math.Sin(ang) * d * 0.82));
            }

            // cross links between neighbours
            for (int i = 0; i < pts.Count; i++)
                if (i % 2 == 0) dc.DrawLine(new Pen(A(ac, 0.1), 1), pts[i], pts[(i + 1) % pts.Count]);

            for (int i = 0; i < pts.Count; i++)
            {
                var n = nodes[i];
                var col = n.Flag ? danger : ac;
                dc.DrawLine(new Pen(A(col, 0.35), 1.1), c, pts[i]);
                double ph = (t * 0.5 + i * 0.17) % 1.0;
                var pulse = new Point(c.X + (pts[i].X - c.X) * ph, c.Y + (pts[i].Y - c.Y) * ph);
                dc.DrawEllipse(A(col, 0.9), null, pulse, 1.8, 1.8);
            }

            double glow = 0.5 + 0.5 * Math.Sin(t * 2.2);
            dc.DrawEllipse(A(ac, 0.08 + 0.08 * glow), null, c, 34, 34);
            dc.DrawEllipse(A(ac, 0.18), new Pen(A(ac, 1), 1.6), c, 22, 22);
            var cf = new FormattedText(
                center, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mono, 10, text, ppd);
            dc.DrawText(cf, new Point(c.X - cf.Width / 2, c.Y + 26));
            var core = new FormattedText(
                "SUBJ", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mono, 9, new SolidColorBrush(ac), ppd);
            dc.DrawText(core, new Point(c.X - core.Width / 2, c.Y - core.Height / 2));

            for (int i = 0; i < pts.Count; i++)
            {
                var n = nodes[i];
                var col = n.Flag ? danger : ac;
                var p = pts[i];
                dc.DrawEllipse(A(col, 0.15), new Pen(A(col, 0.9), 1.2), p, 7, 7);
                dc.DrawEllipse(A(col, 1), null, p, 2.5, 2.5);
                var lf = new FormattedText(
                    n.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mono, 10, text, ppd);
                var sf = new FormattedText(
                    n.Sub, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mono, 9,
                    n.Flag ? new SolidColorBrush(danger) : dim, ppd);
                bool right = p.X >= c.X;
                double lx = right ? p.X + 11 : p.X - 11 - Math.Max(lf.Width, sf.Width);
                lx = Math.Max(2, Math.Min(w - Math.Max(lf.Width, sf.Width) - 2, lx));
                dc.DrawText(lf, new Point(lx, p.Y - 12));
                dc.DrawText(sf, new Point(lx, p.Y + 1));
            }
        }
    }

    /// <summary>One number on the dashboard, with a small line chart that drifts on its own.</summary>
    public class StatTile : Border
    {
        readonly TextBlock val;
        readonly Polyline spark;
        readonly List<double> pts = new List<double>();

        public StatTile(string title, string value, string subText, string valueKey = "Text")
        {
            Margin = new Thickness(6);
            Padding = new Thickness(16, 12, 16, 12);
            BorderThickness = new Thickness(1);
            SetResourceReference(BackgroundProperty, "Panel");
            SetResourceReference(BorderBrushProperty, "Line");
            var g = new Grid();
            Child = g;
            var bar = new Rectangle
            {
                Width = 28, Height = 2, HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(-16, -12, 0, 0)
            };
            bar.SetResourceReference(Shape.FillProperty, "Accent");
            g.Children.Add(bar);
            var st = new StackPanel();
            st.Children.Add(UI.Txt(title, "Mono", 11, "TextDim"));
            val = UI.Txt(value, "Head", 32, valueKey, FontWeights.SemiBold);
            val.Margin = new Thickness(0, 2, 0, 0);
            st.Children.Add(val);
            st.Children.Add(UI.Txt(subText, "Mono", 11, "TextDim"));
            g.Children.Add(st);
            spark = new Polyline
            {
                StrokeThickness = 1.5, Width = 110, Height = 36, HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom, StrokeLineJoin = PenLineJoin.Round
            };
            spark.SetResourceReference(Shape.StrokeProperty, "Accent");
            g.Children.Add(spark);
            var r = new Random(title.GetHashCode());
            double v = 50;
            for (int i = 0; i < 24; i++)
            {
                v += r.NextDouble() * 10 - 4.5;
                Push(v);
            }
        }

        public void SetText(string s) => val.Text = s;

        static readonly Random walk = new Random();

        /// <summary>Next point of a random walk, so the line never jumps.</summary>
        public void Nudge() => Push(pts[pts.Count - 1] + walk.NextDouble() * 10 - 5);

        public void Push(double v)
        {
            pts.Add(v);
            if (pts.Count > 24) pts.RemoveAt(0);
            double min = pts.Min(), max = pts.Max();
            if (max - min < 1e-6) max = min + 1;
            var pc = new PointCollection();
            for (int i = 0; i < pts.Count; i++)
                pc.Add(new Point(i * (110.0 / 23), 34 - (pts[i] - min) / (max - min) * 30));
            spark.Points = pc;
        }
    }
}
