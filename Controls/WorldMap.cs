using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace NightWatch.Controls
{
    /// <summary>
    /// Dot-matrix world map drawn from rough continent outlines. Everything on it
    /// (pings, arcs, routes, targets) is decoration driven by random numbers.
    /// </summary>
    public class WorldMap : FrameworkElement
    {
        public static readonly DependencyProperty AutoTrafficProperty = DependencyProperty.Register(
            nameof(AutoTraffic), typeof(bool), typeof(WorldMap), new PropertyMetadata(false));

        public bool AutoTraffic
        {
            get => (bool)GetValue(AutoTrafficProperty);
            set => SetValue(AutoTrafficProperty, value);
        }

        const double LatTop = 80, LatBottom = -58;
        static readonly List<Point[]> Land, Water;
        static readonly List<Point> Samples;

        // explicit order: the outline tables at the bottom of the file must exist first
        static WorldMap()
        {
            Land = Build(LandData);
            Water = Build(WaterData);
            Samples = BuildSamples();
        }

        readonly Random rng = new Random();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly List<ArcFx> arcs = new List<ArcFx>();
        readonly List<PingFx> pings = new List<PingFx>();
        readonly List<Hop> route = new List<Hop>();
        readonly Typeface mono = new Typeface("Consolas");
        Point? target;
        double targetStart;
        double lastFrame, nextSpawn;
        StreamGeometry dots;
        Rect dotsRect;
        Point? mouse;

        class ArcFx
        {
            public Point A, B;
            public double Start, Dur;
            public bool Arrived;
        }

        class PingFx { public Point P; public double Start; }

        class Hop
        {
            public Point P;
            public string Label;
            public double Start;
        }

        double Now => clock.Elapsed.TotalSeconds;

        public WorldMap()
        {
            ClipToBounds = true;
            Loaded += (s, e) => CompositionTarget.Rendering += OnFrame;
            Unloaded += (s, e) => CompositionTarget.Rendering -= OnFrame;
            MouseMove += (s, e) => mouse = e.GetPosition(this);
            MouseLeave += (s, e) => mouse = null;
        }

        public void ClearRoute()
        {
            route.Clear();
            target = null;
            pings.Clear();
        }

        public void AddHop(double lon, double lat, string label) =>
            route.Add(new Hop { P = new Point(lon, lat), Label = label, Start = Now });

        public void SetTarget(double lon, double lat)
        {
            target = new Point(lon, lat);
            targetStart = Now;
        }

        void OnFrame(object sender, EventArgs e)
        {
            double t = Now;
            if (t - lastFrame < 1.0 / 45) return;
            lastFrame = t;
            if (AutoTraffic && t > nextSpawn)
            {
                nextSpawn = t + 0.2 + rng.NextDouble() * 0.5;
                var a = Samples[rng.Next(Samples.Count)];
                var b = Samples[rng.Next(Samples.Count)];
                if ((a - b).Length > 25)
                {
                    arcs.Add(new ArcFx { A = a, B = b, Start = t, Dur = 1.2 + rng.NextDouble() * 1.4 });
                    pings.Add(new PingFx { P = a, Start = t });
                }
            }
            foreach (var a in arcs)
                if (!a.Arrived && t - a.Start >= a.Dur)
                {
                    a.Arrived = true;
                    pings.Add(new PingFx { P = a.B, Start = t });
                }
            arcs.RemoveAll(x => t - x.Start > x.Dur + 1.2);
            pings.RemoveAll(x => t - x.Start > 1.6);
            InvalidateVisual();
        }

        Rect MapRect()
        {
            double w = ActualWidth, h = ActualHeight;
            double s = Math.Min(w / 360, h / (LatTop - LatBottom));
            double mw = 360 * s, mh = Math.Min(h, (LatTop - LatBottom) * s * 1.4); // stretch a little to fill tall panels
            return new Rect((w - mw) / 2, (h - mh) / 2, mw, mh);
        }

        static Point Proj(Point lonLat, Rect r) =>
            new Point(
                r.X + (lonLat.X + 180) / 360 * r.Width, r.Y + (LatTop - lonLat.Y) / (LatTop - LatBottom) * r.Height);

        static SolidColorBrush B(Color c, double a) =>
            new SolidColorBrush(Color.FromArgb((byte)Math.Max(0, Math.Min(255, a * 255)), c.R, c.G, c.B));

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 20 || h < 20) return;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
            var r = MapRect();
            var accent = (TryFindResource("Accent") as SolidColorBrush) ?? Brushes.Cyan;
            Color ac = accent.Color;
            double t = Now;
            double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            // graticule
            var gridPen = new Pen(B(ac, 0.08), 0.6);
            for (int lon = -150; lon <= 150; lon += 30)
            {
                double x = Proj(new Point(lon, 0), r).X;
                dc.DrawLine(gridPen, new Point(x, r.Top), new Point(x, r.Bottom));
            }
            for (int lat = -30; lat <= 60; lat += 30)
            {
                double y = Proj(new Point(0, lat), r).Y;
                dc.DrawLine(gridPen, new Point(r.Left, y), new Point(r.Right, y));
            }

            // land dots
            if (dots == null || dotsRect != r) BuildDots(r);
            dc.DrawGeometry(B(ac, 0.42), null, dots);

            // radar sweep
            double sx = r.Left + ((t * 0.08) % 1.0) * r.Width;
            var sweep = new LinearGradientBrush(
                Color.FromArgb(0, ac.R, ac.G, ac.B), Color.FromArgb(0x30, ac.R, ac.G, ac.B), 0);
            dc.DrawRectangle(sweep, null, new Rect(sx - 90, r.Top, 90, r.Height));
            dc.DrawLine(new Pen(B(ac, 0.55), 1), new Point(sx, r.Top), new Point(sx, r.Bottom));

            foreach (var a in arcs)
            {
                double p = Math.Min(1, (t - a.Start) / a.Dur);
                double fade = p < 1 ? 1 : Math.Max(0, 1 - (t - a.Start - a.Dur) / 1.2);
                DrawArc(dc, Proj(a.A, r), Proj(a.B, r), Ease(p), ac, fade, 1.3);
            }

            foreach (var pg in pings)
            {
                double k = (t - pg.Start) / 1.6;
                var pt = Proj(pg.P, r);
                dc.DrawEllipse(null, new Pen(B(ac, 0.8 * (1 - k)), 1.2), pt, 3 + 16 * k, 3 + 16 * k);
                dc.DrawEllipse(B(ac, 0.9 * (1 - k)), null, pt, 2, 2);
            }

            // trace route
            var label = new SolidColorBrush(Color.FromArgb(0xD0, 5, 8, 14));
            for (int i = 0; i < route.Count; i++)
            {
                var hop = route[i];
                var pt = Proj(hop.P, r);
                bool reached = true;
                if (i > 0)
                {
                    double p = Math.Min(1, (t - hop.Start) / 0.9);
                    DrawArc(dc, Proj(route[i - 1].P, r), pt, Ease(p), ac, 1, 2);
                    reached = p >= 1;
                }
                if (!reached) continue;
                dc.DrawRectangle(accent, null, new Rect(pt.X - 3, pt.Y - 3, 6, 6));
                dc.DrawEllipse(null, new Pen(B(ac, 0.5), 1), pt, 7, 7);
                var ft = new FormattedText(
                    hop.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mono, 10, accent, ppd);
                double lx = pt.X + 9 + ft.Width + 12 > w ? pt.X - 19 - ft.Width : pt.X + 9; // flip left at the edge
                dc.DrawRectangle(
                    label, new Pen(B(ac, 0.4), 0.8), new Rect(lx, pt.Y - 18, ft.Width + 10, ft.Height + 3));
                dc.DrawText(ft, new Point(lx + 5, pt.Y - 16.5));
            }

            if (target.HasValue)
            {
                var pt = Proj(target.Value, r);
                double k = t - targetStart;
                var red = Color.FromRgb(0xFF, 0x2E, 0x4D);
                var cross = new Pen(B(red, 0.5), 1) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) };
                dc.DrawLine(cross, new Point(r.Left, pt.Y), new Point(r.Right, pt.Y));
                dc.DrawLine(cross, new Point(pt.X, r.Top), new Point(pt.X, r.Bottom));
                for (int i = 0; i < 3; i++)
                {
                    double ph = (k * 0.8 + i / 3.0) % 1.0;
                    dc.DrawEllipse(null, new Pen(B(red, 0.9 * (1 - ph)), 1.6), pt, 6 + 42 * ph, 6 + 42 * ph);
                }
                double box = Math.Max(16, 140 - k * 180);
                Brackets(dc, pt, box, new Pen(new SolidColorBrush(red), 1.6));
                dc.DrawEllipse(new SolidColorBrush(red), null, pt, 4, 4);
                var ft = new FormattedText(
                    "TARGET LOCKED", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mono, 11,
                    new SolidColorBrush(red), ppd);
                dc.DrawText(
                    ft,
                    new Point(
                        pt.X + box / 2 + 8 + ft.Width > w ? pt.X - box / 2 - 8 - ft.Width : pt.X + box / 2 + 8,
                        pt.Y + box / 2 + 2));
            }

            // hover crosshair + readout
            if (mouse.HasValue && r.Contains(mouse.Value))
            {
                var m = mouse.Value;
                var hp = new Pen(B(ac, 0.25), 0.8);
                dc.DrawLine(hp, new Point(r.Left, m.Y), new Point(r.Right, m.Y));
                dc.DrawLine(hp, new Point(m.X, r.Top), new Point(m.X, r.Bottom));
                double lon = (m.X - r.Left) / r.Width * 360 - 180;
                double lat = LatTop - (m.Y - r.Top) / r.Height * (LatTop - LatBottom);
                var ft = new FormattedText(
                    $"{lat:+00.00;-00.00}  {lon:+000.00;-000.00}", CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, mono, 10, accent, ppd);
                dc.DrawText(ft, new Point(m.X + 8, m.Y + 6));
            }
        }

        static void Brackets(DrawingContext dc, Point c, double s, Pen pen)
        {
            double h = s / 2, l = Math.Min(12, s / 3);
            void Corner(double x, double y, double dx, double dy)
            {
                dc.DrawLine(pen, new Point(x, y), new Point(x + dx * l, y));
                dc.DrawLine(pen, new Point(x, y), new Point(x, y + dy * l));
            }
            Corner(c.X - h, c.Y - h, 1, 1);
            Corner(c.X + h, c.Y - h, -1, 1);
            Corner(c.X - h, c.Y + h, 1, -1);
            Corner(c.X + h, c.Y + h, -1, -1);
        }

        static double Ease(double p) => 1 - Math.Pow(1 - p, 3);

        static Point Bez(Point a, Point c, Point b, double t)
        {
            double u = 1 - t;
            return new Point(u * u * a.X + 2 * u * t * c.X + t * t * b.X, u * u * a.Y + 2 * u * t * c.Y + t * t * b.Y);
        }

        static void DrawArc(DrawingContext dc, Point a, Point b, double p, Color c, double alpha, double thick)
        {
            if (p <= 0 || alpha <= 0) return;
            var d = b - a;
            var mid = a + d / 2;
            var ctrl = new Point(mid.X, mid.Y - d.Length * 0.35);
            int n = Math.Max(4, (int)(40 * p));
            var geo = new StreamGeometry();
            Point head = a;
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(a, false, false);
                for (int i = 1; i <= n; i++)
                {
                    head = Bez(a, ctrl, b, p * i / n);
                    ctx.LineTo(head, true, false);
                }
            }
            geo.Freeze();
            dc.DrawGeometry(null, new Pen(B(c, 0.8 * alpha), thick), geo);
            if (p < 1)
            {
                dc.DrawEllipse(B(c, 0.35 * alpha), null, head, 6, 6);
                dc.DrawEllipse(B(Colors.White, alpha), null, head, 2.2, 2.2);
            }
        }

        void BuildDots(Rect r)
        {
            dotsRect = r;
            double step = Math.Max(4.5, r.Width / 170.0);
            double ds = step * 0.42;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                for (double y = r.Top + step / 2; y < r.Bottom; y += step)
                    for (double x = r.Left + step / 2; x < r.Right; x += step)
                    {
                        double lon = (x - r.Left) / r.Width * 360 - 180;
                        double lat = LatTop - (y - r.Top) / r.Height * (LatTop - LatBottom);
                        if (!IsLand(lon, lat)) continue;
                        ctx.BeginFigure(new Point(x - ds / 2, y - ds / 2), true, true);
                        ctx.PolyLineTo(
                            new[]
                            {
                                new Point(x + ds / 2, y - ds / 2), new Point(x + ds / 2, y + ds / 2),
                                new Point(x - ds / 2, y + ds / 2)
                            },
                            false, false);
                    }
            }
            g.Freeze();
            dots = g;
        }

        public static bool IsLand(double lon, double lat)
        {
            bool land = false;
            foreach (var p in Land)
                if (Inside(p, lon, lat))
                {
                    land = true;
                    break;
                }
            if (!land) return false;
            foreach (var p in Water)
                if (Inside(p, lon, lat)) return false;
            return true;
        }

        static bool Inside(Point[] poly, double x, double y)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].Y > y) != (poly[j].Y > y)
                    && x < (poly[j].X - poly[i].X) * (y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X) c = !c;
            return c;
        }

        static List<Point[]> Build(double[][] data)
        {
            var list = new List<Point[]>();
            foreach (var d in data)
            {
                var pts = new Point[d.Length / 2];
                for (int i = 0; i < pts.Length; i++) pts[i] = new Point(d[i * 2], d[i * 2 + 1]);
                list.Add(pts);
            }
            return list;
        }

        static List<Point> BuildSamples()
        {
            var s = new List<Point>();
            for (double lat = -45; lat <= 68; lat += 3)
                for (double lon = -170; lon <= 178; lon += 3)
                    if (IsLand(lon, lat)) s.Add(new Point(lon, lat));
            return s;
        }

        // rough outlines, (lon, lat) pairs
        static readonly double[][] LandData =
        {
            // North America
            new double[]
            {
                -165, 64, -162, 70, -150, 71, -140, 70, -128, 70, -115, 73, -95, 72, -85, 70, -80, 66, -75, 62, -64, 60,
                -60, 55, -56, 52, -60, 47, -66, 45, -70, 42, -74, 40, -76, 36, -81, 31, -80, 26, -82, 25, -84, 30, -89,
                30, -95, 29, -97, 26, -97, 21, -94, 18, -90, 21, -87, 21, -88, 16, -84, 15, -83, 10, -79, 9, -78, 7,
                -80, 7, -83, 8, -86, 11, -88, 13, -92, 15, -96, 16, -105, 20, -106, 23, -110, 23, -112, 29, -115, 31,
                -117, 33, -121, 35, -124, 40, -124, 46, -125, 49, -130, 54, -134, 58, -140, 60, -147, 61, -153, 59,
                -158, 57, -162, 59, -166, 62
            },
            // Greenland
            new double[]
            {
                -52, 60, -43, 60, -38, 65, -22, 70, -18, 76, -20, 81, -35, 83.5, -60, 82, -72, 78, -66, 76, -58, 75,
                -55, 70, -52, 66
            },
            // Arctic islands
            new double[]
            {
                -90, 72, -80, 73.5, -70, 70.5, -62, 66.5, -65, 62.5, -71, 62.8, -78, 64.5, -86, 67, -88, 70
            },
            new double[] { -90, 76.5, -78, 76, -62, 82, -80, 83, -95, 80 },
            new double[] { -118, 69.5, -100, 68.5, -101, 73, -116, 73 },
            // Caribbean
            new double[] { -85, 21.8, -82, 23.1, -77.5, 22.5, -74.2, 20.2, -77.5, 19.9, -78, 20.7, -82, 22.2 },
            new double[] { -74.4, 19.8, -72.8, 19.9, -69.8, 19.6, -68.4, 18.6, -71.3, 17.8, -74.4, 18.4 },
            // South America
            new double[]
            {
                -80, 9, -75, 11, -71, 12, -63, 10.5, -60, 8, -52, 5, -50, 1, -44, -2, -35, -5, -35, -9, -39, -14, -40,
                -21, -45, -23, -48, -26, -53, -33, -58, -35, -57, -38, -62, -39, -65, -42, -64, -46, -68, -50, -69, -53,
                -72, -54, -75, -50, -74, -44, -73, -37, -71, -30, -71, -24, -70, -18, -76, -14, -78, -9, -81, -5, -80,
                -1, -78, 2, -78, 7
            },
            // Iceland, UK, Ireland
            new double[] { -22.5, 64, -21, 64.8, -24, 65.5, -22.5, 66.4, -16, 66.5, -13.5, 65.2, -15, 64.3, -18, 63.4 },
            new double[]
            {
                -5.7, 50, 1.4, 51.2, 1.7, 52.7, 0, 53.5, -1.6, 55.6, -2, 57.6, -3.2, 58.6, -5, 58.6, -6.2, 56.8, -5, 55,
                -3, 54.6, -4.6, 53.3, -4.5, 52.2, -5.2, 51.7
            },
            new double[] { -6, 52, -6.2, 54.2, -7.5, 55.3, -10, 54.2, -10.2, 51.6 },
            // Europe
            new double[]
            {
                -9, 37, -9, 43, -2, 43.5, -1.5, 46, -4.5, 48, -1, 49.5, 2, 51, 4, 51.5, 5, 53, 8, 54, 8.5, 57, 10.5,
                57.5, 11, 59, 5, 58.5, 5, 62, 10, 64, 14, 67, 18, 70, 25, 71, 30, 70, 40, 67, 42, 63, 40, 48, 38, 46,
                34, 45, 30, 46, 29, 44, 28, 41, 26, 40.5, 24, 38, 22, 36.5, 21, 38, 19.5, 41, 16, 43.5, 13.6, 45.6,
                12.3, 44.5, 14, 42.5, 16, 41.8, 18.5, 40.2, 16.5, 39, 15.7, 38, 15.6, 40, 12.5, 41.8, 10.5, 43.5, 8.5,
                44.3, 7, 43.5, 3, 43.2, 3, 42, 0, 40, 0, 38.5, -2, 36.8, -5.5, 36
            },
            // Asia
            new double[]
            {
                28, 41, 36, 36.5, 35, 33, 34, 31, 34.5, 28, 39, 22, 43, 13, 45, 13, 52, 16.5, 56, 18, 59, 22.5, 56.5,
                24.5, 56, 26.5, 51.5, 24, 50, 26.5, 48, 29.5, 52, 27.5, 56, 27, 58, 25.5, 62, 25, 67, 24.5, 70, 21, 73,
                18, 74.5, 14, 77, 8, 79.5, 10, 80, 15.5, 82.5, 17, 87, 21.5, 90, 22, 92, 21, 94, 18, 94.5, 16, 97.5,
                16.5, 98.5, 13, 99, 10, 100.5, 6.5, 103.5, 1.5, 103, 5, 101.5, 7, 100, 13.5, 102, 12, 105, 8.6, 106.5,
                10.5, 109, 12, 108.5, 15, 106.5, 18, 106.5, 20.5, 108, 21.5, 110, 21, 111, 21.5, 117, 23, 120, 26,
                121.5, 30, 121, 32, 119, 35, 122, 37, 120.5, 38, 118, 39, 121, 41, 124, 40, 126.5, 37.5, 126.5, 34.5,
                129.5, 35.2, 129.5, 38, 128, 40, 129.5, 41, 131, 43, 135, 43.5, 138, 46.5, 140.5, 48.5, 141, 52.5, 137,
                54, 135.5, 54.7, 141, 58.5, 146, 59.3, 152, 59, 155, 59.5, 156, 61.5, 160, 61.5, 163, 60, 165, 62, 172,
                60, 178, 62.5, 180, 65, 180, 69, 170, 70, 160, 69.5, 150, 71, 140, 72.5, 130, 71, 115, 73.5, 105, 77.5,
                95, 76, 85, 75, 78, 72.5, 70, 73, 67, 69, 60, 69.5, 55, 68.5, 45, 68, 42, 67, 40, 67, 42, 63, 40, 48,
                39, 47, 41.5, 41.5, 36, 42, 30, 41.2
            },
            // Japan
            new double[]
            {
                130, 31, 131.5, 31.5, 132, 33.5, 135, 33.5, 137, 34.5, 140, 35, 141, 37.5, 142, 40, 141.4, 41.5, 140,
                41.5, 139.8, 40, 139.5, 38, 136.8, 37.3, 136, 35.6, 133, 35.5, 131, 34.3, 129.8, 33.2
            },
            new double[] { 140, 41.5, 141.5, 42.5, 143.5, 42, 145.5, 43.3, 142, 45.5, 141.6, 45.3, 140, 43 },
            // SE Asia islands
            new double[] { 95.3, 5.5, 98, 4, 104, -1, 106, -5.8, 104.5, -5.8, 101, -2.5, 98.7, 1.7 },
            new double[] { 105.5, -6, 108, -6.5, 114.5, -7.8, 114.4, -8.7, 108, -7.8, 105.3, -6.8 },
            new double[]
            {
                109, 1.5, 110, -1, 111, -3, 114, -3.5, 116.5, -2.8, 118, 1, 119, 5, 117, 7, 115.5, 5, 113.5, 3.5, 111, 2
            },
            new double[] { 119.5, -5.5, 120.5, -2.5, 121, 1, 124.5, 1.4, 121.5, -0.5, 123, -2.5, 121, -4.5 },
            new double[]
            {
                131, -1.2, 135, -3.3, 138, -1.6, 141, -2.6, 145.8, -5.5, 147.5, -8, 150, -10.5, 146, -8.5, 143, -9, 141,
                -9.2, 138, -8.4, 137, -5, 133, -4, 132, -2.5
            },
            new double[]
            {
                120, 18.5, 122.2, 18.5, 122, 16, 121.5, 14, 124, 13, 125.5, 11, 126, 7, 125, 6, 123, 7.5, 121.8, 11,
                120, 14.5
            },
            new double[] { 79.8, 9.6, 81.8, 7.5, 81, 6, 80, 6.2 },
            // Africa + Madagascar
            new double[]
            {
                -17, 21, -17, 14.5, -15, 11, -13, 8, -10.5, 6.5, -7.5, 4.5, -2, 5, 2, 6.3, 5, 6, 6.5, 4.3, 9, 4, 9.7, 2,
                9.3, -1, 11.8, -4.5, 13.3, -8.5, 13.6, -12, 11.8, -16.5, 14.5, -22.5, 15.2, -27, 17, -29.5, 18.4, -34,
                20, -34.8, 25.5, -34, 27.5, -33, 31, -29.5, 32.8, -26, 35.5, -24, 35.3, -21, 39.5, -15.5, 40.5, -10.5,
                39.2, -6.5, 40.2, -2.5, 43, 0, 47.5, 4.5, 51, 10.5, 51.2, 12, 45, 10.5, 43.2, 12, 38.5, 18, 37, 21.5,
                35.5, 23.5, 34, 27, 32.5, 30, 29, 31, 25, 31.8, 20, 31, 19.5, 30.3, 15.5, 31.5, 11, 33.5, 10, 37, 3,
                36.8, -1, 35.5, -5.5, 35.8, -9.5, 32, -10, 29, -13, 27.5, -15, 24
            },
            new double[] { 44, -25, 47, -25.2, 50.5, -15.5, 49.5, -12, 47, -15, 44, -17.5, 43.5, -21 },
            // Australia, Tasmania, New Zealand
            new double[]
            {
                113.5, -22, 114, -26.5, 115, -34, 118, -35, 121.5, -33.8, 124, -33, 129, -31.7, 131.5, -31.5, 134,
                -32.5, 136, -34.8, 138, -35.5, 139.7, -37.3, 141, -38.3, 144, -38.3, 146.3, -39, 148, -37.8, 150, -37.5,
                151.3, -33.8, 153.1, -31, 153.6, -28.2, 153, -25.3, 150.8, -22.5, 149, -20.5, 146.3, -19, 145.3, -15,
                143.5, -14, 142.5, -10.7, 141.5, -13, 141.6, -15.5, 140.5, -17.5, 139, -17, 136, -15, 136.8, -12.3, 133,
                -11.5, 130.5, -12.3, 129.5, -15, 126.5, -14, 124, -16.5, 122.2, -18, 121, -19.6, 117, -20.7
            },
            new double[] { 144.6, -40.7, 148.3, -40.9, 148, -43, 146.8, -43.6, 145.3, -42.2 },
            new double[]
            {
                172.7, -34.4, 174.4, -35.6, 175.9, -37.5, 178.5, -37.7, 177, -39.3, 176, -41.3, 174.8, -41.3, 175,
                -39.5, 173.8, -39.1
            },
            new double[]
            {
                172.7, -40.5, 174.2, -41.6, 173, -43.6, 171.2, -44.5, 169, -46.6, 166.5, -46, 168.4, -44, 170.5, -42.8
            },
        };

        static readonly double[][] WaterData =
        {
            new double[]
            {
                -95, 59, -94, 61, -88, 64, -82, 64.5, -78, 62.5, -77, 60, -79, 56, -79, 52, -82, 52.5, -87, 55.5, -92,
                57
            }, // Hudson Bay
            new double[]
            {
                28, 41.5, 28, 43.5, 30, 45.5, 33.5, 44.5, 36, 45.3, 38, 47, 39.5, 47.2, 41.5, 42, 41.5, 41.3, 36, 41.7,
                32, 41.5
            }, // Black Sea
            new double[] { 47, 45, 50, 46.8, 53, 45, 51, 42, 54, 40, 53.5, 37, 50, 37, 49, 39, 49.5, 40.5, 47.5, 42.5 }, // Caspian
            new double[]
            {
                10.5, 54, 14, 54, 19, 54.5, 21, 56, 21.5, 57.5, 23.5, 57, 24, 59.2, 28, 59.8, 22.5, 60, 21, 61, 21.5,
                63.5, 25, 65.5, 22, 65.8, 17, 62.5, 19, 59.8, 16.5, 57.5, 14.5, 56, 12.5, 56, 10.5, 55
            }, // Baltic
        };
    }
}
