using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NightWatch.Pages
{
    public partial class SettingsPage : UserControl
    {
        static MainWindow Main => (MainWindow)Application.Current.MainWindow;

        public SettingsPage()
        {
            InitializeComponent();
            BuildSwatches();
            App.AccentChanged += BuildSwatches; // also fires when the terminal's theme command is used
            Loaded += (s, e) =>
            {
                AgentBox.Text = App.AgentCode;
                Note.Text = "";
            };
        }

        void BuildSwatches()
        {
            Swatches.Children.Clear();
            foreach (var (name, color) in App.Themes)
            {
                bool on = color == App.CurrentAccent;
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal, Margin = new Thickness(14, 11, 14, 11)
                };
                row.Children.Add(new Ellipse { Width = 22, Height = 22, Fill = new SolidColorBrush(color) });
                var label = UI.Txt(name, "Head", 14, on ? "Text" : "TextDim", FontWeights.SemiBold);
                label.Margin = new Thickness(12, 0, 0, 0);
                label.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(label);
                var box = new Border
                {
                    BorderThickness = new Thickness(1), Child = row, Background = Brushes.Transparent
                };
                box.SetResourceReference(Border.BorderBrushProperty, on ? "Accent" : "Line");
                if (on) box.SetResourceReference(Border.BackgroundProperty, "AccentSoft");
                var btn = new Button
                {
                    Content = box, Margin = new Thickness(5), Style = (Style)FindResource("PlainButton")
                };
                btn.Click += (s, e) => App.SetAccent(color);
                Swatches.Children.Add(btn);
            }
        }

        void Display_Click(object sender, RoutedEventArgs e)
        {
            Main.SetScanlines(ScanToggle.IsChecked == true);
            Main.SetScanBand(BandToggle.IsChecked == true);
            Main.SetGrid(GridToggle.IsChecked == true);
        }

        void Apply_Click(object sender, RoutedEventArgs e)
        {
            string code = AgentBox.Text.Trim().ToUpperInvariant();
            if (code.Length == 0) return;
            Main.SetAgent(code);
            AgentBox.Text = code;
            Note.Text = "identity updated. the old one never existed.";
        }
    }
}
