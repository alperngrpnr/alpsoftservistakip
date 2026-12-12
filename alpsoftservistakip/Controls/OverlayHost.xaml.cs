using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;

namespace alpsoftservistakip.Controls
{
    /// <summary>
    /// Window'lar içinde sayfa (Page) göstermek ve geri dönüş geçmişini yönetmek için kullanılan overlay host kontrolü.
    /// </summary>
    public partial class OverlayHost : UserControl
    {
        private bool _clearHistoryOnNavigated = false;

        public Page CurrentPage => HostFrame?.Content as Page;

        public OverlayHost()
        {
            InitializeComponent();
            if (HostFrame != null)
            {
                HostFrame.Navigated += HostFrame_Navigated;
                // Frame içinde Backspace veya mouse geri tuşuyla istemsiz kapanmayı engelle
                HostFrame.CommandBindings.Add(new CommandBinding(NavigationCommands.BrowseBack, (s, e) => { e.Handled = true; }, (s, e) => { e.CanExecute = false; e.Handled = true; }));
                HostFrame.CommandBindings.Add(new CommandBinding(NavigationCommands.BrowseForward, (s, e) => { e.Handled = true; }, (s, e) => { e.CanExecute = false; e.Handled = true; }));
            }
        }

        private void HostFrame_Navigated(object sender, NavigationEventArgs e)
        {
            if (_clearHistoryOnNavigated && HostFrame != null)
            {
                _clearHistoryOnNavigated = false;
                while (HostFrame.CanGoBack)
                {
                    HostFrame.RemoveBackEntry();
                }
            }
        }

        /// <summary>
        /// Overlay içinde bir sayfa gösterir.
        /// isRoot = true ise sol menüden ana modül seçilmiştir, eski geçmiş temizlenir.
        /// isRoot = false ise (varsayılan) sayfa alt sayfa olarak açılır ve geri dönülebilir.
        /// </summary>
        public void ShowPage(Page page, bool isRoot = false)
        {
            if (page == null)
                return;

            Backdrop.Visibility = Visibility.Visible;
            Backdrop.Opacity = 0.6;

            HostFrame.Visibility = Visibility.Visible;
            HostFrame.Opacity = 1;

            if (isRoot)
            {
                _clearHistoryOnNavigated = true;
            }

            HostFrame.Navigate(page);
        }

        /// <summary>
        /// Varsa bir önceki sayfaya geri döner. Eğer önceki sayfa yoksa overlay'i kapatır.
        /// </summary>
        public bool GoBack()
        {
            if (HostFrame != null && HostFrame.CanGoBack)
            {
                HostFrame.GoBack();
                return true;
            }
            else
            {
                HideOverlay();
                return false;
            }
        }

        /// <summary>
        /// Yalnızca aktif sayfa beklenen sayfa (veya türü) ise bir önceki sayfaya döner.
        /// Çift tıklama / gecikmiş async çağrıların altındaki Kayıtlar gibi kök sayfayı yanlışlıkla kapatmasını önler.
        /// </summary>
        public bool GoBackIfCurrent<TPage>() where TPage : Page
        {
            if (CurrentPage is TPage)
            {
                return GoBack();
            }
            return false;
        }

        /// <summary>
        /// Overlay'i ve tüm geçmişi tamamen kapatır.
        /// </summary>
        public void HideOverlay()
        {
            while (HostFrame != null && HostFrame.CanGoBack)
            {
                HostFrame.RemoveBackEntry();
            }

            if (HostFrame != null)
            {
                HostFrame.Content = null;
                HostFrame.Visibility = Visibility.Collapsed;
            }

            Backdrop.Opacity = 0;
            Backdrop.Visibility = Visibility.Collapsed;
        }
    }
}
