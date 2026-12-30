using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NightWatch.Pages;

namespace NightWatch
{
    /// <summary>
    /// "NightWatch.exe --shot page file.png" draws one page off-screen, saves a picture of it and exits.
    /// The page name "flow" runs a check of the whole app instead: sign in, open every page, run the terminal
    /// commands and change the accent color.
    /// </summary>
    public partial class MainWindow
    {
        void PlaceForCapture()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--shot") < 0) return;
            ShowActivated = false;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = -4000;
            Top = 0;
            Root.IsHitTestVisible = false;
        }

        void CaptureIfAsked()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--shot");
            if (i < 0 || i + 2 >= args.Length) return;
            _ = Shot(args[i + 1], args[i + 2]).ContinueWith(
                t =>
                {
                    File.WriteAllText(args[i + 2] + ".error.txt", t.Exception.ToString());
                    Environment.Exit(1);
                },
                TaskContinuationOptions.OnlyOnFaulted);
        }

        async Task Shot(string page, string file)
        {
            int wait = 3000;
            if (page == "login") wait = 1500;
            else if (page == "flow")
            {
                AgentBox.Text = "raven-1";
                await Authenticate();
                foreach (var p in new[] { "trace", "intel", "decrypt", "dossiers", "settings", "terminal", "chaos" })
                {
                    Navigate(p);
                    await Task.Delay(300);
                }
                Navigate("terminal");
                await ((TerminalPage)pages["terminal"]).RunAll();
                Navigate("chaos");
                await ((TerminalPage)pages["chaos"]).RunAll();
                App.SetAccent(App.Themes[1].Color);
                Navigate("trace");
                await ((TracePage)pages["trace"]).StartTrace();
                Navigate("dashboard");
                wait = 2500;
            }
            else if (page == "granted")
            {
                SetAgent("GHOST-7");
                LoginCard.Visibility = Visibility.Hidden;
                GrantedSub.Text = "WELCOME BACK, AGENT GHOST-7";
                GrantedLayer.Visibility = Visibility.Visible;
                GlitchR.X = -3;
                GlitchC.X = 3;
                wait = 800;
            }
            else
            {
                SetAgent("GHOST-7");
                LoginLayer.Visibility = Visibility.Collapsed;
                sessionStart = DateTime.Now.AddMinutes(-12).AddSeconds(-41);
                Navigate(page);
                await Task.Delay(400);
                switch (pages[page])
                {
                    case TracePage tp:
                        _ = tp.StartTrace();
                        wait = 13500;
                        break;
                    case DecryptPage dp:
                        dp.StartDecrypt();
                        wait = 3200;
                        break;
                    case IntelPage ip:
                        _ = ip.RunProfile();
                        wait = 7000;
                        break;
                    case DossierPage dsp:
                        dsp.OpenFirst();
                        wait = 2000;
                        break;
                    case TerminalPage tm:
                        wait = 6500;
                        _ = tm.Demo();
                        break;
                }
            }
            await Task.Delay(wait);
            var rtb = new RenderTargetBitmap(
                (int)Root.ActualWidth, (int)Root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(Root);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(file)) enc.Save(fs);
            Application.Current.Shutdown();
        }
    }
}
