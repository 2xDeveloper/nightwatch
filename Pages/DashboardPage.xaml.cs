using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using NightWatch.Controls;

namespace NightWatch.Pages
{
    public partial class DashboardPage : UserControl
    {
        readonly Random rng = new Random();
        readonly DispatcherTimer fast = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        readonly DispatcherTimer feed = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1300) };
        readonly StatTile ops, nodes, intercepts, assets;
        readonly Queue<string> hex = new Queue<string>();
        readonly Queue<(string Tag, string Key, string Msg)> bag = new Queue<(string, string, string)>();
        long interceptCount = 18392, hexAddr = 0x7FF3A000;
        int nodeCount = 2481, tick;
        double thru = 842.6;

        static readonly (string Tag, string Key, string Msg)[] Events =
        {
            ("INTEL", "Accent", "Encrypted burst intercepted over North Atlantic — 4.2 KB"),
            ("ASSET", "Ok", "VIPER checked in from the Prague safehouse"),
            ("RELAY", "Accent", "Relay ORACLE-3 rotated its session keys"),
            ("ALERT", "Danger", "Unscheduled satellite pass detected — sector 7G"),
            ("SATCOM", "Accent", "KH-ECHO repositioned over the Pacific"),
            ("ASSET", "Warn", "GHOST went dark — last ping Lisbon"),
            ("INTEL", "Accent", "Pattern match on intercept #A-7731 (87%)"),
            ("SYSTEM", "TextDim", "Quantum entropy pool reseeded"),
            ("ALERT", "Warn", "Coffee machine on floor 4 is offline"),
            ("ASSET", "Ok", "NOMAD made the Marrakesh drop"),
            ("RELAY", "Accent", "Node NW-{hex} joined the mesh"),
            ("INTEL", "Accent", "Decryptor queue cleared — 12 payloads"),
            ("SYSTEM", "TextDim", "Session audit complete — 0 anomalies"),
            ("ALERT", "Danger", "Signal spike near the Reykjavik relay"),
            ("ASSET", "Ok", "SPARROW uploaded 214 rooftop photos"),
        };

        public DashboardPage()
        {
            InitializeComponent();
            ops = new StatTile("ACTIVE OPERATIONS", "14", "+2 SINCE 06:00");
            nodes = new StatTile("NODES ONLINE", "2,481", "MESH HEALTH 99.4%");
            intercepts = new StatTile("INTERCEPTS TODAY", "18,392", "▲ 12% VS AVERAGE");
            assets = new StatTile("ASSETS IN FIELD", "37", "3 GONE DARK", "Accent");
            Tiles.Children.Add(ops);
            Tiles.Children.Add(nodes);
            Tiles.Children.Add(intercepts);
            Tiles.Children.Add(assets);

            for (int i = 0; i < 9; i++) AddFeed(false);
            for (int i = 0; i < 12; i++) AddHex();

            fast.Tick += (s, e) => FastTick();
            feed.Tick += (s, e) => AddFeed(true);
            Loaded += (s, e) =>
            {
                fast.Start();
                feed.Start();
                Anim.Blink(AlertDot, 0.7);
            };
            Unloaded += (s, e) =>
            {
                fast.Stop();
                feed.Stop();
            };
        }

        void FastTick()
        {
            tick++;
            interceptCount += rng.Next(0, 5);
            intercepts.SetText(interceptCount.ToString("N0"));

            if (tick % 10 == 0)
            {
                nodeCount = Math.Max(2400, Math.Min(2560, nodeCount + rng.Next(-6, 8)));
                nodes.SetText(nodeCount.ToString("N0"));
                nodes.Nudge();
                intercepts.Nudge();
                ops.Nudge();
                assets.Nudge();
            }

            thru = Math.Max(400, Math.Min(1200, thru + rng.NextDouble() * 60 - 30));
            ThruText.Text = thru.ToString("0.0");
            Bars.Push(thru / 1200 + rng.NextDouble() * 0.15 - 0.07);

            if (tick % 16 == 0)
            {
                Ease(GCore, rng.Next(45, 92));
                Ease(GMem, rng.Next(30, 75));
                Ease(GCrypto, rng.Next(60, 99));
            }
            AddHex();
        }

        static void Ease(RingGauge g, double to) =>
            g.BeginAnimation(
                RingGauge.ValueProperty,
                new DoubleAnimation(to, TimeSpan.FromSeconds(1.4)) { EasingFunction = new CubicEase() });

        void AddHex()
        {
            var bytes = new byte[8];
            rng.NextBytes(bytes);
            var sb = new StringBuilder();
            sb.Append(hexAddr.ToString("X8")).Append("  ");
            foreach (var b in bytes) sb.Append(b.ToString("X2")).Append(' ');
            sb.Append(' ');
            foreach (var b in bytes) sb.Append(b >= 33 && b < 127 ? (char)b : '.');
            hexAddr += 8;
            hex.Enqueue(sb.ToString());
            while (hex.Count > 12) hex.Dequeue();
            HexText.Text = string.Join("\n", hex);
        }

        void AddFeed(bool animate)
        {
            // deal from a shuffled bag so lines do not repeat back to back
            if (bag.Count == 0)
                foreach (var x in Events.OrderBy(_ => rng.Next())) bag.Enqueue(x);
            var ev = bag.Dequeue();
            string msg = ev.Msg.Replace("{hex}", rng.Next(0x1000, 0xFFFF).ToString("X4"));
            var row = new Grid { Margin = new Thickness(0, 0, 0, 9) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var time = UI.Txt(DateTime.Now.ToString("HH:mm:ss"), "Mono", 11, "TextDim");
            row.Children.Add(time);
            var tag = new Border
            {
                BorderThickness = new Thickness(1), Padding = new Thickness(4, 0, 4, 1),
                Margin = new Thickness(8, 0, 6, 0), HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            tag.SetResourceReference(Border.BorderBrushProperty, ev.Key);
            tag.Child = UI.Txt(ev.Tag, "Mono", 9, ev.Key);
            Grid.SetColumn(tag, 1);
            row.Children.Add(tag);
            var text = UI.Txt(msg, "Body", 12, "Text");
            text.TextWrapping = TextWrapping.Wrap;
            Grid.SetColumn(text, 2);
            row.Children.Add(text);
            Feed.Children.Insert(0, row);
            while (Feed.Children.Count > 16) Feed.Children.RemoveAt(Feed.Children.Count - 1);
            if (animate) Anim.SlideIn(row, -10, 0.3);
        }
    }
}
