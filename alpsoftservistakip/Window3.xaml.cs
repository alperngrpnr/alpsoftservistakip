using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
namespace alpsoftservistakip
{
    public partial class Window3 : Window
    {
        private System.Windows.Threading.DispatcherTimer _sessionTimer;
        private bool _isLoggingOut = false;

        private async void btnMinimize_Click(object sender, RoutedEventArgs e)
        {
            await AnimateWindowOut();
            this.WindowState = WindowState.Minimized;
            ResetWindowAnimation();
        }

        private void btnMaximize_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
                this.WindowState = WindowState.Normal;
            else
                this.WindowState = WindowState.Maximized;

            UpdateMaximizeIcon();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            CikisiGerceklestir();
        }

        private Task AnimateWindowOut()
        {
            var tcs = new TaskCompletionSource<bool>();
            
            var opacityAnim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
            opacityAnim.EasingFunction = new CubicEase() { EasingMode = EasingMode.EaseIn };
            
            if (RootGrid.RenderTransform is TransformGroup group)
            {
                var scaleTransform = group.Children[0] as ScaleTransform;
                var translateTransform = group.Children[1] as TranslateTransform;

                if (scaleTransform != null && translateTransform != null)
                {
                    var scaleAnim = new DoubleAnimation(1, 0.95, TimeSpan.FromMilliseconds(200));
                    scaleAnim.EasingFunction = new CubicEase() { EasingMode = EasingMode.EaseIn };

                    var translateAnim = new DoubleAnimation(0, 15, TimeSpan.FromMilliseconds(200));
                    translateAnim.EasingFunction = new CubicEase() { EasingMode = EasingMode.EaseIn };
                    
                    scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                    scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
                    translateTransform.BeginAnimation(TranslateTransform.YProperty, translateAnim);
                }
            }

            opacityAnim.Completed += (s, ev) => tcs.SetResult(true);
            this.BeginAnimation(Window.OpacityProperty, opacityAnim);

            return tcs.Task;
        }

        private void ResetWindowAnimation()
        {
            this.BeginAnimation(Window.OpacityProperty, null);
            this.Opacity = 1;
            
            if (RootGrid.RenderTransform is TransformGroup group)
            {
                var scaleTransform = group.Children[0] as ScaleTransform;
                var translateTransform = group.Children[1] as TranslateTransform;

                if (scaleTransform != null && translateTransform != null)
                {
                    scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    translateTransform.BeginAnimation(TranslateTransform.YProperty, null);
                    
                    scaleTransform.ScaleX = 1;
                    scaleTransform.ScaleY = 1;
                    translateTransform.Y = 0;
                }
            }
        }

        private void UpdateWinLangPills()
        {
            if (btnWinLangTr == null || btnWinLangEn == null || btnWinLangDe == null || btnWinLangSq == null || btnWinLangPl == null) return;
            string cur = Helpers.LocalizationService.CurrentLang;
            Action<Button, bool> style = (btn, active) =>
            {
                btn.Background = active ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026")) : Brushes.Transparent;
                btn.Foreground = active ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            };
            style(btnWinLangTr, cur == "tr");
            style(btnWinLangEn, cur == "en");
            style(btnWinLangDe, cur == "de");
            style(btnWinLangSq, cur == "sq");
            style(btnWinLangPl, cur == "pl");
        }

