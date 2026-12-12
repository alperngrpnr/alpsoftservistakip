using alpsoftservistakip.Helpers;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace alpsoftservistakip
{
    public class CompanySettingsDto
    {
        public string CompanyName { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string TaxOffice { get; set; }
        public string TaxNumber { get; set; }
        public string LogoUrl { get; set; }
        public string Iban { get; set; }
        public string GoogleYorumUrl { get; set; }
        public string PatronTelefon { get; set; }
        public string GunSonuRaporSaati { get; set; }
        public bool GunSonuRaporAktif { get; set; } = true;
    }

    public partial class PageAyarlar : Page
    {
        public PageAyarlar()
        {
            InitializeComponent();
            UpdateAyarLangPills();
            LocalizationService.LanguageChanged += _ => Dispatcher.BeginInvoke(new Action(UpdateAyarLangPills));
            this.Loaded += PageAyarlar_Loaded;
        }

        private void UpdateAyarLangPills()
        {
            if (btnAyarLangTr == null || btnAyarLangEn == null || btnAyarLangDe == null || btnAyarLangSq == null || btnAyarLangPl == null) return;
            string cur = LocalizationService.CurrentLang;
            Action<Button, bool> style = (btn, active) =>
            {
                btn.Background = active
                    ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FFD026"))
                    : System.Windows.Media.Brushes.Transparent;
                btn.Foreground = active
                    ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#0F172A"))
                    : new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#94A3B8"));
            };
            style(btnAyarLangTr, cur == "tr");
            style(btnAyarLangEn, cur == "en");
            style(btnAyarLangDe, cur == "de");
            style(btnAyarLangSq, cur == "sq");
            style(btnAyarLangPl, cur == "pl");
        }

        private void BtnAyarLang_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            string lang = btn?.Tag as string;
            if (!string.IsNullOrWhiteSpace(lang))
            {
                LocalizationService.SetLanguage(lang);
                UpdateAyarLangPills();
            }
        }

        private async void PageAyarlar_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var pSettings = PatronRaporSettings.Load();
                string apiGoogleUrl = "";
                string apiIban = "";

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync("Settings/company");

                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        var settings = JsonConvert.DeserializeObject<CompanySettingsDto>(json);

                        if (settings != null)
                        {
                            txtFirmaAdi.Text = settings.CompanyName;
                            txtTelefon.Text = settings.Phone;
                            txtAdres.Text = settings.Address;
                            txtVergiDairesi.Text = settings.TaxOffice;
                            txtVergiNo.Text = settings.TaxNumber;
                            txtLogoUrl.Text = settings.LogoUrl;
                            apiIban = settings.Iban ?? "";
                            apiGoogleUrl = settings.GoogleYorumUrl ?? "";
                            if (!string.IsNullOrWhiteSpace(settings.PatronTelefon))
                                pSettings.PatronTelefon = settings.PatronTelefon;
                            if (!string.IsNullOrWhiteSpace(settings.GunSonuRaporSaati))
                                pSettings.GunSonuRaporSaati = settings.GunSonuRaporSaati;
                            pSettings.GunSonuRaporAktif = settings.GunSonuRaporAktif;
                            pSettings.Save();
                        }
                    }
                    else
                    {
                        await SessionHelper.CheckSession(response);
                    }
                }

                // SMS ayarlarını yükle
                var smsSettings = await Services.NotificationService.GetSmsSettingsAsync();
                if (smsSettings != null)
                {
                    string provider = smsSettings.SmsProvider ?? "Netgsm";
                    foreach (ComboBoxItem item in cmbSmsProvider.Items)
                    {
                        if (item.Content?.ToString()?.Equals(provider, StringComparison.OrdinalIgnoreCase) == true)
                        {
                            cmbSmsProvider.SelectedItem = item;
                            break;
                        }
                    }

                    txtSmsHeader.Text = smsSettings.SmsHeader ?? "";
                    txtSmsUser.Text = smsSettings.SmsUser ?? "";
                    txtSmsPassword.Password = smsSettings.SmsPassword ?? "";
                    txtSmsApiUrlTemplate.Text = smsSettings.SmsApiUrlTemplate ?? "";
                    chkAutoSmsOnCompleted.IsChecked = smsSettings.AutoSmsOnCompleted;
                    chkAutoSmsOnKabul.IsChecked = smsSettings.AutoSmsOnKabul;
                }

                // IBAN, Google & Patron Gün Sonu ayarlarını yükle (API veya yerel ayarlardan hangisi doluysa)
                txtIban.Text = !string.IsNullOrWhiteSpace(apiIban) ? apiIban : (pSettings.FirmaIban ?? "");
                txtGoogleYorumUrl.Text = !string.IsNullOrWhiteSpace(pSettings.GoogleYorumUrl) ? pSettings.GoogleYorumUrl : apiGoogleUrl;
                txtGunSonuSaat.Text = !string.IsNullOrWhiteSpace(pSettings.GunSonuRaporSaati) ? pSettings.GunSonuRaporSaati : "20:00";
                txtPatronTelefon.Text = pSettings.PatronTelefon ?? "";
                chkGunSonuAktif.IsChecked = pSettings.GunSonuRaporAktif;

                // Eğer yereldeki GoogleYorumUrl veya IBAN boşsa ve API'den geldiyse yerele de senkronize et
                bool localChanged = false;
                if (string.IsNullOrWhiteSpace(pSettings.GoogleYorumUrl) && !string.IsNullOrWhiteSpace(apiGoogleUrl))
                {
                    pSettings.GoogleYorumUrl = apiGoogleUrl;
                    localChanged = true;
                }
                if (string.IsNullOrWhiteSpace(pSettings.FirmaIban) && !string.IsNullOrWhiteSpace(apiIban))
                {
                    pSettings.FirmaIban = apiIban;
                    localChanged = true;
                }
                if (localChanged) pSettings.Save();

                if (string.IsNullOrWhiteSpace(txtWaTestTelefon.Text))
                {
                    txtWaTestTelefon.Text = !string.IsNullOrWhiteSpace(txtPatronTelefon.Text) ? txtPatronTelefon.Text : txtTelefon.Text;
                }
                this.Unloaded -= PageAyarlar_Unloaded;
                this.Unloaded += PageAyarlar_Unloaded;
                await RefreshWhatsAppStatusAsync(forceRefresh: true);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ayarlar yüklenirken bir hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private System.Windows.Threading.DispatcherTimer _waPollTimer;

        private void PageAyarlar_Unloaded(object sender, RoutedEventArgs e)
        {
            StopWaPollTimer();
        }

        private void StopWaPollTimer()
        {
            if (_waPollTimer != null)
            {
                _waPollTimer.Stop();
                _waPollTimer = null;
            }
        }

        private void StartWaPollTimer()
        {
            StopWaPollTimer();
            _waPollTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            _waPollTimer.Tick += async (s, args) =>
            {
                var st = await Services.NotificationService.GetWhatsAppStatusAsync(forceRefresh: true);
                ApplyWhatsAppStatusUi(st);
                if (st != null && st.Connected)
                {
                    StopWaPollTimer();
                }
            };
            _waPollTimer.Start();
        }

        private async System.Threading.Tasks.Task RefreshWhatsAppStatusAsync(bool forceRefresh = true)
        {
            try
            {
                var status = await Services.NotificationService.GetWhatsAppStatusAsync(forceRefresh);
                ApplyWhatsAppStatusUi(status);
            }
            catch { }
        }

        private void ApplyWhatsAppStatusUi(Services.NotificationService.WhatsAppGatewayStatusDto status)
        {
            if (status == null || !status.GatewayConfigured)
            {
                bdrWaDurum.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 65, 85));
                txtWaDurum.Text = "Sunucu Köprüsü Hazır Değil";
                txtWaDurum.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(203, 213, 225));
                txtWaDetay.Text = status?.Message ?? "Sunucu WhatsApp servisi yapılandırılmamış; mevcut yerel WhatsApp kullanılmaya devam eder.";
                btnWaBaglantiyiKes.Visibility = Visibility.Collapsed;
                btnWaQrBagla.Content = "QR Kod Oluştur / Bağla";
                return;
            }

            if (status.Connected)
            {
                bdrWaDurum.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(22, 101, 52));
                txtWaDurum.Text = "🟢 Bağlı (Ortak Hat Aktif)";
                txtWaDurum.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(134, 239, 172));
                string num = string.IsNullOrWhiteSpace(status.PhoneNumber) ? "" : status.PhoneNumber;
                string prof = string.IsNullOrWhiteSpace(status.ProfileName) ? "" : $" ({status.ProfileName})";
                txtWaDetay.Text = string.IsNullOrWhiteSpace(num)
                    ? "Tüm bilgisayar ve telefonlar bu şirket WhatsApp hattı üzerinden otomatik gönderim yapabilir."
                    : $"Bağlı Numara: {num}{prof}";
                pnlWaQr.Visibility = Visibility.Collapsed;
                btnWaBaglantiyiKes.Visibility = Visibility.Visible;
                btnWaQrBagla.Content = "QR Yenile";
            }
            else
            {
                bdrWaDurum.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(124, 45, 18));
                txtWaDurum.Text = "🟠 Bağlı Değil";
                txtWaDurum.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(253, 186, 116));
                txtWaDetay.Text = "Bağlanana kadar PC/telefondaki mevcut WhatsApp uygulaması kullanılır.";
                btnWaBaglantiyiKes.Visibility = Visibility.Collapsed;
                btnWaQrBagla.Content = "QR Kod Oluştur / Bağla";
            }
        }

        private void ShowQrImageFromBase64(string base64)
        {
            if (string.IsNullOrWhiteSpace(base64)) return;
            try
            {
                int commaIdx = base64.IndexOf(',');
                if (commaIdx >= 0) base64 = base64.Substring(commaIdx + 1);
                byte[] bytes = Convert.FromBase64String(base64);
                var bmp = new System.Windows.Media.Imaging.BitmapImage();
                using (var ms = new System.IO.MemoryStream(bytes))
                {
                    bmp.BeginInit();
                    bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                }
                imgWaQr.Source = bmp;
                pnlWaQr.Visibility = Visibility.Visible;
            }
            catch { }
        }

        private async void BtnWaQrBagla_Click(object sender, RoutedEventArgs e)
        {
            btnWaQrBagla.IsEnabled = false;
            txtWaDurum.Text = "QR kod hazırlanıyor...";
            try
            {
                var qr = await Services.NotificationService.ConnectWhatsAppQrAsync();
                if (qr.Connected)
                {
                    StopWaPollTimer();
                    await RefreshWhatsAppStatusAsync(forceRefresh: true);
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şirket WhatsApp hattınız zaten bağlı ve aktif.", "WhatsApp Bağlı", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (!string.IsNullOrWhiteSpace(qr.QrBase64))
                {
                    ShowQrImageFromBase64(qr.QrBase64);
                    bdrWaDurum.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 58, 138));
                    txtWaDurum.Text = "QR Okutulması Bekleniyor...";
                    txtWaDurum.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(147, 197, 253));
                    txtWaDetay.Text = string.IsNullOrWhiteSpace(qr.PairingCode)
                        ? "Telefonunuzdan QR kodu okutun."
                        : $"QR okutun veya Eşleştirme Kodu: {qr.PairingCode}";
                    StartWaPollTimer();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        string.IsNullOrWhiteSpace(qr.Message) ? "QR kod alınamadı. Sunucu WhatsApp köprüsünün çalıştığından emin olun." : qr.Message,
                        "WhatsApp QR Hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
                    await RefreshWhatsAppStatusAsync(forceRefresh: true);
                }
            }
            finally
            {
                btnWaQrBagla.IsEnabled = true;
            }
        }

        private async void BtnWaDurumYenile_Click(object sender, RoutedEventArgs e)
        {
            btnWaDurumYenile.IsEnabled = false;
            try
            {
                await RefreshWhatsAppStatusAsync(forceRefresh: true);
            }
            finally
            {
                btnWaDurumYenile.IsEnabled = true;
            }
        }

        private async void BtnWaBaglantiyiKes_Click(object sender, RoutedEventArgs e)
        {
            var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                "Şirket WhatsApp oturumunu kapatmak istiyor musunuz? Bağlantı kesilirse diğer bilgisayarlar arka planda gönderim yapamaz.",
                "Bağlantıyı Kes", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            StopWaPollTimer();
            btnWaBaglantiyiKes.IsEnabled = false;
            try
            {
                var (ok, msg) = await Services.NotificationService.DisconnectWhatsAppAsync();
                pnlWaQr.Visibility = Visibility.Collapsed;
                await RefreshWhatsAppStatusAsync(forceRefresh: true);
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, ok ? "Bilgi" : "Uyarı", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            finally
            {
                btnWaBaglantiyiKes.IsEnabled = true;
            }
        }

        private async void BtnWaTestGonder_Click(object sender, RoutedEventArgs e)
        {
            string tel = txtWaTestTelefon.Text.Trim();
            if (string.IsNullOrWhiteSpace(tel))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen test mesajı gönderilecek telefon numarasını girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            btnWaTestGonder.IsEnabled = false;
            try
            {
                var (ok, msg) = await Services.NotificationService.SendWhatsAppTestAsync(tel);
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, ok ? "Başarılı" : "Uyarı", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            finally
            {
                btnWaTestGonder.IsEnabled = true;
            }
        }

        private async void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFirmaAdi.Text))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Firma Adı alanı zorunludur.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var dto = new CompanySettingsDto
                {
                    CompanyName = txtFirmaAdi.Text.Trim(),
                    Phone = txtTelefon.Text.Trim(),
                    Address = txtAdres.Text.Trim(),
                    TaxOffice = txtVergiDairesi.Text.Trim(),
                    TaxNumber = txtVergiNo.Text.Trim(),
                    LogoUrl = txtLogoUrl.Text.Trim(),
                    Iban = txtIban.Text.Trim(),
                    GoogleYorumUrl = txtGoogleYorumUrl.Text.Trim(),
                    PatronTelefon = txtPatronTelefon.Text.Trim(),
                    GunSonuRaporSaati = string.IsNullOrWhiteSpace(txtGunSonuSaat.Text) ? "20:00" : txtGunSonuSaat.Text.Trim(),
                    GunSonuRaporAktif = chkGunSonuAktif.IsChecked == true
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PutAsync("Settings/company", content);

                    if (response.IsSuccessStatusCode)
                    {
                        // Uygulama genelinde hafızadaki firma adını da güncelleyelim.
                        if (Class1.AktifKullanici != null)
                        {
                            Class1.AktifKullanici.SirketAdi = dto.CompanyName;
                            Class1.AktifKullanici.SirketTelefon = dto.Phone;
                            Class1.AktifKullanici.SirketAdres = dto.Address;
                            Class1.AktifKullanici.VergiDairesi = dto.TaxOffice;
                            Class1.AktifKullanici.VergiNo = dto.TaxNumber;
                            Class1.AktifKullanici.LogoUrl = dto.LogoUrl;
                            Class1.AktifKullanici.Iban = dto.Iban;
                            Class1.AktifKullanici.GoogleYorumUrl = dto.GoogleYorumUrl;
                        }

                        // SMS ayarlarını kaydet
                        string selProvider = (cmbSmsProvider.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Netgsm";
                        var smsDto = new Models.SmsSettingsDto
                        {
                            SmsProvider = selProvider,
                            SmsHeader = txtSmsHeader.Text.Trim(),
                            SmsUser = txtSmsUser.Text.Trim(),
                            SmsPassword = txtSmsPassword.Password,
                            SmsApiUrlTemplate = txtSmsApiUrlTemplate.Text.Trim(),
                            AutoSmsOnCompleted = chkAutoSmsOnCompleted.IsChecked == true,
                            AutoSmsOnKabul = chkAutoSmsOnKabul.IsChecked == true
                        };

                        await Services.NotificationService.SaveSmsSettingsAsync(smsDto);
                        
                        // Google, IBAN & Patron ayarlarını kaydet
                        var pSettings = PatronRaporSettings.Load();
                        pSettings.FirmaAdi = dto.CompanyName;
                        pSettings.FirmaTelefon = dto.Phone;
                        pSettings.FirmaAdres = dto.Address;
                        pSettings.VergiDairesi = dto.TaxOffice;
                        pSettings.VergiNo = dto.TaxNumber;
                        pSettings.FirmaIban = dto.Iban;
                        pSettings.GoogleYorumUrl = dto.GoogleYorumUrl;
                        pSettings.GunSonuRaporSaati = string.IsNullOrWhiteSpace(txtGunSonuSaat.Text) ? "20:00" : txtGunSonuSaat.Text.Trim();
                        pSettings.PatronTelefon = txtPatronTelefon.Text.Trim();
                        pSettings.GunSonuRaporAktif = chkGunSonuAktif.IsChecked == true;
                        pSettings.Save();

                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Firma ve bildirim ayarları başarıyla kaydedildi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        if (!await SessionHelper.CheckSession(response))
                        {
                            string errMsg = await response.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ayarlar kaydedilemedi: " + errMsg, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bağlantı hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null && NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
        }

        private async void btnGunSonuRaporGonder_Click(object sender, RoutedEventArgs e)
        {
            string tel = txtPatronTelefon.Text.Trim();
            if (string.IsNullOrWhiteSpace(tel))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen önce Patron Telefon Numarasını giriniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var (success, msg) = await Services.NotificationService.SendGunSonuRaporuAsync(tel);
            if (!success)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void btnTestSms_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Önce girili ayarları API'ye kaydedelim
                string selProvider = (cmbSmsProvider.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Netgsm";
                if (string.IsNullOrWhiteSpace(txtSmsUser.Text) || string.IsNullOrWhiteSpace(txtSmsPassword.Password))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Test SMS gönderebilmek için önce Kullanıcı Adı ve Şifre girmelisiniz.", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var smsDto = new Models.SmsSettingsDto
                {
                    SmsProvider = selProvider,
                    SmsHeader = txtSmsHeader.Text.Trim(),
                    SmsUser = txtSmsUser.Text.Trim(),
                    SmsPassword = txtSmsPassword.Password,
                    SmsApiUrlTemplate = txtSmsApiUrlTemplate.Text.Trim(),
                    AutoSmsOnCompleted = chkAutoSmsOnCompleted.IsChecked == true,
                    AutoSmsOnKabul = chkAutoSmsOnKabul.IsChecked == true
                };
                await Services.NotificationService.SaveSmsSettingsAsync(smsDto);

                string testPhone = txtTelefon.Text.Trim();
                if (string.IsNullOrWhiteSpace(testPhone) || testPhone.Length < 10)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen 'Telefon Numarası' kutusuna test SMS'inin gideceği kendi cep telefonunuzu yazın.", "Telefon Belirtin", MessageBoxButton.OK, MessageBoxImage.Information);
                    txtTelefon.Focus();
                    return;
                }

                string testMesaj = $"AlpSoft ERP: SMS entegrasyon test mesajidir. Saglayici: {selProvider}. Sistem basariyla calisiyor!";

                var (success, msg) = await Services.NotificationService.SendSmsAsync(testPhone, testMesaj);

                if (success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"✅ TEST BAŞARILI!\n\n{msg}\n\nSMS '{testPhone}' numarasına başarıyla iletildi.", "SMS Testi Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"❌ SMS GÖNDERİLEMEDİ:\n\n{msg}\n\nLütfen kullanıcı bilgilerinizi ve onaylı başlığınızı kontrol edin.", "SMS Testi Başarısız", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Test gönderiminde hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
