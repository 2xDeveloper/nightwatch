using System;
using System.Windows;
using System.Windows.Media;

namespace NightWatch
{
    public partial class App : Application
    {
        // Every number and event in this app is made up. There is no network code anywhere.
        public static string AgentCode { get; set; } = "GHOST-7";

        public static readonly (string Name, Color Color)[] Themes =
        {
            ("Cyan", Color.FromRgb(0x00, 0xE5, 0xFF)),
            ("Purple", Color.FromRgb(0xA8, 0x55, 0xF7)),
            ("Orange", Color.FromRgb(0xFF, 0x7A, 0x1A)),
            ("Red", Color.FromRgb(0xFF, 0x2E, 0x4D)),
            ("Green", Color.FromRgb(0x2B, 0xFF, 0x88)),
            ("Ice", Color.FromRgb(0x7D, 0xD3, 0xFC)),
            ("Gold", Color.FromRgb(0xFF, 0xC8, 0x3D)),
            ("Pink", Color.FromRgb(0xFF, 0x4F, 0xD8)),
        };

        public static event Action AccentChanged;

        public static void SetAccent(Color c)
        {
            var r = Current.Resources;
            r["AccentColor"] = c;
            r["Accent"] = new SolidColorBrush(c);
            r["AccentDim"] = new SolidColorBrush(Color.FromArgb(0x55, c.R, c.G, c.B));
            r["AccentSoft"] = new SolidColorBrush(Color.FromArgb(0x1C, c.R, c.G, c.B));
            AccentChanged?.Invoke();
        }

        public static Color CurrentAccent => (Color)Current.Resources["AccentColor"];
    }
}
