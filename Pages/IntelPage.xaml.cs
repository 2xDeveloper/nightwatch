using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using NightWatch.Controls;

namespace NightWatch.Pages
{
    /// <summary>
    /// Fake "intel profile" screen. It only takes a case NUMBER, which seeds a random generator,
    /// so it can't be pointed at a real person. Surnames are invented, phones use the reserved
    /// 555-01xx range, email uses example.com, and the sites and towns don't exist.
    /// </summary>
    public partial class IntelPage : UserControl
    {
        static readonly string[] First =
        {
            "Juniper", "Atlas", "Marlowe", "Indigo", "Rook", "Saffron", "Dex", "Wren", "Cosmo", "Ember", "Orion",
            "Pixel"
        };

        static readonly string[] Last =
        {
            "Vantablack", "Quillfeather", "Moonwhistle", "Staticwood", "Neonsworth", "Thunderpenny", "Glasswhisper",
            "Nightjarrow", "Copperfog", "Velvetstorm"
        };

        static readonly string[] Alias =
        {
            "paperghost", "static.fox", "midnight_toast", "velvetglitch", "zero.waffles", "neon_heron", "quietriot404",
            "moth.signal"
        };

        static readonly string[] Jobs =
        {
            "Lighthouse keeper", "Freelance magician", "Submarine valet", "Clock repairer", "Night-shift baker",
            "Professional napper", "Kite inspector"
        };

        static readonly string[] Towns =
        {
            "Port Halloway", "Greywater Falls", "New Umbra", "Cinder Bay", "Lantern Hill"
        };

        static readonly string[] Sites = { "Chirpnest", "Pictogrid", "LoopReel", "ForumZero", "Playdeck", "Tunestack" };

        static readonly string[] People =
        {
            "THE COURIER", "AUNT MARGE", "UNKNOWN #4", "THE BAKER", "COUSIN VIC", "MR. FINCH", "THE TWINS", "A PARROT",
            "DR. HOLLOW", "THE NEIGHBOR"
        };

        static readonly string[] Ties =
        {
            "family", "2 calls", "shared van", "ex-bandmate", "chess rival", "same alibi", "owes $20"
        };

        static readonly string[] Happenings =
        {
            "Bought 14 umbrellas. It was not raining.", "Checked into a motel under the name 'Motel'.",
            "Won a pie contest. Nobody saw the pie.",
            "Phone went silent for 6 hours.", "Seen feeding pigeons in a suspicious order.",
            "Rented a van. Returned it cleaner.",
            "Joined a chess club, left through the window.", "Posted a photo of a door. Just a door.",
            "Library card upgraded to gold.",
        };

        static readonly string[] ModuleNames =
        {
            "IDENTITY", "ACCOUNTS", "CONNECTIONS", "MOVEMENTS", "TIMELINE", "RISK MODEL"
        };

        readonly List<(Rectangle Bar, TextBlock State)> modules = new List<(Rectangle, TextBlock)>();
        bool running;

        public IntelPage()
        {
            InitializeComponent();
            for (int i = 0; i < ModuleNames.Length; i++)
            {
                var g = new Grid
                {
                    Margin = new Thickness(i == 0 ? 0 : 5, 0, i == ModuleNames.Length - 1 ? 0 : 5, 0), Height = 30
                };
                var name = UI.Txt(ModuleNames[i], "Mono", 11, "TextDim");
                var state = UI.Txt("IDLE", "Mono", 11, "TextDim");
                state.HorizontalAlignment = HorizontalAlignment.Right;
                var track = new Rectangle { Height = 3, VerticalAlignment = VerticalAlignment.Bottom };
                track.SetResourceReference(Shape.FillProperty, "Line");
                var bar = new Rectangle
                {
                    Height = 3, VerticalAlignment = VerticalAlignment.Bottom, RenderTransform = new ScaleTransform(0, 1)
                };
                bar.SetResourceReference(Shape.FillProperty, "Accent");
                g.Children.Add(name);
                g.Children.Add(state);
                g.Children.Add(track);
                g.Children.Add(bar);
                Modules.Children.Add(g);
                modules.Add((bar, state));
            }
            FaceScan.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(18, 148, TimeSpan.FromSeconds(1.8))
                {
                    AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                });
            // open on a finished-looking file instead of an empty page
            Loaded += (s, e) =>
            {
                if (CaseBox.Text.Length == 0)
                {
                    NewCase();
                    _ = RunProfile();
                }
            };
        }

