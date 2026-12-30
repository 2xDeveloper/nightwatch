using System.Linq;
using System.Windows;
using System.Windows.Controls;
using NightWatch.Controls;

namespace NightWatch.Pages
{
    public partial class DossierPage : UserControl
    {
        public DossierPage()
        {
            InitializeComponent();
            void Add(params string[] a) =>
                Cards.Children.Add(new DossierCard(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7]));
            Add(
                "VIPER", "Field operative", "ACTIVE", "OMEGA", "Prague", "2 hours ago",
                "Speaks nine languages, none of them politely. Once left a locked vault using a paperclip and " +
                    "confidence.",
                "NW-0114");
            Add(
                "GHOST", "Infiltration", "DARK", "OMEGA", "Lisbon (?)", "19 days ago",
                "Has never shown up in a photo. The ID badge is a picture of an empty chair.", "NW-0007");
            Add(
                "ORACLE", "Analyst", "ACTIVE", "SIGMA", "HQ, level -4", "Just now",
                "Predicted three of the last two crises. Has not seen daylight since the coffee machine was installed.",
                "NW-0231");
            Add(
                "NOMAD", "Logistics", "ACTIVE", "DELTA", "Marrakesh", "40 minutes ago",
                "Can get anything anywhere in 48 hours. Will not explain the submarine.", "NW-0382");
            Add(
                "CIPHER", "Cryptography", "COMPROMISED", "SIGMA", "Berlin", "6 days ago",
                "Wrote the decryptor on this console. Uses the same password for everything else.", "NW-0156");
            Add(
                "SPARROW", "Surveillance", "ACTIVE", "DELTA", "Seoul", "5 minutes ago",
                "Spent 400 hours on a rooftop for one photo. It came out blurry.", "NW-0419");
            Filter();
        }

        void Search_TextChanged(object sender, TextChangedEventArgs e) => Filter();

        void Filter()
        {
            string q = Search.Text.Trim().ToUpperInvariant();
            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            int shown = 0;
            foreach (var c in Cards.Children.OfType<DossierCard>())
            {
                bool hit = c.SearchKey.Contains(q);
                c.Visibility = hit ? Visibility.Visible : Visibility.Collapsed;
                if (hit) shown++;
            }
            Empty.Visibility = shown == 0 ? Visibility.Visible : Visibility.Collapsed;
            CountText.Text = $"CLICK A FILE TO DECLASSIFY  //  {shown} RECORD{(shown == 1 ? "" : "S")}";
        }

        public void OpenFirst() => Cards.Children.OfType<DossierCard>().First().Toggle();
    }
}
