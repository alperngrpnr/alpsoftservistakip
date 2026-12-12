using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace alpsoftservistakip
{
    public partial class PageMailKurulumYardim : Page
    {
        public PageMailKurulumYardim()
        {
            InitializeComponent();
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            Window3 mainWindow = Application.Current.Windows.OfType<Window3>().FirstOrDefault();
            if (mainWindow != null)
            {
                mainWindow.HideOverlay();
            }
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Clipboard.SetText(e.Uri.AbsoluteUri);
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Link kopyalandı:\n" + e.Uri.AbsoluteUri, "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Link kopyalanamadı.");
            }
            e.Handled = true;
        }

    }
}


