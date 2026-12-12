using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;
using Microsoft.Maui.Controls.Shapes;

namespace alpsoftservistakip_Phone_;

public partial class LoginPage : ContentPage
{
    private readonly ApiService _apiService;
    private readonly BiometricService _biometricService;
    private bool _sifreGizli = true;
    private bool _initialAppearingDone = false;
    private bool _isAuthenticating = false;
    private List<SavedMobileAccount> _savedAccounts = new();

    public LoginPage(ApiService apiService, BiometricService biometricService)
    {
        InitializeComponent();
        _apiService = apiService;
        _biometricService = biometricService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            UpdateLanguageButtons();

            // GlassModal kapatıldığında OnAppearing tekrar tetiklenir; aktif giriş/form durumunu sıfırlama
            if (_initialAppearingDone)
            {
                LocalizationService.LocalizePage(this);
                return;
            }
            _initialAppearingDone = true;

            RefreshSavedAccountsUi();
            LocalizationService.LocalizePage(this);

            await CheckBiometricAvailabilityAsync();
            if (Window != null && Handler != null)
                _ = CheckUpdateSilentlyAsync();
        }
        catch { }
    }

    private void RefreshSavedAccountsUi()
    {
        _savedAccounts = SavedAccountsService.LoadAccounts();
        BuildSavedAccountCards();

        if (_savedAccounts.Count > 0)
        {
            ShowSavedAccountsPanel();
        }
        else
        {
            ShowFormPanel(clearFields: false);
            try
            {
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    try
                    {
                        var savedEmail = await SecureStorage.Default.GetAsync(AppSession.EMAIL_KEY);
                        if (!string.IsNullOrWhiteSpace(savedEmail) && string.IsNullOrWhiteSpace(txtEmail.Text))
                            txtEmail.Text = savedEmail;
                    }
                    catch { }
                });
            }
            catch { }
        }
    }

    private void BuildSavedAccountCards()
    {
        pnlHesapKartlari.Children.Clear();
        foreach (var acc in _savedAccounts)
        {
            var cardGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 12,
                Padding = new Thickness(12, 11)
            };

            var avatar = new Border
            {
                WidthRequest = 44,
                HeightRequest = 44,
                BackgroundColor = Color.FromArgb("#26FFD026"),
                Stroke = new SolidColorBrush(Color.FromArgb("#FFD026")),
                StrokeThickness = 1.3,
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                VerticalOptions = LayoutOptions.Center,
                Content = new Label
                {
                    Text = acc.Initials,
                    TextColor = Color.FromArgb("#FFD026"),
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };
            cardGrid.Add(avatar, 0, 0);

            var infoStack = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center
            };

            var topRow = new HorizontalStackLayout { Spacing = 8 };
            topRow.Children.Add(new Label
            {
                Text = acc.DisplayName,
                TextColor = Colors.White,
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaximumWidthRequest = 175
            });
            topRow.Children.Add(new Border
            {
                BackgroundColor = Color.FromArgb("#26FFD026"),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Padding = new Thickness(7, 2),
                VerticalOptions = LayoutOptions.Center,
                Content = new Label
                {
                    Text = LocalizationService.T(acc.RoleBadge),
                    TextColor = Color.FromArgb("#FFD026"),
                    FontSize = 10,
                    FontAttributes = FontAttributes.Bold
                }
            });

            infoStack.Children.Add(topRow);
            infoStack.Children.Add(new Label
            {
                Text = acc.Subtitle,
                TextColor = Color.FromArgb("#94A3B8"),
                FontSize = 12,
                LineBreakMode = LineBreakMode.TailTruncation
            });
            cardGrid.Add(infoStack, 1, 0);

            cardGrid.Add(new Label
            {
                Text = "→",
                TextColor = Color.FromArgb("#FFD026"),
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                VerticalOptions = LayoutOptions.Center
            }, 2, 0);

            var btnRemove = new Button
            {
                Text = "✕",
                TextColor = Color.FromArgb("#64748B"),
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                WidthRequest = 36,
                HeightRequest = 36,
                MinimumWidthRequest = 36,
                MinimumHeightRequest = 36,
                Padding = 0,
                VerticalOptions = LayoutOptions.Center
            };
            var captured = acc;
            btnRemove.Clicked += async (_, _) => await RemoveSavedAccountAsync(captured);
            cardGrid.Add(btnRemove, 3, 0);

            var cardBorder = new Border
            {
                BackgroundColor = Color.FromArgb("#14FFFFFF"),
                Stroke = new SolidColorBrush(Color.FromArgb("#33FFFFFF")),
                StrokeThickness = 1.1,
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = cardGrid
            };
            cardBorder.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await QuickLoginAccountAsync(captured))
            });

            pnlHesapKartlari.Children.Add(cardBorder);
        }
    }

    private void ShowSavedAccountsPanel()
    {
        pnlKayitliHesaplar.IsVisible = true;
        pnlGirisFormu.IsVisible = false;
        LocalizationService.LocalizeElement(pnlKayitliHesaplar);
    }

    private void ShowFormPanel(bool clearFields)
    {
        pnlKayitliHesaplar.IsVisible = false;
        pnlGirisFormu.IsVisible = true;
        btnHesaplaraDon.IsVisible = _savedAccounts.Count > 0;
        if (clearFields)
        {
            txtEmail.Text = string.Empty;
            txtSifre.Text = string.Empty;
            chkBeniHatirla.IsChecked = true;
        }
        LocalizationService.LocalizeElement(pnlGirisFormu);
    }

    private void BtnKullaniciEkle_Clicked(object? sender, EventArgs e)
    {
        HideHata();
        ShowFormPanel(clearFields: true);
        txtEmail.Focus();
    }

    private void BtnHesaplaraDon_Clicked(object? sender, EventArgs e)
    {
        HideHata();
        ShowSavedAccountsPanel();
    }

    private async Task QuickLoginAccountAsync(SavedMobileAccount account)
    {
        var pw = await SavedAccountsService.GetPasswordAsync(account.Email);
        if (string.IsNullOrEmpty(pw))
        {
            ShowHata(LocalizationService.T("Kayıtlı şifre okunamadı. Lütfen şifrenizi tekrar girin."));
            ShowFormPanel(clearFields: true);
            txtEmail.Text = account.Email;
            txtSifre.Focus();
            return;
        }

        await DoLoginAsync(forceLogin: false, overrideEmail: account.Email, overridePassword: pw, isQuickLogin: true);
    }

    private async Task RemoveSavedAccountAsync(SavedMobileAccount account)
    {
        var msgTemplate = LocalizationService.T("Bu kayıtlı hesabı cihazdan kaldırmak istiyor musunuz?");
        bool onay = await GlassModal.ConfirmAsync(
            this,
            "Hesabı Kaldır",
            $"{account.DisplayName} ({account.Email})\n\n{msgTemplate}",
            "Evet",
            "İptal");
        if (!onay) return;

        await SavedAccountsService.RemoveAccountAsync(account.Email);
        RefreshSavedAccountsUi();
        LocalizationService.LocalizePage(this);
    }

    private void UpdateLanguageButtons()
    {
        if (btnLoginLangTr == null || btnLoginLangEn == null || btnLoginLangDe == null || btnLoginLangSq == null || btnLoginLangPl == null) return;
        var cur = LocalizationService.CurrentLang;
        void StylePill(Button b, bool active)
        {
            b.BackgroundColor = Color.FromArgb(active ? "#FFD026" : "#18FFFFFF");
            b.TextColor = Color.FromArgb(active ? "#0B0F17" : "#CBD5E1");
        }
        StylePill(btnLoginLangTr, cur == "tr");
        StylePill(btnLoginLangEn, cur == "en");
        StylePill(btnLoginLangDe, cur == "de");
        StylePill(btnLoginLangSq, cur == "sq");
        StylePill(btnLoginLangPl, cur == "pl");
    }

    private void BtnLoginLang_Clicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string lang)
        {
            LocalizationService.SetLanguage(lang);
            UpdateLanguageButtons();
            BuildSavedAccountCards();
            LocalizationService.LocalizePage(this);
        }
    }

    private async Task CheckUpdateSilentlyAsync()
    {
        try
        {
            if (Window == null || Handler == null || _isAuthenticating) return;
            var services = Handler?.MauiContext?.Services ?? IPlatformApplication.Current?.Services;
            var updater = services?.GetService<AppUpdateService>();
            if (updater != null && Window != null && Handler != null && !_isAuthenticating)
                await updater.CheckAndPromptAsync(this, silentIfLatest: true);
        }
        catch { }
    }

    private async Task CheckBiometricAvailabilityAsync()
    {
        try
        {
            if (_isAuthenticating) return;

            bool hasSavedToken = await AppSession.TryLoadSavedTokenAsync();
            if (!hasSavedToken || _isAuthenticating) return;

            string checkedToken = AppSession.Token;
            bool tokenValid = await _apiService.SessionCheckAsync(checkedToken);
            if (!tokenValid)
            {
                // Kullanıcı bu sırada yeni oturum açtıysa yeni oturumu ASLA silme
                if (!_isAuthenticating && string.Equals(AppSession.Token, checkedToken, StringComparison.Ordinal))
                    await AppSession.LogoutAsync();
                return;
            }

            if (_isAuthenticating || !string.Equals(AppSession.Token, checkedToken, StringComparison.Ordinal))
                return;

            bool isBiometricEnabled = await AppSession.IsBiometricEnabledAsync();
            bool isBiometricAvailable = await _biometricService.IsBiometricAvailableAsync();

            if (isBiometricEnabled && isBiometricAvailable)
                biometricCard.IsVisible = true;
        }
        catch { }
    }

    private async void btnBiyometrik_Clicked(object? sender, EventArgs e)
        => await TriggerBiometricLoginAsync();

    private async Task TriggerBiometricLoginAsync()
    {
        if (_isAuthenticating) return;
        _isAuthenticating = true;
        SetLoading(true);
        try
        {
            var (success, message) = await _biometricService.AuthenticateAsync();
            if (success)
            {
                string checkedToken = AppSession.Token;
                bool tokenValid = await _apiService.SessionCheckAsync(checkedToken);
                if (tokenValid)
                    await GotoMainPageAsync();
                else
                {
                    if (string.Equals(AppSession.Token, checkedToken, StringComparison.Ordinal))
                        await AppSession.LogoutAsync();
                    ShowHata("Oturum süresi dolmuş. Lütfen şifrenizle tekrar giriş yapın.");
                }
            }
            else
            {
                ShowHata(message);
            }
        }
        finally
        {
            _isAuthenticating = false;
            SetLoading(false);
        }
    }

    private void btnSifreGoster_Clicked(object? sender, EventArgs e)
    {
        _sifreGizli = !_sifreGizli;
        txtSifre.IsPassword = _sifreGizli;
        btnSifreGoster.TextColor = _sifreGizli ? Color.FromArgb("#64748B") : Color.FromArgb("#FFD026");
    }

    private async void btnGiris_Clicked(object? sender, EventArgs e)
        => await DoLoginAsync(forceLogin: false);

    private async Task DoLoginAsync(bool forceLogin, string? overrideEmail = null, string? overridePassword = null, bool isQuickLogin = false)
    {
        HideHata();
        string email = !string.IsNullOrWhiteSpace(overrideEmail) ? overrideEmail.Trim() : (txtEmail.Text?.Trim() ?? string.Empty);
        string sifre = !string.IsNullOrEmpty(overridePassword) ? overridePassword : (txtSifre.Text ?? string.Empty);

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(sifre))
        {
            ShowHata("Lütfen e-posta ve şifrenizi giriniz.");
            return;
        }

        _isAuthenticating = true;
        SetLoading(true);
        try
        {
            var (success, data, error) = await _apiService.LoginAsync(email, sifre, forceLogin);

            if (success && data != null)
            {
                await AppSession.SaveSessionAsync(data);
                bool remember = isQuickLogin || chkBeniHatirla.IsChecked;
                if (remember)
                {
                    var normalizedEmail = !string.IsNullOrWhiteSpace(data.Email) ? data.Email : email;
                    try { await SecureStorage.Default.SetAsync(AppSession.EMAIL_KEY, normalizedEmail); } catch { }
                    await SavedAccountsService.SaveOrUpdateAccountAsync(
                        normalizedEmail,
                        data.FullName,
                        data.CompanyName,
                        data.Role,
                        sifre);
                    if (await _biometricService.IsBiometricAvailableAsync())
                        await AppSession.SetBiometricEnabledAsync(true);
                }
                await GotoMainPageAsync();
                return;
            }

            if (!forceLogin &&
                (error.Contains("ALREADY_LOGGED_IN", StringComparison.OrdinalIgnoreCase) ||
                 error.Contains("session", StringComparison.OrdinalIgnoreCase) ||
                 error.Contains("aktif", StringComparison.OrdinalIgnoreCase)))
            {
                SetLoading(false);
                bool isMobileSlotConflict = error.Contains("ALREADY_LOGGED_IN_MOBILE", StringComparison.OrdinalIgnoreCase);
                string modalTitle = isMobileSlotConflict ? "Mobil Oturum Açık" : "Aktif Oturum Bulundu";
                string modalMsg = isMobileSlotConflict
                    ? "Bu hesabın mobil oturumu başka bir telefonda (veya az önce kapatılan oturumda) açık görünüyor. Mobil oturumu bu telefona almak ister misiniz?\n\n(Bilgisayar oturumunuz etkilenmez.)"
                    : "Bu hesap şu anda bilgisayarda açık görünüyor ve hesapta mobil eşzamanlı kullanım izni aktif değil. Bilgisayar oturumunu kapatıp bu telefona geçmek ister misiniz?";

                bool devral = await GlassModal.ConfirmAsync(this,
                    modalTitle,
                    modalMsg,
                    "Evet, Giriş Yap",
                    "İptal");

                if (devral)
                    await DoLoginAsync(forceLogin: true, overrideEmail: email, overridePassword: sifre, isQuickLogin: isQuickLogin);
                return;
            }

            if (isQuickLogin &&
                (error.Contains("hatalı", StringComparison.OrdinalIgnoreCase) ||
                 error.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase) ||
                 error.Contains("401", StringComparison.OrdinalIgnoreCase) ||
                 error.Contains("geçersiz", StringComparison.OrdinalIgnoreCase)))
            {
                ShowHata(LocalizationService.T("Kayıtlı şifre geçersiz veya değiştirilmiş. Lütfen yeni şifrenizle giriş yapın."));
                ShowFormPanel(clearFields: true);
                txtEmail.Text = email;
                txtSifre.Focus();
                return;
            }

            ShowHata(string.IsNullOrWhiteSpace(error) ? "Giriş yapılamadı." : error);
        }
        finally
        {
            _isAuthenticating = false;
            SetLoading(false);
        }
    }

    private async void OnSifremiUnuttum_Tapped(object? sender, TappedEventArgs e)
    {
        var emailForm = await GlassModal.FormAsync(this, "Şifre Sıfırlama (1/2)", new[]
        {
            new GlassModal.GlassFormField
            {
                Key = "email",
                Label = "Kayıtlı E-posta Adresi",
                Placeholder = "ornek@firma.com",
                InitialValue = txtEmail.Text?.Trim() ?? "",
                Keyboard = Keyboard.Email,
                IsRequired = true
            }
        }, "Doğrulama Kodu Gönder", "İptal", "E-posta adresinize 6 haneli doğrulama kodu gönderilecektir.");

        if (emailForm == null) return;
        var email = emailForm["email"].Trim().ToLowerInvariant();

        SetLoading(true);
        var (sendOk, _, sendErr) = await _apiService.PostAsync<object, object>("Auth/send-reset-code", new { Email = email });
        SetLoading(false);

        if (!sendOk)
        {
            await GlassModal.AlertAsync(this, "Hata", string.IsNullOrWhiteSpace(sendErr) ? "Doğrulama kodu gönderilemedi." : sendErr, "Tamam");
            return;
        }

        var resetForm = await GlassModal.FormAsync(this, "Şifre Sıfırlama (2/2)", new[]
        {
            new GlassModal.GlassFormField
            {
                Key = "code",
                Label = "6 Haneli Doğrulama Kodu",
                Placeholder = "E-postanıza gelen kod",
                Keyboard = Keyboard.Numeric,
                IsRequired = true
            },
            new GlassModal.GlassFormField
            {
                Key = "pass1",
                Label = "Yeni Şifre",
                Placeholder = "En az 6 karakter",
                IsPassword = true,
                IsRequired = true
            },
            new GlassModal.GlassFormField
            {
                Key = "pass2",
                Label = "Yeni Şifre (Tekrar)",
                Placeholder = "Yeni şifreyi tekrar girin",
                IsPassword = true,
                IsRequired = true
            }
        }, "Şifreyi Güncelle", "İptal", $"{email} adresine gönderilen kodu ve yeni şifrenizi girin.");

        if (resetForm == null) return;

        var code = resetForm["code"].Trim();
        var pass1 = resetForm["pass1"];
        var pass2 = resetForm["pass2"];

        if (pass1.Length < 6)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Yeni şifre en az 6 karakter olmalıdır.", "Tamam");
            return;
        }

        if (pass1 != pass2)
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Girdiğiniz şifreler birbiriyle eşleşmiyor.", "Tamam");
            return;
        }

        SetLoading(true);
        try
        {
            var (verOk, _, verErr) = await _apiService.PostAsync<object, object>("Auth/verify-reset-code", new { Email = email, Code = code });
            if (!verOk)
            {
                await GlassModal.AlertAsync(this, "Hata", string.IsNullOrWhiteSpace(verErr) ? "Doğrulama kodu geçersiz." : verErr, "Tamam");
                return;
            }

            var hashBytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(pass1));
            var passHash = Convert.ToHexString(hashBytes).ToLowerInvariant();

            var (resOk, _, resErr) = await _apiService.PostAsync<object, object>("Auth/reset-password", new
            {
                Email = email,
                Code = code,
                PasswordHash = passHash
            });

            if (resOk)
            {
                txtEmail.Text = email;
                txtSifre.Text = string.Empty;
                await GlassModal.AlertAsync(this, "Başarılı", "Şifreniz başarıyla güncellendi. Yeni şifrenizle giriş yapabilirsiniz.", "Tamam");
            }
            else
            {
                await GlassModal.AlertAsync(this, "Hata", string.IsNullOrWhiteSpace(resErr) ? "Şifre güncellenemedi." : resErr, "Tamam");
            }
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async Task GotoMainPageAsync()
    {
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                try
                {
                    var services = Handler?.MauiContext?.Services ?? IPlatformApplication.Current!.Services;
                    var shell = services.GetRequiredService<AppShell>();
                    if (Application.Current?.Windows.Count > 0)
                        Application.Current.Windows[0].Page = shell;
                }
                catch (Exception ex)
                {
                    if (Window != null)
                        await GlassModal.AlertAsync(this, "Ana Ekran Hatası", ex.Message, "Tamam");
                }
            });
        }
        catch { }
    }

    private void SetLoading(bool isLoading)
    {
        btnGiris.IsVisible = !isLoading;
        pnlKayitliHesaplar.IsEnabled = !isLoading;
        pnlKayitliHesaplar.Opacity = isLoading ? 0.6 : 1.0;
        loadingIndicator.IsVisible = isLoading;
        loadingIndicator.IsRunning = isLoading;
        btnBiyometrik.IsEnabled = !isLoading;
    }

    private void ShowHata(string mesaj)
    {
        lblHata.Text = mesaj;
        pnlHata.IsVisible = true;
    }

    private void HideHata()
    {
        pnlHata.IsVisible = false;
        lblHata.Text = string.Empty;
    }
}
