using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NightWatch.Pages
{
    /// <summary>
    /// Toy terminal. Commands only print text; nothing is executed.
    /// chaos = true gives the purple/green playing-card version of the same page.
    /// </summary>
    public partial class TerminalPage : UserControl
    {
        readonly bool chaos;
        readonly Random rng = new Random();
        readonly List<string> history = new List<string>();
        int hist = -1;
        bool booted, busy, rainFull;

        static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            ['N'] = new[] { "███╗   ██╗", "████╗  ██║", "██╔██╗ ██║", "██║╚██╗██║", "██║ ╚████║", "╚═╝  ╚═══╝" },
            ['I'] = new[] { "██╗", "██║", "██║", "██║", "██║", "╚═╝" },
            ['G'] = new[] { " ██████╗ ", "██╔════╝ ", "██║  ███╗", "██║   ██║", "╚██████╔╝", " ╚═════╝ " },
            ['H'] = new[] { "██╗  ██╗", "██║  ██║", "███████║", "██╔══██║", "██║  ██║", "╚═╝  ╚═╝" },
            ['T'] = new[] { "████████╗", "╚══██╔══╝", "   ██║   ", "   ██║   ", "   ██║   ", "   ╚═╝   " },
            ['W'] = new[] { "██╗    ██╗", "██║    ██║", "██║ █╗ ██║", "██║███╗██║", "╚███╔███╔╝", " ╚══╝╚══╝ " },
            ['A'] = new[] { " █████╗ ", "██╔══██╗", "███████║", "██╔══██║", "██║  ██║", "╚═╝  ╚═╝" },
            ['C'] = new[] { " ██████╗", "██╔════╝", "██║     ", "██║     ", "╚██████╗", " ╚═════╝" },
        };

        // solid block letters for the chaos banner
        static readonly string[] ChaosArt =
        {
            " ██████╗██╗  ██╗ █████╗  ██████╗ ███████╗",
            "██╔════╝██║  ██║██╔══██╗██╔═══██╗██╔════╝",
            "██║     ███████║███████║██║   ██║███████╗",
            "██║     ██╔══██║██╔══██║██║   ██║╚════██║",
            "╚██████╗██║  ██║██║  ██║╚██████╔╝███████║",
            " ╚═════╝╚═╝  ╚═╝╚═╝  ╚═╝ ╚═════╝ ╚══════╝",
        };

        static readonly string[] Jokes =
        {
            "I told my therapist I feel like a deck of cards. She said she'd deal with me later.",
            "Order is just chaos that hasn't had its coffee yet.",
            "My plan had 52 steps. Then somebody shuffled it.",
            "I put the fun in funhouse. They asked me to put it back.",
            "I don't need a getaway driver. I need a ride home. It's a school night.",
            "They said take a seat. Now they want the seat back.",
        };

        public TerminalPage(bool chaos)
        {
            this.chaos = chaos;
            if (chaos)
            {
                // local palette: everything on this page resolves to these instead of the app accent
                Resources["Accent"] = Hex("#4DFF5C");
                Resources["AccentDim"] = Hex("#554DFF5C");
                Resources["AccentSoft"] = Hex("#1C4DFF5C");
                Resources["Violet"] = Hex("#A24BFF");
                Resources["Panel"] = Hex("#E60C0614");
                Resources["Line"] = Hex("#3A1F5C");
                Resources["TextDim"] = Hex("#9A7BC4");
            }
            InitializeComponent();
            if (chaos)
            {
                Rain.Glyphs = "HAHAHA♠♥♦♣♠♥♦♣?!";
                Rain.AltBrushKey = "Violet";
                Suits.Visibility = Visibility.Visible;
                ChaosHeader.Visibility = Visibility.Visible;
                BigBanner.Text = string.Join("\n", ChaosArt);
                Panel.Header = "CHAOS TERMINAL  //  WILD CARD";
                Panel.Tag = "♠ ♥ ♦ ♣";
            }
            Loaded += async (s, e) =>
            {
                PromptText.Text = Prompt;
                Input.Focus();
                if (booted) return;
                booted = true;
                await Boot();
            };
            MouseLeftButtonUp += (s, e) => Input.Focus();
        }

        static SolidColorBrush Hex(string s) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));

        string Prompt =>
            chaos
                ? "wildcard@chaos ♠ "
                : App.AgentCode.ToLowerInvariant().Replace("-", "").Replace(" ", "") + "@nightwatch:~$ ";

        // ---------- output helpers ----------
        TextBlock Add(string text, string brush = "Text", bool wrap = true)
        {
            var tb = UI.Txt(text, "Mono", 14, brush);
            tb.TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            Output.Children.Add(tb);
            while (Output.Children.Count > 400) Output.Children.RemoveAt(0);
            Scroller.ScrollToEnd();
            return tb;
        }

        async Task Type(string text, string brush = "Text", int step = 3)
        {
            var tb = Add("", brush);
            for (int i = step; i < text.Length; i += step)
            {
                tb.Text = text.Substring(0, i) + "█";
                await Task.Delay(12);
            }
            tb.Text = text;
            Scroller.ScrollToEnd();
        }

        async Task Bar(string label, int ms, string brush = "Accent")
        {
            var tb = Add("", brush, false);
            for (int p = 0; p < 100; p += rng.Next(4, 11))
            {
                tb.Text = $"{label,-36} [{new string('■', p / 5)}{new string('·', 20 - p / 5)}] {p,3}%";
                await Task.Delay(ms / 14);
            }
            tb.Text = $"{label,-36} [{new string('■', 20)}] 100%";
        }

        async Task Boot()
        {
            busy = true;
            if (chaos)
            {
                await Type("shuffling deck ................ 52 cards, 53 if you count me", "TextDim");
                await Type("hiding the rulebook ........... done", "TextDim");
                await Type("painting the smile on ......... done", "Accent");
                Add("");
                await Type("Pick a card. Any card. Type 'help' if you're boring.", "Text", 2);
            }
            else
            {
                for (int r = 0; r < 6; r++)
                {
                    Add(string.Concat("NIGHTWATCH".Select(ch => Font[ch][r])), "Accent", false);
                    await Task.Delay(40);
                }
                Add("");
                await Type(
                    "NIGHTWATCH SECURE SHELL v7.3.1  //  NODE NW-07  //  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                    "TextDim");
                await Type("[ OK ] quantum entropy pool ............. seeded", "Ok");
                await Type("[ OK ] satellite uplink KH-ECHO ......... locked", "Ok");
                await Type("[ OK ] relay mesh (2,481 nodes) ......... synced", "Ok");
                await Type("[WARN] coffee machine, floor 4 .......... offline", "Warn");
                Add("");
                await Type("Welcome back, Agent " + App.AgentCode + ". Type 'help' to see commands.", "Text", 2);
            }
            Add("");
            busy = false;
        }

        // ---------- input ----------
        async void Input_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up || e.Key == Key.Down)
            {
                e.Handled = true;
                if (history.Count == 0) return;
                if (e.Key == Key.Up) hist = hist < 0 ? history.Count - 1 : Math.Max(0, hist - 1);
                else if (hist >= 0) hist = hist + 1 >= history.Count ? -1 : hist + 1;
                Input.Text = hist < 0 ? "" : history[hist];
                Input.CaretIndex = Input.Text.Length;
                return;
            }
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            if (busy) return;
            string cmd = Input.Text.Trim();
            Input.Text = "";
            await Submit(cmd);
        }

        async void Deal_Click(object sender, RoutedEventArgs e)
        {
            await Submit("deal");
            Input.Focus();
        }

        async Task Submit(string cmd)
        {
            if (busy) return;
            Add(Prompt + cmd, "TextDim");
            if (cmd.Length == 0) return;
            history.Add(cmd);
            hist = -1;
            busy = true;
            try
            {
                var parts = cmd.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                bool known = (chaos && await RunChaos(parts))
                    || await RunShared(parts)
                    || (!chaos && await RunSecure(parts));
                if (!known)
                    Add(
                        chaos
                            ? $"'{parts[0]}' isn't in the deck. try 'help'"
                            : $"command not found: {parts[0]}. try 'help'",
                        "Danger");
                if (parts[0] != "clear") Add("");
            }
            finally
            {
                busy = false;
            }
        }

        async Task<bool> RunShared(string[] p)
        {
            switch (p[0])
            {
                case "clear":
                    Output.Children.Clear();
                    return true;
                case "date":
                    Add(DateTime.Now.ToString("dddd, MMMM d yyyy  HH:mm:ss"));
                    return true;
                case "matrix":
                case "rain":
                    rainFull = !rainFull;
                    Anim.Fade(Rain, rainFull ? 0.9 : 0.22, 0.6);
                    Add(rainFull ? "rain: full" : "rain: dimmed", "Accent");
                    return true;
                case "dashboard":
                case "trace":
                case "intel":
                case "decrypt":
                case "dossiers":
                case "settings":
                case "chaos":
                case "terminal":
                    if (chaos && p[0] == "chaos") return false;
                    Add("opening " + p[0] + " ...", "Accent");
                    await Task.Delay(300);
                    Nav.Go(p[0]);
                    return true;
                case "exit":
                    Add(chaos ? "the exit is painted on the wall." : "there is no exit. only more terminals.", "Warn");
                    return true;
            }
            return false;
        }

        async Task<bool> RunSecure(string[] p)
        {
            switch (p[0])
            {
                case "help":
                    foreach (var l in new[]
                    {
                        "whoami        who you are, allegedly",
                        "status        system status report",
                        "scan          sweep all sectors",
                        "hack          do the movie thing",
                        "matrix        toggle the digital rain",
                        "theme <name>  " + string.Join(" | ", App.Themes.Select(t => t.Name.ToLowerInvariant())),
                        "trace, intel, decrypt, dossiers, chaos   open that page",
                        "date, clear, exit",
                    }) Add("  " + l);
                    return true;
                case "whoami":
                    Add($"agent {App.AgentCode}  //  clearance OMEGA  //  favorite snack: [REDACTED]");
                    return true;
                case "sudo":
                    Add("nice try.", "Warn");
                    return true;
                case "status":
                    foreach (var n in new[]
                    {
                        "QUANTUM CORE", "MEMORY LATTICE", "UPLINK KH-ECHO", "RELAY MESH", "CRYPTO ENGINE"
                    })
                    {
                        int v = rng.Next(40, 100);
                        Add(
                            $"  {n,-18} [{new string('■', v / 5)}{new string('·', 20 - v / 5)}] {v,3}%", "Accent",
                            false);
                        await Task.Delay(90);
                    }
                    Add("  COFFEE             [····················]   0%   CRITICAL", "Danger", false);
                    return true;
                case "scan":
                    for (int i = 1; i <= 5; i++) await Bar($"  sweeping sector {i}", 420);
                    Add("  5 of 5 sectors clear. suspiciously quiet.", "Ok");
                    return true;
                case "hack":
                    await Bar("  bypassing the mainframe", 700);
                    await Bar("  bouncing off seven satellites", 600);
                    await Bar("  typing really fast", 500);
                    await Type("  ENHANCE.", "Warn", 1);
                    await Type("  ENHANCE AGAIN.", "Warn", 1);
                    Add("  >>> I'M IN. <<<", "Ok");
                    Add("  (into nothing. this is a movie prop.)", "TextDim");
                    return true;
                case "theme":
                    var pick = p.Length > 1
                        ? App.Themes.FirstOrDefault(t => t.Name.Equals(p[1], StringComparison.OrdinalIgnoreCase))
                        : default;
                    if (pick.Name == null)
                    {
                        Add("themes: " + string.Join(", ", App.Themes.Select(t => t.Name.ToLowerInvariant())), "Warn");
                        return true;
                    }
                    App.SetAccent(pick.Color);
                    Add("accent set to " + pick.Name.ToLowerInvariant(), "Accent");
                    return true;
            }
            return false;
        }

        async Task<bool> RunChaos(string[] p)
        {
            switch (p[0])
            {
                case "help":
                    foreach (var l in new[]
                    {
                        "deal      five cards, no refunds",
                        "joke      it's funnier if you don't ask",
                        "laugh     go on, let it out",
                        "flip      heads I win, tails you lose",
                        "chaos     shake the room",
                        "rain      more HA HA HA",
                        "whoami, date, clear, exit",
                    }) Add("  " + l);
                    return true;
                case "whoami":
                    Add("just somebody who read the rules and found them hilarious.", "Violet");
                    return true;
                case "deal":
                    Deal();
                    return true;
                case "joke":
                    await Type(Jokes[rng.Next(Jokes.Length)], "Violet", 2);
                    return true;
                case "flip":
                    Add(rng.Next(2) == 0 ? "heads. I win." : "tails. you lose.", "Accent");
                    return true;
                case "laugh":
                    for (int i = 1; i <= 7; i++)
                    {
                        Add(
                            new string(' ', i * 3) + string.Concat(Enumerable.Repeat("HA ", i + 1)),
                            i % 2 == 0 ? "Violet" : "Accent", false);
                        await Task.Delay(80);
                    }
                    return true;
                case "chaos":
                    Anim.Fade(Rain, 0.95, 0.15);
                    for (int i = 0; i < 28; i++)
                    {
                        double k = 1 - i / 28.0;
                        Shake.X = rng.Next(-12, 13) * k;
                        Shake.Y = rng.Next(-8, 9) * k;
                        if (i % 4 == 0)
                            Add(new string(' ', rng.Next(0, 50)) + "HA HA HA", i % 8 == 0 ? "Violet" : "Accent", false);
                        await Task.Delay(35);
                    }
                    Shake.X = Shake.Y = 0;
                    Anim.Fade(Rain, rainFull ? 0.9 : 0.22, 1.2);
                    Add("ahh. much better.", "Text");
                    return true;
            }
            return false;
        }

        // real card shapes instead of text art, so they stay crisp
        void Deal()
        {
            string[] ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
            string[] suits = { "♠", "♥", "♦", "♣" };
            var hand = Enumerable.Range(0, 52).OrderBy(_ => rng.Next()).Take(5).ToArray();
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 10, 0, 6) };
            for (int i = 0; i < 5; i++)
            {
                bool wild = i == 4;
                string rank = wild ? "?" : ranks[hand[i] % 13], suit = wild ? "HA" : suits[hand[i] / 13];
                bool green = wild || hand[i] / 13 == 1 || hand[i] / 13 == 2;
                string ink = green ? "Accent" : "Violet";
                var g = new Grid();
                var tl = UI.Txt(rank, "Head", 18, ink, FontWeights.Bold);
                tl.Margin = new Thickness(8, 4, 0, 0);
                var br = UI.Txt(rank, "Head", 18, ink, FontWeights.Bold);
                br.HorizontalAlignment = HorizontalAlignment.Right;
                br.VerticalAlignment = VerticalAlignment.Bottom;
                br.Margin = new Thickness(0, 0, 8, 4);
                br.RenderTransformOrigin = new Point(0.5, 0.5);
                br.RenderTransform = new RotateTransform(180);
                var mid = UI.Txt(suit, "Body", wild ? 26 : 40, ink, FontWeights.Bold);
                mid.HorizontalAlignment = HorizontalAlignment.Center;
                mid.VerticalAlignment = VerticalAlignment.Center;
                g.Children.Add(tl);
                g.Children.Add(br);
                g.Children.Add(mid);
                var card = new Border
                {
                    Width = 82, Height = 116, CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(1.5),
                    Background = Hex("#160B24"), Child = g
                };
                card.SetResourceReference(Border.BorderBrushProperty, ink);
                var holder = new Grid { Margin = new Thickness(0, 0, 12, 0) };
                holder.Children.Add(card);
                row.Children.Add(holder);
                Anim.SlideIn(holder, 40 + i * 25, 0.3 + i * 0.12);
            }
            Output.Children.Add(row);
            Add("the last one's always wild.", "TextDim");
            row.Loaded += (s, e) => Scroller.ScrollToEnd();
        }

        /// <summary>Runs every command once (used by the --shot flow check).</summary>
        public async Task RunAll()
        {
            while (busy || !booted) await Task.Delay(50);
            foreach (var c in (chaos
                ? "help whoami deal joke flip laugh chaos rain rain date exit nope clear deal"
                : "help whoami sudo status scan hack matrix matrix date exit nope theme clear status").Split(' '))
                await Submit(c);
        }

        public async Task Demo()
        {
            while (busy || !booted) await Task.Delay(50);
            await Submit(chaos ? "deal" : "status");
            await Submit(chaos ? "joke" : "help");
        }
    }
}
