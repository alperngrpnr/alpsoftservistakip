using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip
{
    public partial class PageTelefonEnvanter : Page
    {
        public PageTelefonEnvanter()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await YukleVerilerAsync();
        }

        private int? GetSecilenFiltreDurum()
        {
            if (rbFiltreStok != null && rbFiltreStok.IsChecked == true)
                return 0; // Stokta
            if (rbFiltreSatilan != null && rbFiltreSatilan.IsChecked == true)
                return 1; // Satıldı
            return null; // Tümü
        }

        public async Task YukleVerilerAsync()
        {
            try
            {
                string arama = txtArama?.Text?.Trim() ?? "";
                int? durum = GetSecilenFiltreDurum();

                var list = await TelefonEnvanterDataService.GetEnvanterListesiAsync(arama, durum);
                dgTelefonlar.ItemsSource = list;

                var ozet = await TelefonEnvanterDataService.GetOzetAsync();
                if (ozet != null)
                {
                    txtStokAdet.Text = $"{ozet.StoktakiAdet} Cihaz";
                    txtStokMaliyet.Text = $"{ozet.StokMaliyeti:N2} ₺";
                    txtSatilanAdet.Text = $"{ozet.SatilanAdet} Adet";
                    txtToplamKar.Text = $"{(ozet.ToplamKar >= 0 ? "+" : "")}{ozet.ToplamKar:N2} ₺";
                    txtToplamKar.Foreground = ozet.ToplamKar >= 0 ? System.Windows.Media.Brushes.LightGreen : System.Windows.Media.Brushes.OrangeRed;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("YukleVerilerAsync Hata: " + ex.Message);
            }
        }

        private async void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            await YukleVerilerAsync();
        }

        private async void Filtre_Changed(object sender, RoutedEventArgs e)
        {
            if (dgTelefonlar != null)
            {
                await YukleVerilerAsync();
            }
        }

        private async void btnYenile_Click(object sender, RoutedEventArgs e)
        {
            await YukleVerilerAsync();
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            var host = Window.GetWindow(this);
            if (host is Window3 hostW3)
            {
                hostW3.HideOverlay();
                return;
            }
            if (host is Window5 hostW5)
            {
                hostW5.HideOverlay();
                return;
            }
            foreach (Window w in Application.Current.Windows)
            {
                if (w is Window3 w3)
                {
                    w3.HideOverlay();
                    return;
                }
            }
            if (this.NavigationService != null && this.NavigationService.CanGoBack)
            {
                this.NavigationService.GoBack();
            }
        }

        private async void btnYeniAlim_Click(object sender, RoutedEventArgs e)
        {
            var win = new TelefonAlimWindow();
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();

            if (win.IsSaved)
            {
                await YukleVerilerAsync();
            }
        }

        private async void btnSatirSatis_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as TelefonEnvanterDto;
            if (item == null) return;

            var win = new TelefonSatisWindow(item);
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();

            if (win.IsSold)
            {
                await YukleVerilerAsync();
            }
        }

        private async void btnSatirDetay_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as TelefonEnvanterDto;
            if (item == null) return;

            var win = new TelefonDetayWindow(item);
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();

            if (win.IsUpdated)
            {
                await YukleVerilerAsync();
            }
        }

        private async void btnSatirSil_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as TelefonEnvanterDto;
            if (item == null) return;

            var sonuc = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"\"{item.Marka} {item.Model}\" cihaz kaydını envanterden kalıcı olarak silmek istiyor musunuz?",
                "Kayıt Silme Onayı",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (sonuc == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = await TelefonEnvanterDataService.SilAsync(item.EnvanterKayitId);
                    if (success)
                    {
                        await YukleVerilerAsync();
                    }
                    else
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt silinemedi.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi sırasında hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void btnFotoOnizle_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as TelefonEnvanterDto;
            if (item?.FotoImageSource != null)
            {
                var win = new FotoGoruntuleWindow(item.FotoImageSource, $"{item.Marka} {item.Model}");
                win.Owner = Window.GetWindow(this);
                win.ShowDialog();
            }
        }
    }
}
