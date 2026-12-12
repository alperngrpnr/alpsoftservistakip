using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Newtonsoft.Json;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class PageTopluMesaj : Page
    {
        private List<TopluMesajMusteriModel> _tumMusteriler = new List<TopluMesajMusteriModel>();
        private List<TopluMesajMusteriModel> _filtrelenenMusteriler = new List<TopluMesajMusteriModel>();
        private string _companyName = "TEKNİK SERVİS";
        private string _googleYorumUrl = "";
        private int _totalKayitSayisi = 0;
        private bool _isLoaded = false;
        private bool _isSendingBulkSms = false;
        private System.Threading.CancellationTokenSource _smsCts;

        private readonly Dictionary<int, string> _sablonlar = new Dictionary<int, string>
        {
            { 0, "Sayın {MusteriAdi}, {FirmaAdi} güvencesiyle telefonunuz için ekran ve batarya değişimlerinde %20 indirim fırsatı başladı! Detaylı bilgi ve randevu için bize ulaşabilirsiniz." },
            { 1, "Sayın {MusteriAdi}, {FirmaAdi} olarak servisimizde işlem gören cihazınız için ücretsiz hoparlör ve şarj soketi temizliği ile genel kontrol kampanyamız başlamıştır. Bir çayımızı içmeye bekleriz!" },
            { 2, "Sayın {MusteriAdi}, {SonCihaz} ve tüm telefonlar için kaliteli kılıf ve nano ekran koruyucularda 1 alana 1 bedava fırsatı! Mağazamıza bekleriz. - {FirmaAdi}" },
            { 3, "Sayın {MusteriAdi}, {FirmaAdi} olarak bizi tercih ettiğiniz için teşekkür ederiz. Hizmetimizden memnun kaldıysanız Google üzerinden 1 dakikanızı ayırarak bize puan ve yorum bırakmanız bizi çok mutlu eder: {GoogleYorumUrl}" },
            { 4, "Sayın {MusteriAdi}, sevdiklerinizle birlikte sağlıklı ve mutlu günler dileriz. Tüm servis işlemleriniz ve aksesuar alışverişlerinizde geçerli %15 indirim fırsatınız devam ediyor. - {FirmaAdi}" },
            { 5, "Sayın {MusteriAdi}, {FirmaAdi} ailesi olarak sizlere özel yeni kampanyamız başlamıştır. Detaylı bilgi için bize mesaj atabilirsiniz." }
        };

        public PageTopluMesaj()
        {
            InitializeComponent();
            _isLoaded = true;

            // Varsayılan şablonu yükle
            if (_sablonlar.TryGetValue(0, out string defaultSablon))
            {
                txtMesajMetni.Text = defaultSablon;
            }

            _companyName = NotificationService.GetGecerliFirmaAdi();
            _googleYorumUrl = NotificationService.GetGecerliGoogleYorumUrl();
            txtWaSender.Text = _companyName;

            this.Loaded += async (s, e) => await MusterileriYukleAsync();
        }

        private async Task MusterileriYukleAsync()
        {
            try
            {
                int days = 0;
                if (cmbSureFiltre != null && cmbSureFiltre.SelectedIndex > 0)
                {
                    switch (cmbSureFiltre.SelectedIndex)
                    {
                        case 1: days = 30; break;
                        case 2: days = 60; break;
                        case 3: days = 90; break;
                        case 4: days = 180; break;
                        case 5: days = 365; break;
                    }
                }

                string brand = "tumu";
                if (cmbMarkaFiltre != null && cmbMarkaFiltre.SelectedIndex > 0)
                {
                    var item = cmbMarkaFiltre.SelectedItem as ComboBoxItem;
                    brand = item?.Content?.ToString() ?? "tumu";
                }

                string status = "tumu";
                if (cmbDurumFiltre != null && cmbDurumFiltre.SelectedIndex > 0)
                {
                    var item = cmbDurumFiltre.SelectedItem as ComboBoxItem;
                    status = item?.Content?.ToString() ?? "tumu";
                }

                bool includeCariler = chkCariler?.IsChecked == true;
                bool includeCustomers = chkCustomers?.IsChecked == true;

                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    string url = $"{ApiConfig.Api}/kayitlicihazlar/toplu-mesaj-musteriler?days={days}&brand={Uri.EscapeDataString(brand)}&status={Uri.EscapeDataString(status)}&includeCariler={includeCariler}&includeCustomers={includeCustomers}";
                    
                    var response = await client.GetAsync(url);
                    if (!response.IsSuccessStatusCode)
                    {
                        var err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteri listesi alınamadı: " + err, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    var apiRes = JsonConvert.DeserializeObject<TopluMesajApiResponse>(json);

                    if (apiRes != null && apiRes.Success)
                    {
                        if (!string.IsNullOrWhiteSpace(apiRes.CompanyName))
                        {
                            _companyName = apiRes.CompanyName;
                            txtWaSender.Text = _companyName;
                        }
                        _googleYorumUrl = !string.IsNullOrWhiteSpace(apiRes.GoogleYorumUrl)
                            ? apiRes.GoogleYorumUrl.Trim()
                            : NotificationService.GetGecerliGoogleYorumUrl();
                        _totalKayitSayisi = apiRes.TotalKayitSayisi > 0 ? apiRes.TotalKayitSayisi : (apiRes.Musteriler?.Count ?? 0);
                        _tumMusteriler = apiRes.Musteriler ?? new List<TopluMesajMusteriModel>();

                        // İlk yüklemede tümünü seçili işaretle
                        foreach (var m in _tumMusteriler)
                        {
                            m.IsSelected = true;
                        }

                        MarkaFiltresiniDoldur();
                        FiltreleVeGoster();
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteriler yüklenirken bağlantı hatası oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MarkaFiltresiniDoldur()
        {
            if (cmbMarkaFiltre == null || _tumMusteriler == null) return;

            string seciliMarka = (cmbMarkaFiltre.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tüm Markalar";

            var markalar = new SortedSet<string>(StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true));
            foreach (var m in _tumMusteriler)
            {
                if (!string.IsNullOrWhiteSpace(m.SonCihaz) && m.SonCihaz != "Cari Müşteri" && m.SonCihaz != "Cihaz")
                {
                    string firstWord = m.SonCihaz.Trim().Split(' ')[0];
                    if (!string.IsNullOrWhiteSpace(firstWord) && firstWord.Length >= 2)
                    {
                        markalar.Add(firstWord);
                    }
                }
            }

            cmbMarkaFiltre.Items.Clear();
            var tumItem = new ComboBoxItem { Content = "Tüm Markalar", IsSelected = true };
            cmbMarkaFiltre.Items.Add(tumItem);

            foreach (var b in markalar)
            {
                var item = new ComboBoxItem { Content = b };
                if (b.Equals(seciliMarka, StringComparison.OrdinalIgnoreCase))
                {
                    item.IsSelected = true;
                    tumItem.IsSelected = false;
                }
                cmbMarkaFiltre.Items.Add(item);
            }
        }

        private void FiltreleVeGoster()
        {
            if (!_isLoaded || _tumMusteriler == null) return;

            string query = txtArama?.Text?.Trim()?.ToLower() ?? "";
            string seciliMarka = (cmbMarkaFiltre?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tüm Markalar";
            string seciliDurum = (cmbDurumFiltre?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tüm Durumlar";

            _filtrelenenMusteriler = _tumMusteriler.Where(m =>
            {
                // Arama filtresi
                if (!string.IsNullOrWhiteSpace(query))
                {
                    bool matchName = (m.AdSoyad ?? "").ToLower().Contains(query);
                    bool matchTel = (m.Telefon ?? "").Contains(query) || (m.TelefonGoster ?? "").Contains(query);
                    bool matchCihaz = (m.SonCihaz ?? "").ToLower().Contains(query);
                    if (!matchName && !matchTel && !matchCihaz) return false;
                }

                // Marka filtresi
                if (seciliMarka != "Tüm Markalar")
                {
                    if (!(m.SonCihaz ?? "").StartsWith(seciliMarka, StringComparison.OrdinalIgnoreCase))
                        return false;
                }

                // Durum filtresi
                if (seciliDurum != "Tüm Durumlar")
                {
                    if (!(m.SonDurum ?? "").Equals(seciliDurum, StringComparison.OrdinalIgnoreCase))
                        return false;
                }

                return true;
            }).ToList();

            dgMusteriler.ItemsSource = null;
            dgMusteriler.ItemsSource = _filtrelenenMusteriler;

            GuncelleIstatistikler();
            GuncelleWaOnizleme();
        }

        private void GuncelleIstatistikler()
        {
            int total = _filtrelenenMusteriler.Count;
            int selected = _filtrelenenMusteriler.Count(m => m.IsSelected);
            int sent = _tumMusteriler.Count(m => m.IsSent);

            if (txtSecimSayisi != null)
            {
                if (_totalKayitSayisi > total)
                {
                    txtSecimSayisi.Text = $"{selected} / {total} Tekil Müşteri ({_totalKayitSayisi}+ Kayıt Tekilleştirildi)";
                }
                else
                {
                    txtSecimSayisi.Text = $"{selected} / {total} Tekil Müşteri Seçildi";
                }
            }
            if (txtGonderilenSayisi != null)
            {
                txtGonderilenSayisi.Text = $"Gönderilen: {sent}";
            }
            if (txtBtnBaslatText != null)
            {
                txtBtnBaslatText.Text = $"Seçili Müşterilere Toplu SMS Gönder ({selected} Alıcı)";
            }
            if (chkSelectAll != null)
            {
                chkSelectAll.IsChecked = total > 0 && selected == total;
            }
        }

        private void GuncelleWaOnizleme()
        {
            if (txtWaPreview == null) return;

            var ornekMusteri = _filtrelenenMusteriler.FirstOrDefault(m => m.IsSelected) 
                               ?? _filtrelenenMusteriler.FirstOrDefault() 
                               ?? new TopluMesajMusteriModel { AdSoyad = "Ahmet Yılmaz", SonCihaz = "iPhone 11", TelefonGoster = "0532 123 45 67" };

            string raw = txtMesajMetni?.Text ?? "";
            string formatted = FormatText(raw, ornekMusteri);

            txtWaPreview.Text = !string.IsNullOrWhiteSpace(formatted) ? formatted : "Mesaj metni yazınız...";
            txtWaTime.Text = DateTime.Now.ToString("HH:mm");
        }

        private string FormatText(string template, TopluMesajMusteriModel m)
        {
            if (string.IsNullOrWhiteSpace(template)) return "";
            if (string.IsNullOrWhiteSpace(_googleYorumUrl))
            {
                _googleYorumUrl = NotificationService.GetGecerliGoogleYorumUrl();
            }

            string msg = template;
            msg = msg.Replace("{MusteriAdi}", !string.IsNullOrWhiteSpace(m?.AdSoyad) ? m.AdSoyad : "Değerli Müşterimiz");
            msg = msg.Replace("{FirmaAdi}", _companyName);
            msg = msg.Replace("{SonCihaz}", !string.IsNullOrWhiteSpace(m?.SonCihaz) ? m.SonCihaz : "Cihazınız");
            msg = msg.Replace("{Telefon}", !string.IsNullOrWhiteSpace(m?.TelefonGoster) ? m.TelefonGoster : (m?.Telefon ?? ""));
            msg = msg.Replace("{GoogleYorumUrl}", _googleYorumUrl ?? "");
            return msg;
        }

        private void cmbSablonlar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded || cmbSablonlar == null || txtMesajMetni == null) return;

            int idx = cmbSablonlar.SelectedIndex;
            if (_sablonlar.TryGetValue(idx, out string text))
            {
                txtMesajMetni.Text = text;
            }
        }

        private void txtMesajMetni_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isLoaded) return;
            string txt = txtMesajMetni?.Text ?? "";
            if (txtCharCount != null)
            {
                int smsPart = txt.Length == 0 ? 0 : (int)Math.Ceiling(txt.Length / 155.0);
                txtCharCount.Text = $"{txt.Length} karakter ({smsPart} SMS)";
            }
            GuncelleWaOnizleme();
        }

        private void btnTag_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null)
            {
                string tag = btn.Tag.ToString();
                int idx = txtMesajMetni.SelectionStart;
                string curr = txtMesajMetni.Text ?? "";
                txtMesajMetni.Text = curr.Insert(idx, tag);
                txtMesajMetni.SelectionStart = idx + tag.Length;
                txtMesajMetni.Focus();
            }
        }

        private void Filtre_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded) return;
            // Eğer süre, cariler veya müşteriler değişmişse API'den taze çek, sadece marka/durum ise yerel filtrele
            if (sender == cmbSureFiltre || sender == chkCariler || sender == chkCustomers)
            {
                _ = MusterileriYukleAsync();
            }
            else
            {
                FiltreleVeGoster();
            }
        }

        private void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isLoaded) return;
            FiltreleVeGoster();
        }

        private void chkSelectAll_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = chkSelectAll.IsChecked == true;
            foreach (var m in _filtrelenenMusteriler)
            {
                m.IsSelected = isChecked;
            }
            dgMusteriler.Items.Refresh();
            GuncelleIstatistikler();
            GuncelleWaOnizleme();
        }

        private void MusteriCheckbox_Click(object sender, RoutedEventArgs e)
        {
            GuncelleIstatistikler();
            GuncelleWaOnizleme();
        }

        private async void btnTekilGonder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.DataContext is TopluMesajMusteriModel m)
                {
                    if (string.IsNullOrWhiteSpace(txtMesajMetni.Text))
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen gönderilecek SMS metnini yazınız.", "Mesaj Boş", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    btn.IsEnabled = false;
                    try
                    {
                        string msg = FormatText(txtMesajMetni.Text, m);
                        var (ok, respMsg) = await NotificationService.SendSmsAsync(m.Telefon, msg);
                        if (!ok)
                        {
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("SMS gönderilemedi: " + respMsg, "SMS Hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                        m.IsSent = true;
                        dgMusteriler.Items.Refresh();
                        GuncelleIstatistikler();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{m.AdSoyad} ({m.TelefonGoster}) numarasına SMS gönderildi.", "SMS Gönderildi", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    finally
                    {
                        btn.IsEnabled = true;
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("SMS gönderilemedi: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnTopluSmsGonder_Click(object sender, RoutedEventArgs e)
        {
            if (_isSendingBulkSms) return;

            var seciliMusteriler = _filtrelenenMusteriler.Where(m => m.IsSelected && !string.IsNullOrWhiteSpace(m.Telefon)).ToList();
            if (seciliMusteriler.Count == 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen SMS göndermek için listeden en az 1 müşteri seçiniz.", "Müşteri Seçilmedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtMesajMetni.Text))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen gönderilecek kampanya SMS metnini doldurunuz.", "Mesaj Boş", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtMesajMetni.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(_googleYorumUrl))
            {
                _googleYorumUrl = NotificationService.GetGecerliGoogleYorumUrl();
            }

            var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"Seçili {seciliMusteriler.Count} müşteriye kayıtlı SMS sağlayıcınız üzerinden toplu SMS gönderilecek.\n\nDevam etmek istiyor musunuz?",
                "Toplu SMS Gönderimi",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (onay != MessageBoxResult.Yes) return;

            _isSendingBulkSms = true;
            _smsCts = new System.Threading.CancellationTokenSource();
            btnTopluSmsGonder.IsEnabled = false;
            btnSmsDurdur.Visibility = Visibility.Visible;
            pbSmsIlerleme.Visibility = Visibility.Visible;
            pbSmsIlerleme.Minimum = 0;
            pbSmsIlerleme.Maximum = seciliMusteriler.Count;
            pbSmsIlerleme.Value = 0;

            int basarili = 0;
            int hatali = 0;
            string sonHata = "";

            try
            {
                for (int i = 0; i < seciliMusteriler.Count; i++)
                {
                    if (_smsCts.IsCancellationRequested) break;

                    var m = seciliMusteriler[i];
                    if (txtSmsDurum != null)
                        txtSmsDurum.Text = $"📩 Gönderiliyor ({i + 1}/{seciliMusteriler.Count}): {m.AdSoyad}...";

                    string msg = FormatText(txtMesajMetni.Text, m);
                    var (ok, respMsg) = await NotificationService.SendSmsAsync(m.Telefon, msg);

                    if (ok)
                    {
                        basarili++;
                        m.IsSent = true;
                    }
                    else
                    {
                        hatali++;
                        sonHata = respMsg;

                        // SMS ayarları hiç yapılmamışsa yüzlerce kez hata deneme
                        if (basarili == 0 && hatali == 1 &&
                            (respMsg.IndexOf("ayar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             respMsg.IndexOf("tanıml", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             respMsg.IndexOf("eksik", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("SMS gönderimi başlatılamadı:\n" + respMsg, "SMS Ayarı Gerekli", MessageBoxButton.OK, MessageBoxImage.Warning);
                            break;
                        }
                    }

                    pbSmsIlerleme.Value = i + 1;
                    dgMusteriler.Items.Refresh();
                    GuncelleIstatistikler();
                    await Task.Delay(150);
                }

                string ozet = _smsCts.IsCancellationRequested
                    ? $"Gönderim kullanıcı tarafından durduruldu.\n\nBaşarılı: {basarili}\nHatalı: {hatali}"
                    : $"Toplu SMS gönderimi tamamlandı.\n\n✅ Başarılı: {basarili}\n⚠️ Hatalı: {hatali}" + (string.IsNullOrWhiteSpace(sonHata) ? "" : $"\nSon Hata: {sonHata}");

                if (txtSmsDurum != null)
                    txtSmsDurum.Text = $"Tamamlandı • Başarılı: {basarili} | Hatalı: {hatali}";

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(ozet, "Toplu SMS Özeti", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            finally
            {
                _isSendingBulkSms = false;
                _smsCts?.Dispose();
                _smsCts = null;
                btnTopluSmsGonder.IsEnabled = true;
                btnSmsDurdur.Visibility = Visibility.Collapsed;
            }
        }

        private void btnSmsDurdur_Click(object sender, RoutedEventArgs e)
        {
            _smsCts?.Cancel();
        }

        private async void btnYenile_Click(object sender, RoutedEventArgs e)
        {
            await MusterileriYukleAsync();
        }

        private void btnKopyala_Click(object sender, RoutedEventArgs e)
        {
            var secililer = _filtrelenenMusteriler.Where(m => m.IsSelected && !string.IsNullOrWhiteSpace(m.Telefon)).ToList();
            if (secililer.Count == 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kopyalanacak seçili telefon numarası bulunamadı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string phones = string.Join("\n", secililer.Select(m => m.Telefon));
            Clipboard.SetText(phones);
            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{secililer.Count} adet telefon numarası panoya kopyalandı.", "Kopyalandı", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnVcfIndir_Click(object sender, RoutedEventArgs e)
        {
            var secililer = _filtrelenenMusteriler.Where(m => m.IsSelected && !string.IsNullOrWhiteSpace(m.Telefon)).ToList();
            if (secililer.Count == 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Rehbere aktarmak için en az 1 müşteri seçiniz.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "vCard Rehber Dosyası (*.vcf)|*.vcf",
                FileName = $"MusteriRehberi_{DateTime.Now:yyyyMMdd_HHmm}.vcf"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    var sb = new StringBuilder();
                    foreach (var m in secililer)
                    {
                        string fn = !string.IsNullOrWhiteSpace(m.AdSoyad) ? m.AdSoyad : "Müşteri";
                        string tel = m.Telefon;
                        string intTel = m.TelefonInt;

                        sb.AppendLine("BEGIN:VCARD");
                        sb.AppendLine("VERSION:3.0");
                        sb.AppendLine($"FN:{fn}");
                        sb.AppendLine($"TEL;TYPE=CELL:{intTel}");
                        sb.AppendLine($"NOTE:{_companyName} - {m.SonCihaz}");
                        sb.AppendLine("END:VCARD");
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{secililer.Count} adet müşteri vCard formatında kaydedildi.\nDosyayı telefonunuza veya Google Kişiler'e aktarabilirsiniz.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("VCF dosyası kaydedilemedi: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void btnCsvIndir_Click(object sender, RoutedEventArgs e)
        {
            var secililer = _filtrelenenMusteriler.Where(m => m.IsSelected).ToList();
            if (secililer.Count == 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Dışa aktarmak için en az 1 müşteri seçiniz.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "CSV Dosyası (*.csv)|*.csv",
                FileName = $"MusteriListesi_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("Müşteri Adı;Telefon;Son Cihaz;Cihaz Sayısı;Son Durum;Kaynak");
                    foreach (var m in secililer)
                    {
                        sb.AppendLine($"\"{m.AdSoyad}\";\"{m.TelefonGoster}\";\"{m.SonCihaz}\";{m.CihazSayisi};\"{m.SonDurum}\";\"{m.Kaynak}\"");
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"{secililer.Count} adet müşteri CSV formatında kaydedildi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("CSV dosyası kaydedilemedi: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
