using System.Windows.Controls;
using alpsoftservistakip.ViewModels;

namespace alpsoftservistakip
{
    /// <summary>
    /// Interaction logic for PageTelefonSatis.xaml
    /// </summary>
    public partial class PageTelefonSatis : Page
    {
        public PageTelefonSatis()
        {
            InitializeComponent();
            this.DataContext = new TelefonEnvanterViewModel();
        }
    }
}