        void NewCase() => CaseBox.Text = new Random().Next(100000, 999999).ToString();

        // digits only: a name can't be typed or pasted into a profile
        void Case_PreviewTextInput(object sender, TextCompositionEventArgs e) => e.Handled = !e.Text.All(char.IsDigit);

        void Case_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) _ = RunProfile();
        }

        void Run_Click(object sender, RoutedEventArgs e) => _ = RunProfile();

        void Random_Click(object sender, RoutedEventArgs e)
        {
            if (running) return;
            NewCase();
            _ = RunProfile();
        }

        public async Task RunProfile()
        {
            if (running) return;
            string digits = new string(CaseBox.Text.Where(c => c >= '0' && c <= '9').ToArray());
            if (digits.Length == 0)
            {
                NewCase();
                digits = CaseBox.Text;
            }
            CaseBox.Text = digits;
            running = true;
            RunBtn.IsEnabled = RandomBtn.IsEnabled = false;

            var rng = new Random(int.Parse(digits));
            T Pick<T>(T[] a) => a[rng.Next(a.Length)];

            foreach (var m in modules)
            {
                m.Bar.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                m.State.Text = "QUEUED";
                m.State.SetResourceReference(TextBlock.ForegroundProperty, "TextDim");
            }
            Accounts.Children.Clear();
            Events.Children.Clear();
            IdFields.Children.Clear();
            Map.ClearRoute();
            Graph.SetData("", new NodeGraph.Node[0]);
            NameText.Text = "MATCHING...";
            AliasText.Text = "case " + digits;
            AcctPanel.Tag = "SEARCHING";
            GraphPanel.Tag = "SEARCHING";
            TimePanel.Tag = "SEARCHING";
            Risk.BeginAnimation(RingGauge.ValueProperty, null);
            Risk.Value = 0;

            // identity
            await Module(0, 600);
            string first = Pick(First), last = Pick(Last), alias = Pick(Alias);
            NameText.Text = (first + " " + last).ToUpperInvariant();
            AliasText.Text = "aka " + alias;
            Field("AGE", rng.Next(24, 68).ToString());
            Field("WORK", Pick(Jobs));
            Field("BASE", Pick(Towns));
            Field("PHONE", $"(555) 555-01{rng.Next(100):00}");
            Field("EMAIL", first.ToLowerInvariant() + "@example.com");
            Anim.Flash(NameText);

            // accounts
            await Module(1, 500);
            var sites = Sites.OrderBy(_ => rng.Next()).ToArray();
            foreach (var s in sites)
                Account(
                    s, "@" + (rng.Next(3) == 0 ? alias + rng.Next(10, 99) : alias), rng.Next(12, 9800),
                    rng.Next(5) == 0);
            AcctPanel.Tag = sites.Length + " FOUND";

            // connections
            await Module(2, 500);
            var who = People.OrderBy(_ => rng.Next()).Take(rng.Next(7, 10)).ToArray();
            Graph.SetData(
                first.ToUpperInvariant(),
                who.Select((p, i) => new NodeGraph.Node
                {
                    Label = p, Sub = Pick(Ties), Angle = i * Math.PI * 2 / who.Length + rng.NextDouble() * 0.2,
                    Dist = i % 2 == 0 ? 0.95 : 0.66, Speed = 0.03, Flag = i == 2 || i == 5,
                }).ToArray());
            GraphPanel.Tag = who.Length + " LINKS";

            // movements
            await Module(3, 300);
            foreach (var c in TracePage.Cities.OrderBy(_ => rng.Next()).Take(4).ToArray())
            {
                Map.AddHop(c.Lon, c.Lat, c.Name);
                await Task.Delay(330);
            }

            // timeline
            await Module(4, 350);
            int day = 0;
            var evs = Happenings.OrderBy(_ => rng.Next()).Take(6).ToArray();
            for (int i = 0; i < evs.Length; i++)
            {
                day += rng.Next(2, 12);
                Event(day + "d ago", evs[i], i == 0);
                await Task.Delay(90);
            }
            TimePanel.Tag = evs.Length + " EVENTS";

            await Module(5, 400);
            Risk.BeginAnimation(
                RingGauge.ValueProperty,
                new DoubleAnimation(0, rng.Next(35, 99), TimeSpan.FromSeconds(1.1))
                {
                    EasingFunction = new CubicEase()
                });

            RunBtn.IsEnabled = RandomBtn.IsEnabled = true;
            running = false;
        }

        async Task Module(int i, int ms)
        {
            var m = modules[i];
            m.State.Text = "SCANNING";
            m.State.SetResourceReference(TextBlock.ForegroundProperty, "Warn");
            m.Bar.RenderTransform.BeginAnimation(
                ScaleTransform.ScaleXProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)));
            await Task.Delay(ms);
            m.State.Text = "DONE";
            m.State.SetResourceReference(TextBlock.ForegroundProperty, "Ok");
        }

        void Field(string label, string value)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            var l = UI.Txt(label, "Mono", 11, "TextDim");
            l.Width = 54;
            row.Children.Add(l);
            var v = UI.Txt(value, "Mono", 12, "Text");
            v.TextTrimming = TextTrimming.CharacterEllipsis;
            row.Children.Add(v);
            IdFields.Children.Add(row);
            Anim.SlideIn(row, 8, 0.25 + IdFields.Children.Count * 0.07);
        }

        void Account(string site, string handle, int followers, bool dormant)
        {
            var row = new DockPanel
            {
                Margin = new Thickness(0, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center
            };
            var icon = new Border { Width = 30, Height = 30, Margin = new Thickness(0, 0, 10, 0) };
            icon.SetResourceReference(Border.BackgroundProperty, "AccentSoft");
            var letter = UI.Txt(site.Substring(0, 1), "Head", 15, "Accent", FontWeights.Bold);
            letter.HorizontalAlignment = HorizontalAlignment.Center;
            letter.VerticalAlignment = VerticalAlignment.Center;
            icon.Child = letter;
            row.Children.Add(icon);
            var state = UI.Txt(
                dormant ? "DORMANT" : followers.ToString("N0"), "Mono", 11, dormant ? "Warn" : "TextDim");
            state.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(state, Dock.Right);
            row.Children.Add(state);
            var sp = new StackPanel();
            sp.Children.Add(UI.Txt(site, "Head", 13, "Text", FontWeights.SemiBold));
            var h = UI.Txt(handle, "Mono", 11, "TextDim");
            h.TextTrimming = TextTrimming.CharacterEllipsis;
            sp.Children.Add(h);
            row.Children.Add(sp);
            Accounts.Children.Add(row);
            Anim.SlideIn(row, 10, 0.2 + Accounts.Children.Count * 0.07);
        }

        void Event(string when, string what, bool latest)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var line = new Rectangle
            {
                Width = 1, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(4, 6, 0, -6)
            };
            line.SetResourceReference(Shape.FillProperty, "Line");
            g.Children.Add(line);
            var dot = new Ellipse
            {
                Width = 9, Height = 9, HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 3, 0, 0)
            };
            dot.SetResourceReference(Shape.FillProperty, latest ? "Accent" : "Line");
            g.Children.Add(dot);
            var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 11) };
            sp.Children.Add(UI.Txt(when, "Mono", 11, latest ? "Accent" : "TextDim"));
            var t = UI.Txt(what, "Body", 12.5, "Text");
            t.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(t);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            Events.Children.Add(g);
            Anim.SlideIn(g, 10, 0.3);
        }
    }
}
