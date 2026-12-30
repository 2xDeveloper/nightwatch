using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace NightWatch
{
    /// <summary>Lets any page ask the main window to switch pages.</summary>
    public static class Nav
    {
        public static event Action<string> Requested;
        public static void Go(string key) => Requested?.Invoke(key);
    }

    public static class UI
    {
        public static TextBlock Txt(string text, string fontKey, double size, string brushKey,
            FontWeight? weight = null)
        {
            var t = new TextBlock { Text = text, FontSize = size };
            t.SetResourceReference(TextBlock.FontFamilyProperty, fontKey);
            t.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
            if (weight.HasValue) t.FontWeight = weight.Value;
            return t;
        }
    }

    public static class Anim
    {
        public static void Spin(FrameworkElement e, double seconds, bool ccw = false)
        {
            var rt = new RotateTransform();
            e.RenderTransformOrigin = new Point(0.5, 0.5);
            e.RenderTransform = rt;
            rt.BeginAnimation(
                RotateTransform.AngleProperty,
                new DoubleAnimation(ccw ? 360 : 0, ccw ? 0 : 360, TimeSpan.FromSeconds(seconds))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                });
        }

        public static void Blink(UIElement e, double seconds)
        {
            e.BeginAnimation(
                UIElement.OpacityProperty,
                new DoubleAnimation(1, 0.2, TimeSpan.FromSeconds(seconds))
                {
                    AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever
                });
        }

        public static void Fade(UIElement e, double to, double seconds, Action done = null)
        {
            var a = new DoubleAnimation(to, TimeSpan.FromSeconds(seconds));
            if (done != null) a.Completed += (s, ev) => done();
            e.BeginAnimation(UIElement.OpacityProperty, a);
        }

        public static void SlideIn(FrameworkElement e, double dy = 14, double seconds = 0.35)
        {
            var tt = new TranslateTransform(0, dy);
            e.RenderTransform = tt;
            tt.BeginAnimation(
                TranslateTransform.YProperty,
                new DoubleAnimation(dy, 0, TimeSpan.FromSeconds(seconds))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });
            e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(seconds)));
        }

        /// <summary>Movie-style "signal acquired" flicker.</summary>
        public static void Flash(UIElement e)
        {
            var k = new DoubleAnimationUsingKeyFrames();
            double[] vals = { 0, 1, 0.1, 1, 0.3, 1 };
            for (int i = 0; i < vals.Length; i++)
                k.KeyFrames.Add(new DiscreteDoubleKeyFrame(
                    vals[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i * 70))));
            e.BeginAnimation(UIElement.OpacityProperty, k);
        }
    }
}
