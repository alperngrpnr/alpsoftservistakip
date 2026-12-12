using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace alpsoftservistakip
{
    public partial class FotoGoruntuleWindow : Window
    {
        public FotoGoruntuleWindow(ImageSource image, string baslik = "Cihaz Fotoğrafı")
        {
            InitializeComponent();
            imgBuyuk.Source = image;
            lblBaslik.Text = baslik;
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
