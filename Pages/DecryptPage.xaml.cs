using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;

namespace NightWatch.Pages
{
    /// <summary>Scrambled letters that lock into a silly message. No cryptography involved.</summary>
    public partial class DecryptPage : UserControl
    {
        const int Rows = 6, Cols = 26;
        const double Duration = 4.8;
        const string Glyphs = "ABCDEFGHKLMNPRSTXYZ0123456789#$%&@*+=<>?/{}[]ΣΔΩΨλ";

        static readonly string[] Messages =
        {
            "THE EAGLE HAS LANDED. REPEAT, THE EAGLE HAS LANDED. SOMEBODY FEED THE EAGLE.",
            "OPERATION NIGHTFALL IS A GO. MEET AT DOCK 9 AT 0300. BRING A JACKET.",
            "THE PACKAGE IS SAFE. THE PIZZA, HOWEVER, DID NOT MAKE IT.",
            "MEET AT THE OLD LIGHTHOUSE. COME ALONE. BRING SNACKS.",
            "AGENT VIPER FORGOT THE PASSWORD AGAIN. IT WAS PASSWORD.",
            "TRUST NO ONE. ESPECIALLY THE GUY WHO SAID TRUST NO ONE.",
        };

        readonly Run[] runs = new Run[Rows * Cols];
        readonly bool[] locked = new bool[Rows * Cols];
        readonly double[] lockAt = new double[Rows * Cols];
        readonly char[] plain = new char[Rows * Cols];
        readonly Random rng = new Random();
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        readonly Queue<string> hex = new Queue<string>();
        bool decrypting, done;
        DateTime start;
        long keys, addr = 0x00A40000;
        int tick, lastMsg = -1;

        public DecryptPage()
        {
            InitializeComponent();
            for (int i = 0; i < runs.Length; i++)
            {
                runs[i] = new Run();
                Cipher.Inlines.Add(runs[i]);
                if (i % Cols == Cols - 1 && i < runs.Length - 1) Cipher.Inlines.Add(new LineBreak());
            }
            timer.Tick += (s, e) => Tick();
            Loaded += (s, e) => timer.Start();
            Unloaded += (s, e) => timer.Stop();
            NewPayload();
        }

        string Glyph() => Glyphs[rng.Next(Glyphs.Length)].ToString();

        void Decrypt_Click(object sender, RoutedEventArgs e)
        {
            if (done) NewPayload();
            StartDecrypt();
        }

        void New_Click(object sender, RoutedEventArgs e) => NewPayload();

        void NewPayload()
        {
            if (decrypting) return;
            int m;
            do m = rng.Next(Messages.Length);
            while (m == lastMsg);
            lastMsg = m;

            var lines = new List<string>();
            string cur = "";
            foreach (var w in Messages[m].Split(' '))
            {
                if (cur.Length > 0 && cur.Length + 1 + w.Length > Cols)
                {
                    lines.Add(cur);
                    cur = w;
                }
                else cur = cur.Length == 0 ? w : cur + " " + w;
            }
            lines.Add(cur);

            Array.Clear(plain, 0, plain.Length);
            int top = (Rows - lines.Count) / 2;
            for (int l = 0; l < lines.Count; l++)
                for (int j = 0; j < lines[l].Length; j++)
                    plain[(top + l) * Cols + (Cols - lines[l].Length) / 2 + j] = lines[l][j];

            for (int i = 0; i < runs.Length; i++)
            {
                locked[i] = false;
                runs[i].Text = Glyph();
                runs[i].SetResourceReference(TextElement.ForegroundProperty, "AccentDim");
            }
            done = false;
            keys = 0;
            KeysText.Text = "0";
            Ring.Value = 0;
            Banner.Visibility = Visibility.Collapsed;
            Payload.Header = "ENCRYPTED PAYLOAD";
            Payload.Tag = $"INTERCEPT #{(char)('A' + rng.Next(26))}-{rng.Next(1000, 9999)}";
            DecryptBtn.Content = "DECRYPT";
            Status("AWAITING ORDERS", "TextDim");
        }

        public void StartDecrypt()
        {
            if (decrypting || done) return;
            decrypting = true;
            start = DateTime.Now;
            for (int i = 0; i < lockAt.Length; i++)
                lockAt[i] = 0.4 + (i % Cols / (double)Cols * 0.55 + rng.NextDouble() * 0.45) * (Duration - 0.6);
            DecryptBtn.IsEnabled = NewBtn.IsEnabled = false;
            Status("BREAKING CIPHER...", "Warn");
        }

        void Status(string t, string brush)
        {
            StatusText.Text = t;
            StatusText.SetResourceReference(TextBlock.ForegroundProperty, brush);
        }

        void Tick()
        {
            tick++;
            if (decrypting)
            {
                double el = (DateTime.Now - start).TotalSeconds;
                for (int i = 0; i < runs.Length; i++)
                {
                    if (locked[i]) continue;
                    if (el < lockAt[i])
                    {
                        runs[i].Text = Glyph();
                        continue;
                    }
                    locked[i] = true;
                    bool filler = plain[i] == '\0';
                    runs[i].Text = filler ? "·" : plain[i].ToString();
                    runs[i].SetResourceReference(TextElement.ForegroundProperty, filler ? "Line" : "Accent");
                }
                keys += rng.Next(3_000_000, 9_000_000);
                KeysText.Text = keys.ToString("N0");
                Ring.Value = Math.Min(100, el / Duration * 100);
                SetEntropy(Math.Max(3, 97 - el / Duration * 94));
                if (locked.All(x => x)) Finish();
            }
            else if (!done)
            {
                for (int k = 0; k < 10; k++) runs[rng.Next(runs.Length)].Text = Glyph();
                if (tick % 4 == 0) SetEntropy(96 + rng.NextDouble() * 3);
            }
            if (decrypting || tick % 6 == 0) AddHex();
        }

        void SetEntropy(double v)
        {
            Entropy.Value = v;
            EntropyText.Text = v.ToString("0.0") + "%";
        }

        void Finish()
        {
            decrypting = false;
            done = true;
            Ring.Value = 100;
            Payload.Header = "RECOVERED MESSAGE";
            Banner.Visibility = Visibility.Visible;
            Anim.Flash(Banner);
            Status("PLAINTEXT RECOVERED", "Ok");
            DecryptBtn.Content = "DECRYPT NEXT";
            DecryptBtn.IsEnabled = NewBtn.IsEnabled = true;
        }

        void AddHex()
        {
            var b = new byte[8];
            rng.NextBytes(b);
            hex.Enqueue($"{addr:X8}  {string.Join(" ", b.Select(x => x.ToString("X2")))}");
            addr += 8;
            while (hex.Count > 16) hex.Dequeue();
            HexText.Text = string.Join("\n", hex);
        }
    }
}
