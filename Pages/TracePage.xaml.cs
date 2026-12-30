using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace NightWatch.Pages
{
    /// <summary>
    /// Hollywood "trace the call" animation. Cities are picked at random; there is no input and no lookup.
    /// </summary>
    public partial class TracePage : UserControl
    {
        public static readonly (string Name, double Lon, double Lat)[] Cities =
        {
            ("REYKJAVIK", -21.9, 64.1), ("LONDON", -0.1, 51.5), ("BERLIN", 13.4, 52.5), ("MOSCOW", 37.6, 55.7),
            ("CAIRO", 31.2, 30.0),
            ("DUBAI", 55.3, 25.2), ("MUMBAI", 72.8, 19.0), ("SINGAPORE", 103.8, 1.3), ("HONG KONG", 114.2, 22.3),
            ("SEOUL", 127.0, 37.5),
            ("TOKYO", 139.7, 35.7), ("SYDNEY", 151.2, -33.9), ("CAPE TOWN", 18.4, -33.9), ("LAGOS", 3.4, 6.5),
            ("SAO PAULO", -46.6, -23.5),
            ("BUENOS AIRES", -58.4, -34.6), ("MEXICO CITY", -99.1, 19.4), ("LOS ANGELES", -118.2, 34.0),
            ("NEW YORK", -74.0, 40.7),
            ("ANCHORAGE", -149.9, 61.2), ("NAIROBI", 36.8, -1.3),
        };

        readonly Random rng = new Random();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(31) };
        DateTime started;
        double lon, lat;
        bool running;

        public TracePage()
        {
            InitializeComponent();
            timer.Tick += (s, e) =>
            {
                TimerText.Text = (DateTime.Now - started).ToString(@"mm\:ss\.ff");
                ShowCoords(lat + rng.NextDouble() * 6 - 3, lon + rng.NextDouble() * 6 - 3);
            };
        }

        void ShowCoords(double la, double lo) =>
            CoordText.Text = $"LAT {la:+00.0000;-00.0000}   LON {lo:+000.0000;-000.0000}";

        void Start_Click(object sender, RoutedEventArgs e) => _ = StartTrace();

        public async Task StartTrace()
        {
            if (running) return;
            running = true;
            StartBtn.IsEnabled = false;
            Result.Visibility = Visibility.Collapsed;
            Hops.Children.Clear();
            Map.ClearRoute();
            Prog.BeginAnimation(RangeBase.ValueProperty, null);
            Prog.Value = 0;
            Status("TRIANGULATING...", "Warn");

            var route = Cities.OrderBy(_ => rng.Next()).Take(rng.Next(6, 9)).ToList();
            started = DateTime.Now;
            timer.Start();
            for (int i = 0; i < route.Count; i++)
            {
                var c = route[i];
                lon = c.Lon;
                lat = c.Lat;
                var state = AddRow(i + 1, c.Name);
                Map.AddHop(c.Lon, c.Lat, c.Name);
                Prog.BeginAnimation(
                    RangeBase.ValueProperty,
                    new DoubleAnimation((i + 1) * 100.0 / route.Count, TimeSpan.FromMilliseconds(800)));
                await Task.Delay(1000 + rng.Next(500));
                bool last = i == route.Count - 1;
                state.BeginAnimation(OpacityProperty, null);
                state.Text = last ? "LOCKED" : $"{rng.Next(18, 240)} ms";
                state.SetResourceReference(TextBlock.ForegroundProperty, last ? "Danger" : "TextDim");
            }
            timer.Stop();
            ShowCoords(lat, lon);
            Map.SetTarget(lon, lat);
            Status("SIGNAL LOCATED", "Danger");
            ResultCity.Text = route[route.Count - 1].Name;
            ResultCoords.Text = $"{lat:0.0000}, {lon:0.0000}";
            ResultConf.Text = $"CONFIDENCE {rng.Next(960, 999) / 10.0:0.0}%";
            Result.Visibility = Visibility.Visible;
            Anim.Flash(Result);
            _ = Dispatcher.BeginInvoke(new Action(() => HopScroll.ScrollToEnd()), DispatcherPriority.Background);
            StartBtn.Content = "RUN AGAIN";
            StartBtn.IsEnabled = true;
            running = false;
        }

        void Status(string text, string brush)
        {
            StatusText.Text = text;
            StatusText.SetResourceReference(TextBlock.ForegroundProperty, brush);
        }

        TextBlock AddRow(int n, string city)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 8, 9) };
            var idx = UI.Txt(n.ToString("00"), "Mono", 11, "TextDim");
            idx.Width = 28;
            idx.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(idx);
            var state = UI.Txt("ROUTING", "Mono", 11, "Warn");
            state.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(state, Dock.Right);
            Anim.Blink(state, 0.25);
            row.Children.Add(state);
            var sp = new StackPanel();
            sp.Children.Add(UI.Txt(city, "Head", 14, "Text", FontWeights.SemiBold));
            sp.Children.Add(UI.Txt($"NODE NW-{rng.Next(0x1000, 0xFFFF):X4}", "Mono", 10, "TextDim"));
            row.Children.Add(sp);
            Hops.Children.Add(row);
            Anim.SlideIn(row, 10, 0.25);
            HopScroll.ScrollToEnd();
            return state;
        }
    }
}
