using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using alpsoftservistakip.ViewModels;

namespace alpsoftservistakip
{
    public partial class PageKismiOdemeler : Page
    {
        private List<KismiOdemeTakipItemDto> _tumKayitlar = new List<KismiOdemeTakipItemDto>();

        public PageKismiOdemeler()
        {
            InitializeComponent();
            Loaded += PageKismiOdemeler_Loaded;
        }

        private async void PageKismiOdemeler_Loaded(object sender, RoutedEventArgs e)
        {
            await VerileriYukleAsync();
        }

        private async Task VerileriYukleAsync()
        {
            try
            {
                (Window.GetWindow(this) as Window3)?.SetLoading(true, "⏳ Kısmi ödemeler yükleniyor...", "Vade ve kalan borç kayıtları kontrol ediliyor...");
                _tumKayitlar = await VeresiyeService.GetKismiOdemelerAsync() ?? new List<KismiOdemeTakipItemDto>();

                // En acil vadeliler (vadesi geçmiş -> yaklaşan -> diğer) üstte sıralansın
                _tumKayitlar = _tumKayitlar
                    .OrderBy(x => x.VadeTarihi.HasValue ? 0 : 1)
                    .ThenBy(x => x.VadeTarihi)
                    .ThenByDescending(x => x.KalanBorc)
                    .ToList();

                GuncelleOzetKartlar();
                FiltreleVeGoster();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kısmi ödemeler yüklenirken hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                (Window.GetWindow(this) as Window3)?.SetLoading(false);
            }
        }

        private void GuncelleOzetKartlar()
        {
            var gecikenler = _tumKayitlar.Where(x => x.IsGecikmis).ToList();
            var yaklasanlar = _tumKayitlar.Where(x => x.IsYaklasan).ToList();

            txtToplamKalan.Text = _tumKayitlar.Sum(x => x.KalanBorc).ToString("N2") + " ₺";
            txtGecikenSayi.Text = $"{gecikenler.Count} Kayıt";
            txtGecikenTutar.Text = gecikenler.Sum(x => x.KalanBorc).ToString("N2") + " ₺";
            txtYaklasanSayi.Text = $"{yaklasanlar.Count} Kayıt";
            txtYaklasanTutar.Text = yaklasanlar.Sum(x => x.KalanBorc).ToString("N2") + " ₺";
            txtToplamOdenen.Text = _tumKayitlar.Sum(x => x.OdenenTutar).ToString("N2") + " ₺";
            txtToplamKayit.Text = $"{_tumKayitlar.Count} Aktif İşlem";
        }

        private void FiltreleVeGoster()
        {
            if (dgKismiOdemeler == null) return;

            IEnumerable<KismiOdemeTakipItemDto> query = _tumKayitlar;

            if (rbGeciken?.IsChecked == true)
                query = query.Where(x => x.IsGecikmis);
            else if (rbYaklasan?.IsChecked == true)
                query = query.Where(x => x.IsYaklasan);

            string arama = (txtArama?.Text ?? "").Trim().ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(arama))
            {
                query = query.Where(x =>
                    (x.MusteriAdi ?? "").ToLowerInvariant().Contains(arama) ||
                    (x.Telefon ?? "").ToLowerInvariant().Contains(arama) ||
                    (x.Aciklama ?? "").ToLowerInvariant().Contains(arama));
            }

            dgKismiOdemeler.ItemsSource = query.ToList();
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            FiltreleVeGoster();
        }

        private void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            FiltreleVeGoster();
        }

        private async void btnYenile_Click(object sender, RoutedEventArgs e)
        {
            await VerileriYukleAsync();
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is Window3 w3)
            {
                w3.GoBack();
            }
        }

        private async void btnTahsilatAl_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn && btn.Tag is KismiOdemeTakipItemDto item)) return;

            if (item.Kaynak == "Veresiye" && item.DebtID > 0)
            {
                var debtDto = new DebtLedgerItemDto
                {
                    DebtID = item.DebtID,
                    CustomerID = item.CustomerID,
                    CustomerName = item.MusteriAdi,
                    Phone = item.Telefon,
                    TotalAmount = item.ToplamTutar,
                    PaidAmount = item.OdenenTutar,
                    RemainingBalance = item.KalanBorc,
                    DueDate = item.VadeTarihi,
                    Description = item.Aciklama,
                    RefTag = item.RefTag
                };
                var win = new VeresiyeTahsilatWindow(debtDto) { Owner = Window.GetWindow(this) };
                if (win.ShowDialog() == true)
                {
                    await VerileriYukleAsync();
                    if (Window.GetWindow(this) is Window3 w3) w3.RefreshKasaIfActive();
                }
            }
            else if (item.CariID > 0)
            {
                if (Window.GetWindow(this) is Window3 w3)
                {
                    w3.ShowOverlayPage(new PageCariDetay(item.CariID), isRoot: false);
                }
            }
        }

        private void btnHatirlat_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn && btn.Tag is KismiOdemeTakipItemDto item)) return;

            string tel = Regex.Replace(item.Telefon ?? "", @"[^\d]", "");
            if (tel.StartsWith("0")) tel = "9" + tel;
            else if (tel.Length == 10 && tel.StartsWith("5")) tel = "90" + tel;

            if (string.IsNullOrWhiteSpace(tel) || tel.Length < 10)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu müşteriye ait geçerli bir telefon numarası bulunamadı.", "Telefon Eksik", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string firma = NotificationService.GetGecerliFirmaAdi();
            string vadeBilgi = item.VadeTarihi.HasValue ? $" (Vade Tarihi: {item.VadeTarihi.Value:dd.MM.yyyy})" : "";
            string mesaj = $"Sayın {item.MusteriAdi},\n{firma} nezdinde bulunan işleminize ait kısmi ödemeniz sonrası kalan {item.KalanBorc:N2} ₺ tutarındaki bakiyenizi{vadeBilgi} hatırlatmak isteriz.\nİyi günler dileriz.";

            string url = $"https://wa.me/{tel}?text={Uri.EscapeDataString(mesaj)}";
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private void btnDetayAc_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn && btn.Tag is KismiOdemeTakipItemDto item)) return;
            if (!(Window.GetWindow(this) is Window3 w3)) return;

            if (item.CariID > 0)
            {
                w3.ShowOverlayPage(new PageCariDetay(item.CariID), isRoot: false);
                return;
            }

            var m = Regex.Match((item.RefTag ?? "") + " " + (item.Aciklama ?? ""), @"SRV-(\d+)", RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out int srvId) && srvId > 0)
            {
                var detay = new PageKayitOlustur();
                if (detay.DataContext is PageKayitOlusturViewModel vm)
                {
                    vm.CarregarKayit(srvId);
                }
                w3.ShowOverlayPage(detay, isRoot: false);
            }
            else
            {
                w3.ShowOverlayPage(new PageVeresiyeDefteri(), isRoot: false);
            }
        }
    }
}
