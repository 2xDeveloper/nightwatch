using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace NightWatch.Controls
{
    /// <summary>Fictional personnel file. Click to peel off the redaction bars.</summary>
    public class DossierCard : Border
    {
        public string SearchKey { get; }
        bool open;
        readonly List<Rectangle> bars = new List<Rectangle>();
        readonly StackPanel barStack = new StackPanel { IsHitTestVisible = false };
        readonly TextBlock bio;
        readonly Border stamp;
        readonly TextBlock stampText;
        readonly ScaleTransform stampScale = new ScaleTransform(1, 1);
        readonly Random rng;

        public DossierCard(string code, string role, string status, string clearance, string location, string lastSeen,
            string summary, string fileId)
        {
            rng = new Random(code.GetHashCode());
            SearchKey = $"{code} {role} {status} {location}".ToUpperInvariant();
            Margin = new Thickness(6);
            Padding = new Thickness(18, 16, 18, 18);
            BorderThickness = new Thickness(1);
            Cursor = Cursors.Hand;
            SetResourceReference(BackgroundProperty, "Panel");
            SetResourceReference(BorderBrushProperty, "Line");
            MouseEnter += (s, e) => SetResourceReference(BorderBrushProperty, "Accent");
            MouseLeave += (s, e) => SetResourceReference(BorderBrushProperty, "Line");
            MouseLeftButtonUp += (s, e) => Toggle();

            var root = new Grid();
            Child = root;
            var stack = new StackPanel();
            root.Children.Add(stack);

            // header row
            var top = new DockPanel();
            var avatar = new Border
            {
                Width = 64, Height = 64, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 14, 0),
                ClipToBounds = true
            };
            avatar.SetResourceReference(BorderBrushProperty, "AccentDim");
            avatar.SetResourceReference(BackgroundProperty, "AccentSoft");
            var sil = new Path
            {
                Data = Geometry.Parse("M24,10 A8,8 0 1 1 23.99,10 Z M8,46 C8,31 40,31 40,46 Z"),
                Stretch = Stretch.Uniform, Margin = new Thickness(11, 10, 11, 0),
                VerticalAlignment = VerticalAlignment.Bottom
            };
            sil.SetResourceReference(Shape.FillProperty, "AccentDim");
            avatar.Child = sil;
            DockPanel.SetDock(avatar, Dock.Left);
            top.Children.Add(avatar);

            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(UI.Txt(code, "Head", 22, "Text", FontWeights.SemiBold));
            names.Children.Add(UI.Txt(role.ToUpperInvariant(), "Mono", 11, "TextDim"));
            string sk = status == "ACTIVE" ? "Ok" : status == "DARK" ? "Warn" : "Danger";
            var pill = new Border
            {
                BorderThickness = new Thickness(1), Padding = new Thickness(8, 1, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 0)
            };
            pill.SetResourceReference(BorderBrushProperty, sk);
            pill.Child = UI.Txt("● " + status, "Mono", 10, sk);
            names.Children.Add(pill);
            top.Children.Add(names);
            stack.Children.Add(top);

            // fields
            var fields = new Grid { Margin = new Thickness(0, 16, 0, 14) };
            fields.ColumnDefinitions.Add(new ColumnDefinition());
            fields.ColumnDefinitions.Add(new ColumnDefinition());
            fields.RowDefinitions.Add(new RowDefinition());
            fields.RowDefinitions.Add(new RowDefinition());
            AddField(fields, 0, 0, "FILE ID", fileId);
            AddField(fields, 0, 1, "CLEARANCE", clearance);
            AddField(fields, 1, 0, "LOCATION", location);
            AddField(fields, 1, 1, "LAST SEEN", lastSeen);
            stack.Children.Add(fields);

            stack.Children.Add(UI.Txt("SUMMARY", "Mono", 10, "TextDim"));
            var bioGrid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            bio = UI.Txt(summary, "Mono", 12, "Text");
            bio.TextWrapping = TextWrapping.Wrap;
            bio.LineHeight = 18;
            bio.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            bio.Opacity = 0; // bars alone would leave letters poking out
            bio.SizeChanged += (s, e) => BuildBars();
            bioGrid.Children.Add(bio);
            bioGrid.Children.Add(barStack);
            stack.Children.Add(bioGrid);

            // stamp
            stampText = UI.Txt("CLASSIFIED", "Head", 15, "Danger", FontWeights.Bold);
            stamp = new Border
            {
                BorderThickness = new Thickness(2), Padding = new Thickness(10, 2, 10, 3),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, -4, 0), IsHitTestVisible = false, Opacity = 0.9,
                RenderTransformOrigin = new Point(0.5, 0.5), Child = stampText
            };
            var tg = new TransformGroup();
            tg.Children.Add(stampScale);
            tg.Children.Add(new RotateTransform(-12));
            stamp.RenderTransform = tg;
            stamp.SetResourceReference(BorderBrushProperty, "Danger");
            root.Children.Add(stamp);
        }

        static void AddField(Grid g, int row, int col, string label, string value)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 8, 8) };
            sp.Children.Add(UI.Txt(label, "Mono", 10, "TextDim"));
            sp.Children.Add(UI.Txt(value, "Mono", 13, "Accent"));
            Grid.SetRow(sp, row);
            Grid.SetColumn(sp, col);
            g.Children.Add(sp);
        }

        void BuildBars()
        {
            barStack.Children.Clear();
            bars.Clear();
            int lines = Math.Max(1, (int)Math.Round(bio.ActualHeight / 18));
            for (int i = 0; i < lines; i++)
            {
                double frac = i == lines - 1 ? 0.35 + rng.NextDouble() * 0.4 : 0.85 + rng.NextDouble() * 0.15;
                var r = new Rectangle
                {
                    Height = 14, Margin = new Thickness(0, 2, 0, 2), HorizontalAlignment = HorizontalAlignment.Left,
                    Width = Math.Max(10, bio.ActualWidth * frac),
                    RenderTransformOrigin = new Point(1, 0.5), RenderTransform = new ScaleTransform(open ? 0 : 1, 1)
                };
                r.SetResourceReference(Shape.FillProperty, "Redact");
                bars.Add(r);
                barStack.Children.Add(r);
            }
        }

        public void Toggle()
        {
            open = !open;
            Anim.Fade(bio, open ? 1 : 0, 0.35);
            for (int i = 0; i < bars.Count; i++)
            {
                var st = (ScaleTransform)bars[i].RenderTransform;
                st.BeginAnimation(
                    ScaleTransform.ScaleXProperty,
                    new DoubleAnimation(open ? 0 : 1, TimeSpan.FromMilliseconds(380))
                    {
                        BeginTime = TimeSpan.FromMilliseconds(i * 90),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
                    });
            }
            stampText.Text = open ? "DECLASSIFIED" : "CLASSIFIED";
            stampText.SetResourceReference(TextBlock.ForegroundProperty, open ? "Ok" : "Danger");
            stamp.SetResourceReference(BorderBrushProperty, open ? "Ok" : "Danger");
            var pop = new DoubleAnimation(1.5, 1, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut }
            };
            stampScale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            stampScale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
        }
    }
}
