using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using NightWatch.Pages;

namespace NightWatch
{
    public partial class MainWindow : Window
    {
        readonly Dictionary<string, UserControl> pages = new Dictionary<string, UserControl>();
        readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        readonly Random rng = new Random();
        DateTime sessionStart;
        bool authing;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            StateChanged += (s, e) => Root.Margin = WindowState == WindowState.Maximized
                ? new Thickness(7)
                : new Thickness(0);
            Nav.Requested += Navigate;
            PlaceForCapture();
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            Anim.Spin(RingA, 16);
            Anim.Spin(RingB, 9, true);
            Anim.Spin(AvatarRing, 12);
            Anim.Blink(LinkDot, 0.9);
            clock.Tick += (s, a) => Tick();
            clock.Start();
            Tick();
            StartTicker();
            StartScanBand();
            AgentBox.Focus();
            AgentBox.CaretIndex = AgentBox.Text.Length;
            CaptureIfAsked();
        }

        void Tick()
        {
            ClockText.Text = DateTime.Now.ToString("HH:mm:ss") + "   //   " + DateTime.UtcNow.ToString("HH:mm") + "Z";
            if (sessionStart != default)
                SessionText.Text = "SESSION " + (DateTime.Now - sessionStart).ToString(@"hh\:mm\:ss");
            double integ = 99.2 + rng.NextDouble() * 0.7;
            IntegrityText.Text = integ.ToString("0.0") + "%";
        }

        void StartTicker()
        {
            TickerText.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double w = TickerText.DesiredSize.Width;
            double from = Math.Max(TickerCanvas.ActualWidth, 900);
            TickerText.BeginAnimation(
                Canvas.LeftProperty,
                new DoubleAnimation(from, -w, TimeSpan.FromSeconds((from + w) / 60))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                });
        }

        void StartScanBand()
        {
            ScanBandT.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(-200, Math.Max(ActualHeight, 900), TimeSpan.FromSeconds(7))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                });
        }

        // ---------- login ----------
        void Login_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) _ = Authenticate();
        }

        void Authenticate_Click(object sender, RoutedEventArgs e) => _ = Authenticate();

        async Task Authenticate()
        {
            if (authing) return;
            authing = true;
            AuthBtn.IsEnabled = false;
            string agent = string.IsNullOrWhiteSpace(AgentBox.Text)
                ? "GHOST-7"
                : AgentBox.Text.Trim().ToUpperInvariant();
            AuthLog.Text = "";
            AuthPanel.Visibility = Visibility.Visible;
            string[] steps =
            {
                "› resolving agent profile " + agent,
                "› verifying biometric hash .......... OK",
                "› handshake with relay NW-07 ......... OK",
                "› negotiating AES-4096 session ....... OK",
                "› loading clearance level OMEGA ...... OK",
            };
            for (int i = 0; i < steps.Length; i++)
            {
                AuthLog.Text += (i > 0 ? "\n" : "") + steps[i];
                AuthProgress.BeginAnimation(
                    RangeBase.ValueProperty,
                    new DoubleAnimation((i + 1) * 100.0 / steps.Length, TimeSpan.FromMilliseconds(250)));
                await Task.Delay(320 + rng.Next(260));
            }
            await Task.Delay(200);
            SetAgent(agent);
            await ShowGranted();
            EnterConsole("dashboard");
        }

        async Task ShowGranted()
        {
            LoginCard.Visibility = Visibility.Hidden;
            GrantedSub.Text = "WELCOME BACK, AGENT " + App.AgentCode;
            GrantedLayer.Visibility = Visibility.Visible;
            var end = DateTime.Now.AddMilliseconds(1000);
            while (DateTime.Now < end)
            {
                GlitchR.X = rng.Next(-9, 10);
                GlitchR.Y = rng.Next(-2, 3);
                GlitchC.X = rng.Next(-9, 10);
                GlitchC.Y = rng.Next(-2, 3);
                GrantedMain.Opacity = rng.NextDouble() < 0.15 ? 0.3 : 1;
                await Task.Delay(45);
            }
            GlitchR.X = -2;
            GlitchR.Y = 0;
            GlitchC.X = 2;
            GlitchC.Y = 0;
            GrantedMain.Opacity = 1;
            await Task.Delay(650);
        }

        void EnterConsole(string page)
        {
            sessionStart = DateTime.Now;
            Anim.Fade(LoginLayer, 0, 0.45, () => LoginLayer.Visibility = Visibility.Collapsed);
            Navigate(page);
        }

        // ---------- navigation ----------
        void Nav_Click(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.CommandParameter is string key) Navigate(key);
        }

        public void Navigate(string key)
        {
            if (!pages.TryGetValue(key, out var page))
            {
                page = key switch
                {
                    "terminal" => new TerminalPage(false),
                    "chaos" => new TerminalPage(true),
                    "trace" => new TracePage(),
                    "intel" => new IntelPage(),
                    "decrypt" => new DecryptPage(),
                    "dossiers" => new DossierPage(),
                    "settings" => new SettingsPage(),
                    _ => (UserControl)new DashboardPage(),
                };
                pages[key] = page;
            }
            PageHost.Content = page;
            RadioButton nav = key switch
            {
                "terminal" => NavTerminal,
                "chaos" => NavChaos,
                "trace" => NavTrace,
                "intel" => NavIntel,
                "decrypt" => NavDecrypt,
                "dossiers" => NavDossiers,
                "settings" => NavSettings,
                _ => NavDashboard,
            };
            nav.IsChecked = true;
            Anim.SlideIn(page);
        }

        // ---------- called from Settings ----------
        public void SetAgent(string code)
        {
            App.AgentCode = code;
            AgentName.Text = "AGENT " + code;
        }

        public void SetScanlines(bool on) => ScanLines.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        public void SetScanBand(bool on) => ScanBand.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        public void SetGrid(bool on) => GridBg.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

        // ---------- window buttons ----------
        void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        void Max_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

        void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