        private void BtnWinLang_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            string lang = btn?.Tag as string;
            if (!string.IsNullOrWhiteSpace(lang))
            {
                Helpers.LocalizationService.SetLanguage(lang);
                UpdateWinLangPills();
            }
        }

        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                if (e.ClickCount == 2)
                {
                    btnMaximize_Click(sender, new RoutedEventArgs());
                    return;
                }
                this.DragMove();
            }
        }



        public Window3()
        {
            InitializeComponent();
            try
            {
                var ver = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                if (ver != null && txtSidebarVersion != null)
                    txtSidebarVersion.Text = $"v{ver.Major}.{ver.Minor}.{ver.Build} Stable";
            }
            catch { }
            UpdateMaximizeIcon();
            UpdateWinLangPills();
            Helpers.LocalizationService.LanguageChanged += _ => Dispatcher.BeginInvoke(new Action(UpdateWinLangPills));
            this.Loaded += Window3_Loaded;

            // Personel Yönetimi butonu menüde her zaman görünür, yetki kontrolü tıklamada yapılır

            // Session kontrol zamanlayıcısını başlat (Her 10 saniyede bir kalp atışı)
            _sessionTimer = new System.Windows.Threading.DispatcherTimer();
            _sessionTimer.Interval = TimeSpan.FromSeconds(10);
            _sessionTimer.Tick += SessionTimer_Tick;
            _sessionTimer.Start();

            InitMusteriOnayListener();
            InitGunSonuAutoTimer();
        }

        private System.Windows.Threading.DispatcherTimer _gunSonuTimer;
        private bool _gunSonuChecking = false;

        private void InitGunSonuAutoTimer()
        {
            _gunSonuTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(45)
            };
            _gunSonuTimer.Tick += async (s, e) => await CheckAutoGunSonuAsync();
            _gunSonuTimer.Start();
        }

        private async Task SyncGunSonuSettingsAsync()
        {
            try
            {
                using (var client = Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(Helpers.ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var res = await client.GetAsync("Settings/company");
                    if (res.IsSuccessStatusCode)
                    {
                        var json = await res.Content.ReadAsStringAsync();
                        var comp = JsonConvert.DeserializeObject<CompanySettingsDto>(json);
                        if (comp != null)
                        {
                            var p = PatronRaporSettings.Load();
                            if (!string.IsNullOrWhiteSpace(comp.PatronTelefon)) p.PatronTelefon = comp.PatronTelefon;
                            if (!string.IsNullOrWhiteSpace(comp.GunSonuRaporSaati)) p.GunSonuRaporSaati = comp.GunSonuRaporSaati;
                            p.GunSonuRaporAktif = comp.GunSonuRaporAktif;
                            p.Save();
                        }
                    }
                }
            }
            catch { }
        }

        private async Task CheckAutoGunSonuAsync()
        {
            if (_gunSonuChecking || _isExiting) return;
            _gunSonuChecking = true;
            try
            {
                var p = PatronRaporSettings.Load();
                if (!p.GunSonuRaporAktif) return;

                string todayKey = DateTime.Today.ToString("yyyy-MM-dd");
                if (p.LastGunSonuSentDate == todayKey) return;

                if (!TimeSpan.TryParse(string.IsNullOrWhiteSpace(p.GunSonuRaporSaati) ? "20:00" : p.GunSonuRaporSaati.Trim(), out var targetTime))
                    targetTime = new TimeSpan(20, 0, 0);

                if (DateTime.Now.TimeOfDay < targetTime) return;

                p.LastGunSonuSentDate = todayKey;
                p.Save();

                using (var client = Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(Helpers.ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var res = await client.GetAsync("Muhasebe/gun-sonu-patron-ozet");
                    if (!res.IsSuccessStatusCode) return;

                    string json = await res.Content.ReadAsStringAsync();
                    dynamic data = JsonConvert.DeserializeObject(json);
                    string waMsg = data?.whatsAppMesaj?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(waMsg)) return;

                    bool sendWa = false;
                    await Dispatcher.InvokeAsync(() =>
                    {
                        bool hasPhone = !string.IsNullOrWhiteSpace(p.PatronTelefon);
                        string soru = hasPhone
                            ? $"{waMsg}\n\n📲 Patron numarasına ({p.PatronTelefon}) WhatsApp ile gönderilsin mi?"
                            : $"{waMsg}\n\n(WhatsApp'a otomatik göndermek için Ayarlar'dan Patron Telefonu ekleyebilirsiniz.)";

                        var btn = hasPhone ? MessageBoxButton.YesNo : MessageBoxButton.OK;
                        var resBox = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(this, soru, $"📊 Otomatik Gün Sonu Raporu ({DateTime.Today:dd.MM.yyyy})", btn, MessageBoxImage.Information);
                        sendWa = hasPhone && resBox == MessageBoxResult.Yes;
                    });
                    if (sendWa)
                    {
                        await Services.NotificationService.SendGunSonuPdfFromApiDataAsync(p.PatronTelefon, data);
                    }
                }
            }
            catch { }
            finally
            {
                _gunSonuChecking = false;
            }
        }

        private System.Windows.Threading.DispatcherTimer _musteriOnayTimer;
        private bool _musteriOnayChecking = false;

        private void InitMusteriOnayListener()
        {
            _musteriOnayTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            _musteriOnayTimer.Tick += async (s, e) => await CheckMusteriOnaylariAsync();
            _musteriOnayTimer.Start();
        }

        private async Task CheckMusteriOnaylariAsync()
        {
            if (_musteriOnayChecking || _isExiting || _isLoggingOut) return;

            try
            {
                _musteriOnayChecking = true;
                using (var client = Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(Helpers.ApiConfig.BaseUrl + "/");
                    client.Timeout = TimeSpan.FromSeconds(5);

                    int companyId = Class1.AktifKullanici?.SirketID ?? 0;
                    string endpoint = companyId > 0 
                        ? $"api/takip/yeni-onay-bildirimleri?companyId={companyId}" 
                        : "api/takip/yeni-onay-bildirimleri";

                    var res = await client.GetAsync(endpoint);
                    if (res.IsSuccessStatusCode)
                    {
                        string json = await res.Content.ReadAsStringAsync();
                        var list = Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.List<Models.MusteriOnayItemDto>>(json);
                        if (list != null && list.Count > 0)
                        {
                            // 🔔 Sesli bildirim çal!
                            Helpers.SoundHelper.PlayOnayChime();

                            // 💬 Her onay/red için görsel popup göster
                            foreach (var item in list)
                            {
                                bool isApproved = !string.Equals(item.Karar, "Reddedildi", StringComparison.OrdinalIgnoreCase);
                                MusteriOnayAlertWindow.ShowAlert(item.ServisNo, item.MusteriAdi, item.Cihaz, item.FiyatBilgisi, isApproved);
                            }

                            // 🔄 Açık sayfalar varsa yenile
                            foreach (Window window in Application.Current.Windows)
                            {
                                if (window is Window5 win5 && win5.IsVisible)
                                {
                                    win5.VerileriYukle();
                                }
                            }
                        }
                    }
                    // 2. Randevu Bildirimlerini Kontrol Et
                    string randevuEndpoint = companyId > 0
                        ? $"api/randevu/yeni-bildirimler?companyId={companyId}"
                        : "api/randevu/yeni-bildirimler";

                    var resRandevu = await client.GetAsync(randevuEndpoint);
                    if (resRandevu.IsSuccessStatusCode)
                    {
                        string jsonR = await resRandevu.Content.ReadAsStringAsync();
                        var rList = Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.List<Models.RandevuItemDto>>(jsonR);
                        if (rList != null && rList.Count > 0)
                        {
                            // 🔔 Özel melodi çal
                            Helpers.SoundHelper.PlayOnayChime();

                            // 💬 Her yeni randevu için görsel popup göster
                            foreach (var r in rList)
                            {
                                MusteriOnayAlertWindow.ShowRandevuAlert(r.MusteriAdi, r.Cihaz, r.IslemTuru, $"{r.RandevuTarihi} {r.RandevuSaati}");
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                _musteriOnayChecking = false;
            }
        }

        // ============================================================
        // Tam Ekranda Görev Çubuğunu Kapatmayı Engelle (WinAPI Hook)
        // ============================================================
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var helper = new WindowInteropHelper(this);
            HwndSource source = HwndSource.FromHwnd(helper.Handle);
            source?.AddHook(WndProc);
        }

        private const int WM_GETMINMAXINFO = 0x0024;
        private const int WM_ERASEBKGND = 0x0014;
        private const int WM_WINDOWPOSCHANGING = 0x0046;
        private const uint SWP_NOCOPYBITS = 0x0100;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_GETMINMAXINFO)
            {
                WmGetMinMaxInfo(hwnd, lParam);
                handled = true;
                return IntPtr.Zero;
            }
            else if (msg == WM_ERASEBKGND)
            {
                // Boyutlandırma sırasında arka planın silinip titremesini önle
                handled = true;
                return (IntPtr)1;
            }
            return IntPtr.Zero;
        }

        private void WmGetMinMaxInfo(IntPtr hwnd, IntPtr lParam)
        {
            MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));

            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero)
            {
                MONITORINFO monitorInfo = new MONITORINFO();
                monitorInfo.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (GetMonitorInfo(monitor, ref monitorInfo))
                {
                    RECT rcWorkArea = monitorInfo.rcWork;
                    RECT rcMonitorArea = monitorInfo.rcMonitor;

                    mmi.ptMaxPosition.X = Math.Abs(rcWorkArea.Left - rcMonitorArea.Left);
                    mmi.ptMaxPosition.Y = Math.Abs(rcWorkArea.Top - rcMonitorArea.Top);
                    mmi.ptMaxSize.X = Math.Abs(rcWorkArea.Right - rcWorkArea.Left);
                    mmi.ptMaxSize.Y = Math.Abs(rcWorkArea.Bottom - rcWorkArea.Top);
                    mmi.ptMaxTrackSize.X = mmi.ptMaxSize.X;
                    mmi.ptMaxTrackSize.Y = mmi.ptMaxSize.Y;
                }
            }

            // Minimum boyut sınırını uygula (Pencerenin aşırı küçülmesini engeller)
            double dpiX = 1.0;
            double dpiY = 1.0;
            try
            {
                PresentationSource source = PresentationSource.FromVisual(this);
                if (source?.CompositionTarget != null)
                {
                    dpiX = source.CompositionTarget.TransformToDevice.M11;
                    dpiY = source.CompositionTarget.TransformToDevice.M22;
                }
            }
            catch { }

            int minW = (int)((this.MinWidth > 0 ? this.MinWidth : 1000) * dpiX);
            int minH = (int)((this.MinHeight > 0 ? this.MinHeight : 650) * dpiY);

            mmi.ptMinTrackSize.X = minW;
            mmi.ptMinTrackSize.Y = minH;

            Marshal.StructureToPtr(mmi, lParam, true);
        }
        // ============================================================

        private async void Window3_Loaded(object sender, RoutedEventArgs e)
        {
            AnimateWindowIn();
            InitUserProfile();
            UygulaKullaniciYetkileri();
            _ = InitLiveCurrencyTickerAsync();
            _ = KontrolEtVeresiyeVadesiAsync();
            _ = UpdateNotesService.ShowIfNewVersionAsync(this);
            _ = CheckMicrosoftStoreUpdateAsync();
            await SyncGunSonuSettingsAsync();
            await CheckAutoGunSonuAsync();
        }

        private async Task CheckMicrosoftStoreUpdateAsync()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory ?? "";
                if (baseDir.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) < 0)
                    return;

                string localVerStr = null;
                var candidates = new[]
                {
                    System.IO.Path.Combine(baseDir, "AppxManifest.xml"),
                    System.IO.Path.Combine(baseDir, "..", "AppxManifest.xml")
                };
                foreach (var path in candidates)
                {
                    if (!System.IO.File.Exists(path)) continue;
                    string manifestXml = System.IO.File.ReadAllText(path);
                    var m = System.Text.RegularExpressions.Regex.Match(
                        manifestXml,
                        @"<Identity\b[^>]*\bVersion\s*=\s*""(\d+\.\d+\.\d+\.\d+)""",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        localVerStr = m.Groups[1].Value;
                        break;
                    }
                }

                if (!Version.TryParse(localVerStr, out var localVer))
                    return;

                using (var client = alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    string url = $"https://alpsoftservistakip.com/updates/windows-store-version.json?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
                    string json = await client.GetStringAsync(url);
                    var info = JsonConvert.DeserializeObject<MicrosoftStoreVersionManifest>(json);
                    if (info == null || !Version.TryParse(info.Version, out var remoteVer))
                        return;

                    if (remoteVer <= localVer)
                        return;

                    string mesaj = $"AlpSoft ERP için Microsoft Store'da yeni bir güncelleme (v{info.Version}) mevcut!\nMevcut sürüm: v{localVer}";
                    if (!string.IsNullOrWhiteSpace(info.Notes))
                        mesaj += $"\n\nYenilikler:\n{info.Notes}";
                    mesaj += "\n\nŞimdi Microsoft Store'u açıp güncellemek ister misiniz?";

                    await Dispatcher.InvokeAsync(() =>
                    {
                        var res = MessageBox.Show(this, mesaj, "Yeni Güncelleme Mevcut", MessageBoxButton.YesNo, MessageBoxImage.Information);
                        if (res == MessageBoxResult.Yes)
                        {
                            string storeUrl = !string.IsNullOrWhiteSpace(info.StoreUrl)
                                ? info.StoreUrl
                                : "ms-windows-store://pdp/?ProductId=9P3NQW553H2T";
                            try
                            {
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(storeUrl) { UseShellExecute = true });
                            }
                            catch
                            {
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://apps.microsoft.com/detail/9P3NQW553H2T") { UseShellExecute = true });
                            }
                        }
                    });
                }
            }
            catch { }
        }

        private sealed class MicrosoftStoreVersionManifest
        {
            [JsonProperty("version")]
            public string Version { get; set; }

            [JsonProperty("notes")]
            public string Notes { get; set; }

            [JsonProperty("storeUrl")]
            public string StoreUrl { get; set; }
        }

        public void UygulaKullaniciYetkileri()
        {
            try
            {
                var k = Class1.AktifKullanici;
                if (k == null) return;

                // 1. SERVİS YÖNETİMİ
                bool pKayitlar = k.HasPermission(YetkiSabitleri.Kayitlar);
                bool pKayitOlustur = k.HasPermission(YetkiSabitleri.KayitOlustur);
                bool pDisServis = k.HasPermission(YetkiSabitleri.DisServis);
                bool pRandevular = k.HasPermission(YetkiSabitleri.Randevular);
                bool pTopluMesaj = k.HasPermission(YetkiSabitleri.TopluMesaj);

                if (btnNavKayitlar != null) btnNavKayitlar.Visibility = pKayitlar ? Visibility.Visible : Visibility.Collapsed;
                if (btnQuickKayitlar != null) btnQuickKayitlar.Visibility = pKayitlar ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavKayitOlustur != null) btnNavKayitOlustur.Visibility = pKayitOlustur ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavDisServis != null) btnNavDisServis.Visibility = pDisServis ? Visibility.Visible : Visibility.Collapsed;
                if (btnQuickDisServis != null) btnQuickDisServis.Visibility = pDisServis ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavRandevular != null) btnNavRandevular.Visibility = pRandevular ? Visibility.Visible : Visibility.Collapsed;
                if (btnQuickRandevular != null) btnQuickRandevular.Visibility = pRandevular ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavTopluMesaj != null) btnNavTopluMesaj.Visibility = pTopluMesaj ? Visibility.Visible : Visibility.Collapsed;

                bool anyServis = pKayitlar || pKayitOlustur || pDisServis || pRandevular || pTopluMesaj;
                if (headerServisYonetimi != null) headerServisYonetimi.Visibility = anyServis ? Visibility.Visible : Visibility.Collapsed;

                // 2. STOK & TOPTANCI
                bool pStok = k.HasPermission(YetkiSabitleri.StokTakibi);
                bool pHizliSatis = k.HasPermission(YetkiSabitleri.HizliSatis);
                bool pTelefon = k.HasPermission(YetkiSabitleri.TelefonEnvanter);
                bool pSatisGecmisi = k.HasPermission(YetkiSabitleri.SatisGecmisi);
                bool pToptanci = k.HasPermission(YetkiSabitleri.ToptanciYonetimi);

                if (btnNavStokTakibi != null) btnNavStokTakibi.Visibility = pStok ? Visibility.Visible : Visibility.Collapsed;
                if (btnQuickStokTakibi != null) btnQuickStokTakibi.Visibility = pStok ? Visibility.Visible : Visibility.Collapsed;
                if (btnHizliSatisSidebar != null) btnHizliSatisSidebar.Visibility = pHizliSatis ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavTelefonEnvanteri != null) btnNavTelefonEnvanteri.Visibility = pTelefon ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavSatisGecmisi != null) btnNavSatisGecmisi.Visibility = pSatisGecmisi ? Visibility.Visible : Visibility.Collapsed;
                if (btnQuickSatisGecmisi != null) btnQuickSatisGecmisi.Visibility = pSatisGecmisi ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavToptanciYonetimi != null) btnNavToptanciYonetimi.Visibility = pToptanci ? Visibility.Visible : Visibility.Collapsed;

                bool anyStok = pStok || pHizliSatis || pTelefon || pSatisGecmisi || pToptanci;
                if (headerStokToptanci != null) headerStokToptanci.Visibility = anyStok ? Visibility.Visible : Visibility.Collapsed;
                if (sepStok != null) sepStok.Visibility = anyStok ? Visibility.Visible : Visibility.Collapsed;

                // 3. KASA & FİNANS
                bool pKasa = k.HasPermission(YetkiSabitleri.KasaTakibi);
                bool pAylik = k.HasPermission(YetkiSabitleri.AylikMuhasebe);
                bool pCari = k.HasPermission(YetkiSabitleri.CariTakip);
                bool pVeresiye = k.HasPermission(YetkiSabitleri.VeresiyeDefteri);
                bool pDoviz = k.HasPermission(YetkiSabitleri.Doviz);

                if (btnNavKasaTakibi != null) btnNavKasaTakibi.Visibility = pKasa ? Visibility.Visible : Visibility.Collapsed;
                if (btnAylikMuhasebe != null) btnAylikMuhasebe.Visibility = pAylik ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavCariTakip != null) btnNavCariTakip.Visibility = pCari ? Visibility.Visible : Visibility.Collapsed;
                if (btnQuickCariTakip != null) btnQuickCariTakip.Visibility = pCari ? Visibility.Visible : Visibility.Collapsed;
                if (btnVeresiyeDefteri != null) btnVeresiyeDefteri.Visibility = pVeresiye ? Visibility.Visible : Visibility.Collapsed;
                if (btnHeaderVeresiyeUyari != null && !pVeresiye) btnHeaderVeresiyeUyari.Visibility = Visibility.Collapsed;
                if (btnNavDoviz != null) btnNavDoviz.Visibility = pDoviz ? Visibility.Visible : Visibility.Collapsed;

                bool anyKasa = pKasa || pAylik || pCari || pVeresiye || pDoviz;
                if (headerKasaFinans != null) headerKasaFinans.Visibility = anyKasa ? Visibility.Visible : Visibility.Collapsed;
                if (sepKasa != null) sepKasa.Visibility = anyKasa ? Visibility.Visible : Visibility.Collapsed;

                // 4. SİSTEM & YÖNETİM
                bool pSube = k.HasPermission(YetkiSabitleri.SubeYonetimi);
                bool pAyarlar = k.HasPermission(YetkiSabitleri.Ayarlar);

                if (btnSubeYonetimi != null) btnSubeYonetimi.Visibility = pSube ? Visibility.Visible : Visibility.Collapsed;
                if (btnAdminPanelAc != null) btnAdminPanelAc.Visibility = k.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
                if (btnNavAyarlar != null) btnNavAyarlar.Visibility = pAyarlar ? Visibility.Visible : Visibility.Collapsed;

                bool anySistem = pSube || k.IsAdmin || pAyarlar;
                if (headerSistemYonetim != null) headerSistemYonetim.Visibility = anySistem ? Visibility.Visible : Visibility.Collapsed;
                if (sepSistem != null) sepSistem.Visibility = anySistem ? Visibility.Visible : Visibility.Collapsed;
            }
            catch { }
        }

        public bool YetkiKontrolEt(string yetkiKodu, string bolumAdi)
        {
            if (Class1.AktifKullanici != null && !Class1.AktifKullanici.HasPermission(yetkiKodu))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{bolumAdi}' bölümüne erişim yetkiniz bulunmamaktadır.\nLütfen şirket yöneticiniz ile iletişime geçiniz.", "Yetki Kısıtlandı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void InitUserProfile()
        {
            try
            {
                string adSoyad = !string.IsNullOrWhiteSpace(Class1.AktifKullanici?.AdSoyad)
                    ? Class1.AktifKullanici.AdSoyad
                    : "Kullanıcı";
                string rol = Class1.AktifKullanici?.IsAdmin == true ? "Yönetici" : "Personel";

                if (txtHeaderKullaniciAdi != null)
                    txtHeaderKullaniciAdi.Text = adSoyad;

                if (txtSidebarKullaniciAdi != null)
                    txtSidebarKullaniciAdi.Text = adSoyad;

                if (txtSidebarKullaniciRol != null)
                    txtSidebarKullaniciRol.Text = rol;

                if (txtUserAvatarInitial != null && adSoyad.Length > 0)
                    txtUserAvatarInitial.Text = adSoyad.Substring(0, 1).ToUpper();

                GuncelleAktifSubeBaslik();
            }
            catch { }
        }

        public void GuncelleAktifSubeBaslik()
        {
            try
            {
                if (txtHeaderSubeAdi != null)
                {
                    txtHeaderSubeAdi.Text = !string.IsNullOrWhiteSpace(Class1.AktifSubeAdi)
                        ? Class1.AktifSubeAdi
                        : "Tüm Şubeler (Merkez)";
                }

                _ = KontrolEtYoldakiTransferlerAsync();
                _ = KontrolEtVeresiyeVadesiAsync();
            }
            catch { }
        }

        public async Task KontrolEtYoldakiTransferlerAsync()
        {
            try
            {
                var incoming = await alpsoftservistakip.Services.BranchService.GetIncomingTransfersAsync(Class1.AktifSubeId);
                if (incoming != null && incoming.Count > 0)
                {
                    if (btnHeaderYoldaTransfer != null)
                    {
                        btnHeaderYoldaTransfer.Visibility = Visibility.Visible;
                        txtHeaderYoldaTransferSayisi.Text = incoming.Count == 1 
                            ? "1 Transfer Yolda" 
                            : $"{incoming.Count} Transfer Yolda";
                    }
                }
                else
                {
                    if (btnHeaderYoldaTransfer != null)
                        btnHeaderYoldaTransfer.Visibility = Visibility.Collapsed;
                }
            }
            catch
            {
                if (btnHeaderYoldaTransfer != null)
                    btnHeaderYoldaTransfer.Visibility = Visibility.Collapsed;
            }
        }

        private void btnHeaderYoldaTransfer_Click(object sender, RoutedEventArgs e)
        {
            var page = new PageSubeYonetimi();
            ShowOverlayPage(page, isRoot: true);
            page.SekmeDegistir("transferler");
        }

        public async Task KontrolEtVeresiyeVadesiAsync()
        {
            try
            {
                var borclar = await alpsoftservistakip.Services.VeresiyeService.GetDebtLedgerAsync(sadeceBorclular: true);
                if (borclar != null && borclar.Count > 0)
                {
                    var gecikenler = borclar.FindAll(x => x.IsOverdue);
                    var bugunDolanlar = borclar.FindAll(x => !x.IsPaid && x.DueDate.HasValue && x.DueDate.Value.Date == DateTime.Today);

                    if (btnHeaderVeresiyeUyari != null)
                    {
                        if (gecikenler.Count > 0)
                        {
                            decimal topGeciken = 0;
                            foreach (var g in gecikenler) topGeciken += g.RemainingBalance;

                            btnHeaderVeresiyeUyari.Visibility = Visibility.Visible;
                            txtHeaderVeresiyeUyariSayisi.Text = $"{gecikenler.Count} Vadesi Geçmiş Borç";
                            btnHeaderVeresiyeUyari.ToolTip = $"{gecikenler.Count} müşterinin vadesi geçmiş toplam {topGeciken:N2} ₺ veresiye borcu var! Veresiye Defterini açmak için tıklayınız.";
                            if (bdHeaderVeresiyeUyari != null)
                            {
                                bdHeaderVeresiyeUyari.Background = (Brush)new BrushConverter().ConvertFrom("#3B1215");
                                bdHeaderVeresiyeUyari.BorderBrush = (Brush)new BrushConverter().ConvertFrom("#EF4444");
                            }
                        }
                        else if (bugunDolanlar.Count > 0)
                        {
                            decimal topBugun = 0;
                            foreach (var b in bugunDolanlar) topBugun += b.RemainingBalance;

                            btnHeaderVeresiyeUyari.Visibility = Visibility.Visible;
                            txtHeaderVeresiyeUyariSayisi.Text = $"{bugunDolanlar.Count} Borcun Vadesi Bugün";
                            btnHeaderVeresiyeUyari.ToolTip = $"{bugunDolanlar.Count} müşterinin toplam {topBugun:N2} ₺ borcunun son ödeme tarihi bugün! İncelemek için tıklayınız.";
                            if (bdHeaderVeresiyeUyari != null)
                            {
                                bdHeaderVeresiyeUyari.Background = (Brush)new BrushConverter().ConvertFrom("#3B290C");
                                bdHeaderVeresiyeUyari.BorderBrush = (Brush)new BrushConverter().ConvertFrom("#F59E0B");
                            }
                        }
                        else
                        {
                            btnHeaderVeresiyeUyari.Visibility = Visibility.Collapsed;
                        }
                    }
                }
                else
                {
                    if (btnHeaderVeresiyeUyari != null)
                        btnHeaderVeresiyeUyari.Visibility = Visibility.Collapsed;
                }
            }
            catch
            {
                if (btnHeaderVeresiyeUyari != null)
                    btnHeaderVeresiyeUyari.Visibility = Visibility.Collapsed;
            }
        }

        private void btnHeaderVeresiyeUyari_Click(object sender, RoutedEventArgs e)
        {
            ShowOverlayPage(new PageVeresiyeDefteri(), isRoot: true);
        }

        private void btnHeaderSube_Click(object sender, RoutedEventArgs e)
        {
            var win = new SubeSecimWindow();
            win.Owner = this;
            if (win.ShowDialog() == true)
            {
                GuncelleAktifSubeBaslik();
            }
        }

        private void btnSubeYonetimi_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.SubeYonetimi, "Şube Yönetimi")) return;
            ShowOverlayPage(new PageSubeYonetimi(), isRoot: true);
        }

        private async void btnCikisYap_Click(object sender, RoutedEventArgs e)
        {
            var result = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                "Oturumunuzu kapatıp çıkış yapmak istediğinize emin misiniz?",
                "Oturumu Kapat",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                _sessionTimer?.Stop();

                // API cikis-yap çağrısı yap
                if (!string.IsNullOrEmpty(Class1.JwtToken))
                {
                    using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.Timeout = TimeSpan.FromSeconds(3);
                        client.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                        await client.PostAsync($"{ApiConfig.Api}/Auth/cikis-yap", null);
                    }
                }
            }
            catch
            {
                // Ağ hatası olsa bile yerel oturumu sonlandır
            }

            // Oturum durumunu temizle
            _isLoggingOut = true;
            Class1.JwtToken = null;
            Class1.AktifKullanici = new KullaniciModel();
            SessionHelper.IsKickedOut = true; // Kapanırken tekrar cikis-yap veya shutdown tetiklenmesin

            // Giriş penceresini aç
            var loginWin = new LoginHostWindow();
            loginWin.Show();

            // Window3'ü kapat (eğer zaten kapanma sürecinde değilse)
            try
            {
                this.Close();
            }
            catch { }
        }

        private void AnimateWindowIn()
        {
            var group = RootGrid?.RenderTransform as TransformGroup;
            if (group == null) return;

            var scaleTransform = group.Children[0] as ScaleTransform;
            var translateTransform = group.Children[1] as TranslateTransform;

            if (scaleTransform == null || translateTransform == null) return;

            // Başlangıç değerlerini ayarla
            this.Opacity = 0;
            scaleTransform.ScaleX = 0.95;
            scaleTransform.ScaleY = 0.95;
            translateTransform.Y = 12;

            var easing = new CubicEase() { EasingMode = EasingMode.EaseOut };

            var opacityAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
                { EasingFunction = easing };

            var scaleAnim = new DoubleAnimation(0.95, 1, TimeSpan.FromMilliseconds(260))
                { EasingFunction = easing };

            var translateAnim = new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(260))
                { EasingFunction = easing };

            scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            translateTransform.BeginAnimation(TranslateTransform.YProperty, translateAnim);
            this.BeginAnimation(Window.OpacityProperty, opacityAnim);
        }

        private async void SessionTimer_Tick(object sender, EventArgs e)
        {
            if (_isExiting || _isLoggingOut) return;
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    var response = await client.GetAsync("Auth/session-check");
                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response))
                        {
                            _sessionTimer?.Stop(); // Oturum düştüyse timer'ı durdur
                        }
                    }
                    else
                    {
                        try
                        {
                            string json = await response.Content.ReadAsStringAsync();
                            var data = JsonConvert.DeserializeAnonymousType(json, new { status = "", permissions = "" });
                            if (data != null && data.permissions != null && data.permissions != Class1.AktifKullanici.Permissions)
                            {
                                Class1.AktifKullanici.Permissions = data.permissions;
                                UygulaKullaniciYetkileri();
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { /* Sessizce yut */ }
        }

        private bool _wasMinimized = false;

        private void Window3_StateChanged(object sender, EventArgs e)
        {
            UpdateMaximizeIcon();

            var chrome = WindowChrome.GetWindowChrome(this);
            if (chrome != null)
            {
                chrome.ResizeBorderThickness = this.WindowState == WindowState.Maximized
                    ? new Thickness(0)
                    : new Thickness(6);
            }

            if (this.WindowState == WindowState.Minimized)
            {
                _wasMinimized = true;
            }
            else if (_wasMinimized)
            {
                _wasMinimized = false;
                AnimateWindowIn();
            }
        }

        private void UpdateMaximizeIcon()
        {
            if (txtMaximizeIcon == null)
                return;

            txtMaximizeIcon.Text = this.WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        }



        private void btnAdminPanelAc_Click(object sender, RoutedEventArgs e)
        {
            if (Class1.AktifKullanici != null && !Class1.AktifKullanici.IsAdmin)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Personel Yönetimi paneline yalnızca yönetici (Admin) yetkisine sahip kullanıcılar erişebilir.", "Yetki Yetersiz", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ShowOverlayPage(new PageAdminPanel(), isRoot: true);
        }

        private void kayitlar_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.Kayitlar, "Servis Kayıtları")) return;
            ShowOverlayPage(new Page5(), isRoot: true);
        }

        private void kayitolustur_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.KayitOlustur, "Kayıt Oluştur")) return;
            ShowOverlayPage(new PageKayitOlustur(), isRoot: true);
        }

        private void disserviskayitlari_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.DisServis, "Dış Servisler")) return;
            ShowOverlayPage(new PageDisServis(), isRoot: true);
        }

        private void btnRandevular_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.Randevular, "Randevular")) return;
            ShowOverlayPage(new PageRandevular(), isRoot: true);
        }

        private void btnTopluMesaj_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.TopluMesaj, "Toplu Mesaj")) return;
            ShowOverlayPage(new PageTopluMesaj(), isRoot: true);
        }

        private void caritakip_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.CariTakip, "Cari Takip")) return;
            ShowOverlayPage(new PageCariListesi(), isRoot: true);
        }

        private void btnToptanciYonetimi_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.ToptanciYonetimi, "Toptancı Yönetimi")) return;
            ShowOverlayPage(new PageToptanciListesi(), isRoot: true);
        }

        private void disserviskayitlari_Copy_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.DisServis, "Dış Servisler")) return;
            ShowOverlayPage(new PageDisServis(), isRoot: true);
        }

        private void btnStokTakibi_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.StokTakibi, "Stok Takibi")) return;
            if (Class1.AktifKullanici.HasStokTakibi)
            {
                ShowOverlayPage(new PageStokTakibi(), isRoot: true);
            }
            else
            {
                StokKilitTabakasi.Visibility = Visibility.Visible;
                txtStokKodu.Focus();
                txtStokKodu.SelectAll();
            }
        }

        private void btnHizliSatisSidebar_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.HizliSatis, "Hızlı Satış")) return;
            if (Class1.AktifKullanici.HasStokTakibi)
            {
                if (OverlayHost?.CurrentPage is PageStokTakibi pageStok)
                {
                    pageStok.HizliSatisAc();
                }
                else
                {
                    ShowOverlayPage(new PageStokTakibi(openHizliSatis: true), isRoot: true);
                }
            }
            else
            {
                StokKilitTabakasi.Visibility = Visibility.Visible;
                txtStokKodu.Focus();
                txtStokKodu.SelectAll();
            }
        }

        private void txtStokKodu_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                btnStokAktiflestir_Click(btnStokAktiflestir, new RoutedEventArgs());
            }
        }

        private void btnSatisGecmisi_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.SatisGecmisi, "Satış Geçmişi")) return;
            ShowOverlayPage(new PageSatisGecmisi(), isRoot: true);
        }

        private void btnKasaTakibi_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.KasaTakibi, "Günlük Kasa")) return;
            ShowOverlayPage(new PageKasaTakibi(), isRoot: true);
        }

        private void btnAylikMuhasebe_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.AylikMuhasebe, "Aylık Muhasebe")) return;
            ShowOverlayPage(new PageAylikMuhasebe(), isRoot: true);
        }

        public void SetLoading(bool isLoading, string title = "⏳ Veriler yükleniyor...", string sub = "Lütfen bekleyiniz...")
        {
            Dispatcher.Invoke(() =>
            {
                if (pnlGlobalLoading == null) return;
                if (isLoading)
                {
                    if (txtGlobalLoadingTitle != null) txtGlobalLoadingTitle.Text = title;
                    if (txtGlobalLoadingSub != null) txtGlobalLoadingSub.Text = sub;
                    pnlGlobalLoading.Visibility = Visibility.Visible;
                }
                else
                {
                    pnlGlobalLoading.Visibility = Visibility.Collapsed;
                }
            });
        }

        private void btnVeresiyeDefteri_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.VeresiyeDefteri, "Veresiye Defteri")) return;
            ShowOverlayPage(new PageVeresiyeDefteri(), isRoot: true);
        }

        private void btnKismiOdemeler_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.VeresiyeDefteri, "Kısmi Ödemeler")) return;
            ShowOverlayPage(new PageKismiOdemeler(), isRoot: true);
        }

        private void btnDovizHesaplayici_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.Doviz, "Döviz Hesaplayıcı")) return;
            var win = new DovizHesaplayiciWindow();
            win.Owner = this;
            win.ShowDialog();
            _ = InitLiveCurrencyTickerAsync();
        }

        private void btnTelefonEnvanteri_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.TelefonEnvanter, "Telefon Envanteri")) return;
            ShowOverlayPage(new PageTelefonEnvanter(), isRoot: true);
        }

        private async Task InitLiveCurrencyTickerAsync()
        {
            try
            {
                var kurlar = await DovizKuruHelper.GetGuncelKurlarAsync();
                if (kurlar != null && kurlar.UsdSatis > 0)
                {
                    txtHeaderDovizKur.Text = string.Format(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), "USD: $ {0:N2} ₺", kurlar.UsdSatis);
                }
            }
            catch { }
        }

        private void btnAyarlar_Click(object sender, RoutedEventArgs e)
        {
            if (!YetkiKontrolEt(YetkiSabitleri.Ayarlar, "Ayarlar")) return;
            ShowOverlayPage(new PageAyarlar(), isRoot: true);
        }

        private void btnStokIptal_Click(object sender, RoutedEventArgs e)
        {
            StokKilitTabakasi.Visibility = Visibility.Collapsed;
            txtStokKodu.Clear();
        }

        private async void btnStokAktiflestir_Click(
    object sender,
    RoutedEventArgs e)
        {
            string girilenKod =
                txtStokKodu.Text.Trim();

            if (string.IsNullOrEmpty(girilenKod))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Lütfen bir aktivasyon kodu girin.",
                    "Uyarı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                using (HttpClient client =
                    global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress =
                        new Uri(
                            (ApiConfig.Api + "/"));

                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    var dto =
                        new StokAktivasyonDto
                        {
                            LicenseKey =
                                girilenKod
                        };

                    string json =
                        JsonConvert.SerializeObject(dto);

                    var content =
                        new StringContent(
                            json,
                            Encoding.UTF8,
                            "application/json");

                    var response =
                        await client.PostAsync(
                            $"{ApiConfig.Api}/Lisans/stok-aktiflestir",
                            content);

                    if (!response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            await response.Content
                                .ReadAsStringAsync(),
                            "Hata",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

                        return;
                    }
                }

                Class1.AktifKullanici.HasStokTakibi = true;

                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Tebrikler! Stok Takibi özelliği başarıyla aktifleştirildi.",
                    "Aktifleştirme Başarılı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                StokKilitTabakasi.Visibility = Visibility.Collapsed;
                txtStokKodu.Clear();
                ShowOverlayPage(new PageStokTakibi(), isRoot: true);
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Bağlantı hatası oluştu: " +
                    ex.Message,
                    "Hata",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private Task FadeOutElementAsync(UIElement el, int ms = 200)
        {
            var tcs = new TaskCompletionSource<bool>();
            var da = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms));
            da.FillBehavior = FillBehavior.Stop;
            da.Completed += (s, e) =>
            {
                el.Dispatcher.Invoke(() => el.Opacity = 0);
                tcs.SetResult(true);
            };
            el.Dispatcher.Invoke(() => el.BeginAnimation(UIElement.OpacityProperty, da));
            return tcs.Task;
        }

        private Task FadeInElementAsync(UIElement el, int ms = 200)
        {
            var tcs = new TaskCompletionSource<bool>();
            var da = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms));
            da.FillBehavior = FillBehavior.Stop;
            da.Completed += (s, e) =>
            {
                el.Dispatcher.Invoke(() => el.Opacity = 1);
                tcs.SetResult(true);
            };
            el.Dispatcher.Invoke(() =>
            {
                el.Opacity = 0;
                el.BeginAnimation(UIElement.OpacityProperty, da);
            });
            return tcs.Task;
        }

        private Task FadeToElementAsync(UIElement el, double to, int ms = 200)
        {
            var tcs = new TaskCompletionSource<bool>();
            var da = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms));
            da.FillBehavior = FillBehavior.Stop;
            da.Completed += (s, e) =>
            {
                el.Dispatcher.Invoke(() => el.Opacity = to);
                tcs.SetResult(true);
            };
            el.Dispatcher.Invoke(() => el.BeginAnimation(UIElement.OpacityProperty, da));
            return tcs.Task;
        }

        public void ShowOverlayPage(System.Windows.Controls.Page page, bool isRoot = false)
        {
            try
            {
                if (OverlayHost != null)
                {
                    OverlayHost.ShowPage(page, isRoot);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Geçiş sırasında hata: " + ex.Message);
            }
        }

        public void GoBack()
        {
            if (OverlayHost != null)
            {
                OverlayHost.GoBack();
            }
        }

        public void GoBackFrom<TPage>() where TPage : System.Windows.Controls.Page
        {
            if (OverlayHost != null)
            {
                OverlayHost.GoBackIfCurrent<TPage>();
            }
        }

        public void HideOverlay()
        {
            if (OverlayHost != null)
            {
                OverlayHost.HideOverlay();
            }
        }

        public void RefreshKasaIfActive()
        {
            try
            {
                if (OverlayHost?.CurrentPage is PageKasaTakibi pageKasa)
                {
                    _ = pageKasa.VerileriYukleAsync();
                }
            }
            catch { }
        }

        private void AltPencere_Closing(object sender, CancelEventArgs e)
        {
            // Window_Closing zaten çıkışı yönetiyor; kapatma sırasında tekrar Close() çağrılmamalı
        }

        private void YetkiKontrolü()
        {
            // Menü öğeleri görünür kalır
        }

        private bool _isExiting = false;

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (_isExiting)
            {
                return;
            }

            if (_isLoggingOut || SessionHelper.IsKickedOut)
            {
                return;
            }

            e.Cancel = true;
            CikisiGerceklestir();
        }

        private void CikisiGerceklestir()
        {
            if (_isExiting) return;
            _isExiting = true;

            try
            {
                // 1. Ekrandan ve görev çubuğundan anında kaybolmasını sağla (0ms anında kapanış)
                this.Hide();
                foreach (Window w in Application.Current.Windows)
                {
                    try { w.Hide(); } catch { }
                }
            }
            catch { }

            // 2. Timer'ları durdur
            try
            {
                _sessionTimer?.Stop();
                _musteriOnayTimer?.Stop();
            }
            catch { }

            // 3. Arka planda cikis-yap çağrısını yap ve süreci tamamen sonlandır (kullanıcıyı asla dondurmaz)
            Task.Run(async () =>
            {
                try
                {
                    if (!_isLoggingOut && !SessionHelper.IsKickedOut && Class1.AktifKullanici != null && Class1.AktifKullanici.ID > 0 && !string.IsNullOrEmpty(Class1.JwtToken))
                    {
                        string token = Class1.JwtToken;
                        using (var cts = new CancellationTokenSource(500))
                        using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                        {
                            client.Timeout = TimeSpan.FromMilliseconds(500);
                            client.DefaultRequestHeaders.Authorization =
                                new AuthenticationHeaderValue("Bearer", token);

                            await client.PostAsync($"{ApiConfig.Api}/Auth/cikis-yap", null, cts.Token);
                        }
                    }
                }
                catch { }

                try
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        try { Application.Current?.Shutdown(); } catch { }
                        Environment.Exit(0);
                    }));
                }
                catch
                {
                    Environment.Exit(0);
                }
            });
        }
    }
}
