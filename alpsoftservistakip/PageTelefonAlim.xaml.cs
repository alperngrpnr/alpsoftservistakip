using System.Windows.Controls;
using alpsoftservistakip.ViewModels;

namespace alpsoftservistakip
{
    /// <summary>
    /// Interaction logic for PageTelefonAlim.xaml
    /// </summary>
    public partial class PageTelefonAlim : Page
    {
        public PageTelefonAlim()
        {
            InitializeComponent();
            this.DataContext = new TelefonEnvanterViewModel();
        }
    }
}
