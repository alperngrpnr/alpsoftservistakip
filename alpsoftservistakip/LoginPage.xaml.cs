using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace alpsoftservistakip
{
    public partial class LoginPage : Page
    {

        private List<SavedUserAccount> _savedAccounts = new List<SavedUserAccount>();
        private bool _isLoginBusy = false;

        public LoginPage()
        {

            InitializeComponent();
            this.Loaded += LoginPage_Loaded;
        }

        private void LoginPage_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshSavedAccountsView();
        }

        private void UpdateTopTabState(bool showSavedTab)
        {
            if (btnTabKayitli != null)
            {
                btnTabKayitli.Content = global::alpsoftservistakip.Helpers.LocalizationService.T($"Kayıtlı Kullanıcılar ({_savedAccounts.Count})");
                btnTabKayitli.Background = showSavedTab
                    ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FFF5C721"))
                    : new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#252932"));
                btnTabKayitli.Foreground = showSavedTab
                    ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#13161C"))
                    : new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#94A3B8"));
            }

            if (btnTabYeniKullanici != null)
            {
                btnTabYeniKullanici.Background = !showSavedTab
                    ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FFF5C721"))
                    : new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#252932"));
                btnTabYeniKullanici.Foreground = !showSavedTab
                    ? new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#13161C"))
                    : new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#94A3B8"));
            }
        }

        private void RefreshSavedAccountsView()
        {
            _savedAccounts = SavedAccountsService.LoadAccounts();
            icKayitliHesaplar.ItemsSource = _savedAccounts;
            if (pnlKayitliBos != null) pnlKayitliBos.Visibility = _savedAccounts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (svKayitliHesaplar != null) svKayitliHesaplar.Visibility = _savedAccounts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            if (_savedAccounts.Count > 0)
            {
                ShowSavedAccountsPanel();
            }
            else
            {
                ShowClassicFormPanel(clearFields: false);
                if (!string.IsNullOrEmpty(Properties.Settings.Default.HatirlananEposta))
                {
                    txtUser.Text = Properties.Settings.Default.HatirlananEposta;
                    chkHatirla.IsChecked = true;
                    txtPass.Focus();
                }
                else
                {
                    chkHatirla.IsChecked = true;
                }
            }
        }

        private void ShowSavedAccountsPanel()
        {
            pnlKayitliHesaplar.Visibility = Visibility.Visible;
            pnlGirisFormu.Visibility = Visibility.Collapsed;
            if (pnlKayitliBos != null) pnlKayitliBos.Visibility = _savedAccounts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (svKayitliHesaplar != null) svKayitliHesaplar.Visibility = _savedAccounts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateTopTabState(showSavedTab: true);
            global::alpsoftservistakip.Helpers.LocalizationService.ApplyToTree(pnlKayitliHesaplar);
        }

        private void ShowClassicFormPanel(bool clearFields)
        {
            pnlKayitliHesaplar.Visibility = Visibility.Collapsed;
            pnlGirisFormu.Visibility = Visibility.Visible;
            btnHesaplaraDon.Visibility = _savedAccounts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateTopTabState(showSavedTab: false);

            if (clearFields)
            {
                txtUser.Text = string.Empty;
                txtPass.Password = string.Empty;
                txtPassVisible.Text = string.Empty;
                chkHatirla.IsChecked = true;
                txtFormBaslik.Text = _savedAccounts.Count > 0 ? "Yeni Kullanıcı Ekle" : "Kullanıcı Girişi";
                txtFormAltBaslik.Text = _savedAccounts.Count > 0 ? "Hızlı giriş listesine eklemek için hesap bilgilerinizi girin." : "Devam etmek için hesabınıza giriş yapın.";
                txtUser.Focus();
            }
            else
            {
                txtFormBaslik.Text = "Kullanıcı Girişi";
                txtFormAltBaslik.Text = "Devam etmek için hesabınıza giriş yapın.";
            }

            global::alpsoftservistakip.Helpers.LocalizationService.ApplyToTree(pnlGirisFormu);
        }

        private void BtnKullaniciEkle_Click(object sender, RoutedEventArgs e)
        {
            ShowClassicFormPanel(clearFields: true);
        }

        private void BtnHesaplaraDon_Click(object sender, RoutedEventArgs e)
        {
            ShowSavedAccountsPanel();
        }

        private void BtnSavedAccount_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is SavedUserAccount acc)
            {
                string pw = SavedAccountsService.DecryptPassword(acc);
                if (string.IsNullOrEmpty(pw))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        "Kayıtlı şifre okunamadı. Lütfen şifrenizi tekrar girin.",
                        "Bilgi",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    ShowClassicFormPanel(clearFields: true);
                    txtUser.Text = acc.Email;
                    txtPass.Focus();
                    return;
                }

                login(forceLogin: false, overrideEmail: acc.Email, overridePassword: pw, isQuickLogin: true);
            }
        }

        private void BtnRemoveAccount_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is SavedUserAccount acc)
            {
                var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"'{acc.DisplayName}' ({acc.Email}) hesabını hızlı giriş listesinden kaldırmak istiyor musunuz?",
                    "Hesabı Kaldır",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes) return;

                SavedAccountsService.RemoveAccount(acc.Email);
                RefreshSavedAccountsView();
            }
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            login();
        }

        private async void login(bool forceLogin = false, string overrideEmail = null, string overridePassword = null, bool isQuickLogin = false)
        {
            if (_isLoginBusy && !forceLogin) return;

            string email = !string.IsNullOrWhiteSpace(overrideEmail) ? overrideEmail.Trim() : txtUser.Text.Trim();
            string password = !string.IsNullOrEmpty(overridePassword)
                ? overridePassword
                : (isPasswordVisible ? txtPassVisible.Text : txtPass.Password);

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Tüm alanları doldur.");
                return;
            }

            _isLoginBusy = true;
            try
            {
                btnLogin.IsEnabled = false;
                if (pnlKayitliHesaplar != null) pnlKayitliHesaplar.IsEnabled = false;
                btnLogin.Content = "⏳ GİRİŞ YAPILIYOR...";
                if (pnlLoginLoading != null) pnlLoginLoading.Visibility = Visibility.Visible;

                SessionHelper.IsKickedOut = false;

                var client = Services.ApiClientFactory.Create();
                client.BaseAddress = new Uri(ApiConfig.Api);
                client.Timeout = TimeSpan.FromSeconds(30);

                var request = new LoginRequest
                {
                    Email = email,
                    Password = password,
                    ForceLogin = forceLogin,
                    DeviceType = "Desktop"
                };

                string json = JsonConvert.SerializeObject(request);

                var content = new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json");

                var response = await client.PostAsync(
                    $"{ApiConfig.Api}/Auth/login",
                    content);

                if (!response.IsSuccessStatusCode)
                {
                    if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                    string errorContent = await response.Content.ReadAsStringAsync();

                    // Başka cihazda açık kontrolü
                    if (errorContent.Contains("ALREADY_LOGGED_IN"))
                    {
                        var sonuc = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Bu hesap şu anda başka bir bilgisayarda aktif olarak açık gözüküyor.\n\nDiğer oturumu sonlandırıp bu bilgisayardan giriş yapmak istiyor musunuz?",
                            "Hesap Zaten Açık",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);

                        if (sonuc == MessageBoxResult.Yes)
                        {
                            login(forceLogin: true, overrideEmail: email, overridePassword: password, isQuickLogin: isQuickLogin);
                        }
                        return;
                    }

                    if (isQuickLogin && response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            "Kayıtlı şifre geçersiz veya değiştirilmiş. Lütfen yeni şifrenizle giriş yapın.",
                            "Giriş Başarısız",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        ShowClassicFormPanel(clearFields: true);
                        txtUser.Text = email;
                        txtPass.Focus();
                        return;
                    }

                    string errorMessage = errorContent;
                    if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        if (errorContent.Contains("Kullanıcı bulunamadı") || errorContent.Contains("Şifre hatalı"))
                        {
                            errorMessage = errorContent;
                        }
                        else
                        {
                            errorMessage = "E-posta veya şifre hatalı!";
                        }
                    }
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(errorMessage, "Giriş Başarısız", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool remember = isQuickLogin || chkHatirla.IsChecked == true;
                if (remember)
                {
                    Properties.Settings.Default.HatirlananEposta = email;
                }
                else
                {
                    Properties.Settings.Default.HatirlananEposta = string.Empty;
                }

                Properties.Settings.Default.Save();

                string responseJson =
                    await response.Content.ReadAsStringAsync();

                var result =
                    JsonConvert.DeserializeObject<LoginResponse>(
                        responseJson);

                if (result == null)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Sunucudan geçersiz cevap alındı.");
                    return;
                }

                if (remember)
                {
                    SavedAccountsService.SaveOrUpdateAccount(
                        !string.IsNullOrWhiteSpace(result.Email) ? result.Email : email,
                        result.FullName,
                        result.CompanyName,
                        result.Role,
                        password);
                }

                // JWT
                Class1.JwtToken = result.Token;

                // Kullanıcı Bilgileri
                Class1.AktifKullanici.ID = result.UserId;
                Class1.AktifKullanici.SirketID = result.CompanyId;
                Class1.AktifKullanici.AdSoyad = result.FullName;
                Class1.AktifKullanici.SirketAdi = !string.IsNullOrWhiteSpace(result.CompanyName) ? result.CompanyName : result.FullName;
                Class1.AktifKullanici.Email = !string.IsNullOrWhiteSpace(result.Email) ? result.Email : email;
                
                Class1.AktifKullanici.SirketTelefon = result.CompanyPhone;
                Class1.AktifKullanici.SirketAdres = result.CompanyAddress;
                Class1.AktifKullanici.VergiDairesi = result.TaxOffice;
                Class1.AktifKullanici.VergiNo = result.TaxNumber;
                Class1.AktifKullanici.LogoUrl = result.LogoUrl;

                // Stok Takibi lisans durumu (API'den geliyor)
                Class1.AktifKullanici.HasStokTakibi = result.HasStokTakibi;

                // Lisans kullanıcı limiti (API'den geliyor)
                Class1.AktifKullanici.MaxUsers = result.MaxUsers > 0 ? result.MaxUsers : 3;
                Class1.AktifKullanici.MaxBranches = result.MaxBranches > 0 ? result.MaxBranches : 1;

                // Rol kontrolü
                Class1.AktifKullanici.IsAdmin =
                    !string.IsNullOrWhiteSpace(result.Role) &&
                    result.Role.Equals(
                        "Admin",
                        StringComparison.OrdinalIgnoreCase);

                // Personel modül yetkileri (Admin için tüm yetkiler her zaman açıktır)
                Class1.AktifKullanici.Permissions = result.Permissions;

                // Çalışma Şubesi Seçimi
                try
                {
                    var branches = await alpsoftservistakip.Services.BranchService.GetBranchesAsync();
                    if (branches != null && branches.Count > 0)
                    {
                        // Varsayılan olarak şirketin kayıtlı Ana Merkez Şubesini ata
                        var merkezBranch = branches.FirstOrDefault(x => x.IsMerkez) ?? branches[0];
                        Class1.AktifSubeId = merkezBranch.BranchId;
                        Class1.AktifSubeAdi = merkezBranch.BranchName;

                        // Eğer birden fazla şube varsa hangi şubede işlem yapacağını sor
                        if (branches.Count > 1)
                        {
                            var subeWin = new SubeSecimWindow(isLoginMode: true);
                            subeWin.Owner = Window.GetWindow(this);
                            bool? dialogResult = subeWin.ShowDialog();
                            if (dialogResult != true || !subeWin.BranchSelected)
                            {
                                // Kullanıcı iptal etti veya pencereyi kapattı: Giriş yapma, sunucu oturumunu serbest bırak
                                try
                                {
                                    if (!string.IsNullOrEmpty(Class1.JwtToken))
                                    {
                                        using (var clientLogout = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                                        {
                                            clientLogout.Timeout = TimeSpan.FromSeconds(3);
                                            clientLogout.DefaultRequestHeaders.Authorization =
                                                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                                            await clientLogout.PostAsync($"{ApiConfig.Api}/Auth/cikis-yap", null);
                                        }
                                    }
                                }
                                catch { }

                                Class1.JwtToken = null;
                                Class1.AktifKullanici = new KullaniciModel();
                                Class1.Bilgi = Class1.AktifKullanici;
                                Class1.AktifSubeId = 0;
                                Class1.AktifSubeAdi = "Tüm Şubeler";
                                return;
                            }
                        }
                    }
                }
                catch { }

                Window3 win = new Window3();
                win.Show();

                var disKutu = Window.GetWindow(this) as LoginHostWindow;
                if (disKutu != null)
                {
                    disKutu.IsTransitioningToMainWindow = true;
                    try { disKutu.Close(); } catch { }
                }
                else
                {
                    try { Window.GetWindow(this)?.Close(); } catch { }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Giriş hatası:\n" + ex.Message);
            }
            finally
            {
                _isLoginBusy = false;
                btnLogin.IsEnabled = true;
                if (pnlKayitliHesaplar != null) pnlKayitliHesaplar.IsEnabled = true;
                btnLogin.Content = "GİRİŞ YAP";
                if (pnlLoginLoading != null) pnlLoginLoading.Visibility = Visibility.Collapsed;
            }
        }
        private void txtUser_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                txtPass.Focus();
                e.Handled = true;
            }
        }

        private void txtPass_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                login();
                e.Handled = true;
            }
        }

        private bool isPasswordVisible = false;

        private void btnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            isPasswordVisible = !isPasswordVisible;
            if (isPasswordVisible)
            {
                txtPassVisible.Text = txtPass.Password;
                txtPassVisible.Visibility = Visibility.Visible;
                txtPass.Visibility = Visibility.Collapsed;
                iconPassword.Text = "\uE18C"; // Crossed eye
            }
            else
            {
                txtPass.Password = txtPassVisible.Text;
                txtPass.Visibility = Visibility.Visible;
                txtPassVisible.Visibility = Visibility.Collapsed;
                iconPassword.Text = "\uE18B"; // Normal eye
            }
        }

        private void txtPass_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (!isPasswordVisible) txtPassVisible.Text = txtPass.Password;
        }

        private void txtPassVisible_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (isPasswordVisible) txtPass.Password = txtPassVisible.Text;
        }

        private void SifremiUnuttum_Click(object sender, MouseButtonEventArgs e)
        {
            // ForgotPasswordPage'e navigasyon
            NavigationService?.Navigate(new ForgotPasswordPage());
        }

        private void MailGonder(string aliciEmail, string dogrulamaKodu)
        {
            try
            {
                var fromAddress = new MailAddress("alpsoft41@gmail.com", "Alpsoft Yazılım");
                var toAddress = new MailAddress(aliciEmail);
                string subject = "Şifre Sıfırlama Doğrulama Kodu - ALPSOFT";

                string body = $@"
<div style='font-family: ""Segoe UI"", Tahoma, Geneva, Verdana, sans-serif; background-color: #F8F9FA; padding: 40px 20px; color: #333;'>
    <div style='max-width: 550px; margin: 0 auto; background-color: #FFFFFF; border-radius: 16px; overflow: hidden; border: 1px solid #E2E8F0; box-shadow: 0 10px 25px -5px rgba(0, 0, 0, 0.1);'>
        
        <!-- Header -->
        <div style='background: linear-gradient(135deg, #252B36 0%, #1A202C 100%); padding: 40px 30px; text-align: center;'>
            <h1 style='color: #FFFFFF; margin: 0; font-size: 32px; font-weight: 700; letter-spacing: 1px;'>ALPSOFT</h1>
            <p style='color: #A0AEC0; margin: 8px 0 0 0; font-size: 14px; text-transform: uppercase; letter-spacing: 2px;'>Servis Yönetim Platformu</p>
        </div>

        <!-- Content -->
        <div style='padding: 40px 30px;'>
            <h2 style='color: #2D3748; margin-top: 0; font-size: 22px;'>Şifre Sıfırlama</h2>
            <p style='font-size: 16px; line-height: 1.7; color: #4A5568;'>
                Merhaba,<br><br>
                Hesabınız için bir şifre sıfırlama talebi alındı. Aşağıdaki doğrulama kodunu kullanarak işleminize devam edebilirsiniz:
            </p>

            <!-- Verification Code Box -->
            <div style='background-color: #F1F5F9; border-left: 5px solid #E74C3C; border-radius: 4px; padding: 25px; text-align: center; margin: 30px 0;'>
                <span style='font-size: 40px; font-weight: 800; letter-spacing: 10px; color: #E74C3C;'>{dogrulamaKodu}</span>
            </div>

            <p style='font-size: 14px; color: #718096; margin-top: 25px;'>
                Bu kod 10 dakika içerisinde geçerliliğini yitirecektir. Eğer bu talebi siz oluşturmadıysanız, lütfen bu e-postayı dikkate almayın.
            </p>
        </div>

        <!-- Footer -->
        <div style='background-color: #F7FAFC; padding: 20px; text-align: center; border-top: 1px solid #EDF2F7;'>
            <p style='font-size: 12px; color: #A0AEC0; margin: 0;'>© {DateTime.Now.Year} AlpSoft. Tüm hakları saklıdır.</p>
        </div>
    </div>
</div>";

                var smtp = new SmtpClient
                {
                    Host = "smtp.gmail.com",
                    Port = 587,
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(fromAddress.Address, "nfckqcrgsbmcsoif")
                };

                using (var message = new MailMessage(fromAddress, toAddress) { Subject = subject, Body = body, IsBodyHtml = true })
                {
                    smtp.Send(message);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(ex.ToString());
            }
        }

        // ================= DEMO METOTLARI =================
        private void btnDemo_Click(object sender, RoutedEventArgs e)
        {
            GridDemoPopup.Visibility = Visibility.Visible;
            txtDemoName.Focus();
        }

        private void btnDemoIptal_Click(object sender, RoutedEventArgs e)
        {
            GridDemoPopup.Visibility = Visibility.Collapsed;
            txtDemoName.Clear();
            txtDemoPhone.Clear();
        }

        private void txtDemoName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                txtDemoPhone.Focus();
                e.Handled = true;
            }
        }

        private void txtDemoPhone_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                btnDemoBasla_Click(btnDemoBasla, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private void txtDemoPhone_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Sadece rakam, +, boşluk, tire ve parantez girişine izin ver
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, @"^[0-9\+\-\s\(\)]+$");
        }

        private async void btnDemoBasla_Click(object sender, RoutedEventArgs e)
        {
            string isim = txtDemoName.Text?.Trim();
            if (string.IsNullOrWhiteSpace(isim))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen adınızı ve soyadınızı girin.", "Ad Soyad Zorunlu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDemoName.Focus();
                return;
            }

            string tel = txtDemoPhone.Text?.Trim();
            if (string.IsNullOrWhiteSpace(tel))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen telefon numaranızı girin. Demo sürümünü deneyebilmek için telefon numarası zorunludur.", "Telefon Numarası Zorunlu", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDemoPhone.Focus();
                return;
            }

            string digitsOnly = System.Text.RegularExpressions.Regex.Replace(tel, @"\D", "");
            if (digitsOnly.Length < 10)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir telefon numarası girin (en az 10 hane olmalıdır).\nÖrn: 05xx xxx xx xx", "Geçersiz Telefon Numarası", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDemoPhone.Focus();
                return;
            }

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.Timeout = TimeSpan.FromSeconds(15);

                    // 1. Audit kaydı API üzerinden yapılır

                    // Ayrıca API'ye de bildir
                    try
                    {
                        var dto = new DemoLoginDto { Name = isim, PhoneNumber = tel };
                        string demoAuditJson = JsonConvert.SerializeObject(dto);
                        var demoAuditContent = new StringContent(demoAuditJson, Encoding.UTF8, "application/json");
                        await client.PostAsync("DemoLogin/demo-login", demoAuditContent);
                    }
                    catch { }

                    // 2. Önce Auth/demo-login endpoint'ini dene
                    LoginResponse result = null;
                    try
                    {
                        var dto = new DemoLoginDto { Name = isim, PhoneNumber = tel };
                        string demoJson = JsonConvert.SerializeObject(dto);
                        var demoContent = new StringContent(demoJson, Encoding.UTF8, "application/json");
                        var responseDemo = await client.PostAsync("Auth/demo-login", demoContent);
                        if (responseDemo.IsSuccessStatusCode)
                        {
                            string responseJson = await responseDemo.Content.ReadAsStringAsync();
                            result = JsonConvert.DeserializeObject<LoginResponse>(responseJson);
                        }
                    }
                    catch { }

                    // 3. Eğer Auth/demo-login bulunamadıysa veya token dönmediyse, demo kullanıcısı ile oturum aç
                    if (result == null || string.IsNullOrEmpty(result.Token))
                    {
                        var demoLoginReq = new LoginRequest
                        {
                            Email = "alpsoft41@gmail.com",
                            Password = "1234",
                            ForceLogin = true,
                            DeviceType = "Desktop"
                        };
                        string loginJson = JsonConvert.SerializeObject(demoLoginReq);
                        var loginContent = new StringContent(loginJson, Encoding.UTF8, "application/json");

                        var responseAuth = await client.PostAsync("Auth/login", loginContent);
                        if (responseAuth.IsSuccessStatusCode)
                        {
                            string responseJson = await responseAuth.Content.ReadAsStringAsync();
                            result = JsonConvert.DeserializeObject<LoginResponse>(responseJson);
                        }
                    }

                    if (result != null && !string.IsNullOrEmpty(result.Token))
                    {
                        Class1.JwtToken = result.Token;
                        Class1.AktifKullanici.ID = result.UserId;
                        Class1.AktifKullanici.SirketID = result.CompanyId;
                        Class1.AktifKullanici.AdSoyad = !string.IsNullOrWhiteSpace(isim) ? isim : result.FullName;
                        Class1.AktifKullanici.SirketAdi = !string.IsNullOrWhiteSpace(result.CompanyName) 
                            ? result.CompanyName 
                            : (!string.IsNullOrWhiteSpace(isim) ? isim + " TEKNİK SERVİS" : "DEMO TEKNİK SERVİS");
                        Class1.AktifKullanici.Email = !string.IsNullOrWhiteSpace(result.Email) ? result.Email : "demo@teknikservis.com";
                        Class1.AktifKullanici.Telefon = tel;
                        Class1.AktifKullanici.HasStokTakibi = true;
                        Class1.AktifKullanici.MaxUsers = result.MaxUsers > 0 ? result.MaxUsers : 99;
                        Class1.AktifKullanici.IsAdmin = true;
                    }
                    else
                    {
                        Class1.AktifKullanici.ID = -1;
                        Class1.AktifKullanici.SirketID = -1;
                        Class1.AktifKullanici.AdSoyad = isim;
                        Class1.AktifKullanici.SirketAdi = !string.IsNullOrWhiteSpace(isim) ? isim + " TEKNİK SERVİS" : "DEMO TEKNİK SERVİS";
                        Class1.AktifKullanici.Email = "demo@teknikservis.com";
                        Class1.AktifKullanici.Telefon = tel;
                        Class1.AktifKullanici.HasStokTakibi = true;
                        Class1.AktifKullanici.MaxUsers = 99;
                        Class1.AktifKullanici.IsAdmin = true;
                    }
                }
            }
            catch
            {
                Class1.AktifKullanici.ID = -1;
                Class1.AktifKullanici.SirketID = -1;
                Class1.AktifKullanici.AdSoyad = isim;
                Class1.AktifKullanici.Telefon = tel;
                Class1.AktifKullanici.HasStokTakibi = true;
                Class1.AktifKullanici.MaxUsers = 99;
                Class1.AktifKullanici.IsAdmin = true;
            }

            GridDemoPopup.Visibility = Visibility.Collapsed;

            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Hoş geldiniz, {isim}!\nDemo sürümüne başarıyla giriş yaptınız. Uygulama özelliklerini test edebilirsiniz.",
                "Demo Giriş Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);

            // Çalışma Şubesi Seçimi
            try
            {
                var branches = await alpsoftservistakip.Services.BranchService.GetBranchesAsync();
                if (branches != null && branches.Count > 0)
                {
                    var merkezBranch = branches.FirstOrDefault(x => x.IsMerkez) ?? branches[0];
                    Class1.AktifSubeId = merkezBranch.BranchId;
                    Class1.AktifSubeAdi = merkezBranch.BranchName;

                    if (branches.Count > 1)
                    {
                        var subeWin = new SubeSecimWindow(isLoginMode: true);
                        subeWin.Owner = Window.GetWindow(this);
                        bool? dialogResult = subeWin.ShowDialog();
                        if (dialogResult != true || !subeWin.BranchSelected)
                        {
                            Class1.JwtToken = null;
                            Class1.AktifKullanici = new KullaniciModel();
                            Class1.Bilgi = Class1.AktifKullanici;
                            Class1.AktifSubeId = 0;
                            Class1.AktifSubeAdi = "Tüm Şubeler";
                            return;
                        }
                    }
                }
            }
            catch { }

            Window3 win = new Window3();
            win.Show();

            var disKutu = Window.GetWindow(this) as LoginHostWindow;
            if (disKutu != null)
            {
                disKutu.IsTransitioningToMainWindow = true;
                disKutu.Close();
            }
            else
            {
                Window.GetWindow(this)?.Close();
            }
        }

        private void BtnGitKayitOl_Click(object sender, MouseButtonEventArgs e)
        {
            // Kayıt ol sayfasına akıcı geçiş
            NavigationService?.Navigate(new RegisterPage());
        }
    }
}
