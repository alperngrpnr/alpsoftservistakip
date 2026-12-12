using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace alpsoftservistakip
{
    public partial class PageAylikMuhasebe : Page
    {
        private static readonly string[] Aylar = new[]
        {
            "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
            "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
        };

        private int _secilenYil = DateTime.Now.Year;
        private int _secilenAy = DateTime.Now.Month;
        // 1: Toptancilar, 2: Giderler, 3: Gunluk, 4: Cariler, 5: Veresiye
        private int _currentTab = 2;
        private bool _isLoaded = false;

        private AylikMuhasebeOzetDto _ozetData = new AylikMuhasebeOzetDto();
        private List<ToptanciListeDto> _toptancilar = new List<ToptanciListeDto>();

        public PageAylikMuhasebe()
        {
            InitializeComponent();
            InitSelectors();
            Loaded += PageAylikMuhasebe_Loaded;
        }

        private void InitSelectors()
        {
            cmbAy.ItemsSource = Aylar;
            cmbAy.SelectedIndex = _secilenAy - 1;

            var yillar = new List<int>();
            for (int y = 2023; y <= DateTime.Now.Year + 2; y++)
                yillar.Add(y);
            cmbYil.ItemsSource = yillar;
            cmbYil.SelectedItem = _secilenYil;

            cmbPopupGiderKategori.ItemsSource = new[]
            {
                "Kira", "Elektrik / Su / Doğalgaz", "İnternet & Telefon",
                "Personel Maaşı & Prim", "Yemek & Mutfak", "Kargo & Ulaşım",
                "Vergi & Harç", "Ofis / Dükkan Malzemesi", "Diğer Gider"
            };
            cmbPopupGiderKategori.SelectedIndex = 0;
        }

        private async void PageAylikMuhasebe_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = true;
            UpdateTabVisuals();
            var t1 = LoadMuhasebeDataAsync();
            var t2 = LoadToptancilarAsync();
            await Task.WhenAll(t1, t2);
        }

        private async Task LoadMuhasebeDataAsync()
        {
            try
            {
                txtSeciliDonemEtiket.Text = $"{Aylar[_secilenAy - 1]} {_secilenYil}";
                _ozetData = await MuhasebeService.GetAylikMuhasebeAsync(_secilenYil, _secilenAy);

                // --- 1. Katman: Aylık Akış Kartları ---
                txtKpiGelir.Text = $"{_ozetData.ToplamGelir:N2} ₺";
                txtKpiToptanci.Text = $"{_ozetData.ToptanciGideri:N2} ₺";
                txtKpiDigerGider.Text = $"{_ozetData.DigerGiderler:N2} ₺";

                txtKpiNetKar.Text = $"{_ozetData.NetKar:N2} ₺";
                if (_ozetData.NetKar >= 0)
                {
                    txtKpiNetKar.Foreground = (Brush)new BrushConverter().ConvertFrom("#10B981");
                    txtKpiNetKarAciklama.Text = "Aylık Net Kar Pozitif";
                }
                else
                {
                    txtKpiNetKar.Foreground = (Brush)new BrushConverter().ConvertFrom("#EF4444");
                    txtKpiNetKarAciklama.Text = "Aylık Bilanço Eksi / Zarar";
                }

                // --- 2. Katman: Cari ve Veresiye Alacaklar & Toptancı Borç Dengesi ---
                txtKpiCariAlacak.Text = $"{_ozetData.ToplamCariAlacak:N2} ₺";
                txtKpiVeresiyeAlacak.Text = $"{_ozetData.ToplamVeresiyeAlacak:N2} ₺";
                txtKpiGenelBorc.Text = $"{_ozetData.GenelKalanToptanciBorcu:N2} ₺";

                decimal netAlacakBorc = (_ozetData.ToplamCariAlacak + _ozetData.ToplamVeresiyeAlacak) - _ozetData.GenelKalanToptanciBorcu;
                txtKpiNetAlacakBorc.Text = $"{netAlacakBorc:N2} ₺";

                if (netAlacakBorc >= 0)
                {
                    txtKpiNetAlacakBorc.Foreground = (Brush)new BrushConverter().ConvertFrom("#2DD4BF");
                    txtKpiNetAlacakBorcAlt.Text = "Alacaklar Borçtan Fazla (Artıda)";
                }
                else
                {
                    txtKpiNetAlacakBorc.Foreground = (Brush)new BrushConverter().ConvertFrom("#EF4444");
                    txtKpiNetAlacakBorcAlt.Text = "Toptancı Borcu Fazla (Ekside)";
                }

                ApplyTabFilter();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Aylık muhasebe verileri alınamadı: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadToptancilarAsync()
        {
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    if (!string.IsNullOrEmpty(Class1.JwtToken))
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());

                    string url = $"{ApiConfig.Api}/Toptanci/liste";
                    if (Class1.AktifSubeId > 0)
                        url += $"?branchId={Class1.AktifSubeId}";

                    var response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        _toptancilar = JsonConvert.DeserializeObject<List<ToptanciListeDto>>(json) ?? new List<ToptanciListeDto>();
                        cmbPopupToptanci.ItemsSource = null;
                        cmbPopupToptanci.ItemsSource = _toptancilar;
                        if (_toptancilar.Count > 0)
                            cmbPopupToptanci.SelectedIndex = 0;
                        GuncelleSeciliToptanciBorcu();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Toptancilar yüklenirken hata: " + ex.Message);
            }
        }

        private async void cmbDonem_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            if (cmbAy.SelectedIndex >= 0)
                _secilenAy = cmbAy.SelectedIndex + 1;
            if (cmbYil.SelectedItem != null)
                _secilenYil = (int)cmbYil.SelectedItem;

            await LoadMuhasebeDataAsync();
        }

        private async void btnOncekiAy_Click(object sender, RoutedEventArgs e)
        {
            if (_secilenAy > 1)
            {
                _secilenAy--;
            }
            else
            {
                _secilenAy = 12;
                _secilenYil--;
            }

            cmbAy.SelectedIndex = _secilenAy - 1;
            cmbYil.SelectedItem = _secilenYil;
            await LoadMuhasebeDataAsync();
        }

        private async void btnSonrakiAy_Click(object sender, RoutedEventArgs e)
        {
            if (_secilenAy < 12)
            {
                _secilenAy++;
            }
            else
            {
                _secilenAy = 1;
                _secilenYil++;
            }

            cmbAy.SelectedIndex = _secilenAy - 1;
            cmbYil.SelectedItem = _secilenYil;
            await LoadMuhasebeDataAsync();
        }

        private async void btnYenile_Click(object sender, RoutedEventArgs e)
        {
            await LoadMuhasebeDataAsync();
        }

        // ================= SEKME YÖNETİMİ =================
        private void UpdateTabVisuals()
        {
            var activeBg = (Brush)new BrushConverter().ConvertFrom("#252D3D");
            var inactiveBg = (Brush)new BrushConverter().ConvertFrom("#151923");
            var goldColor = (Brush)new BrushConverter().ConvertFrom("#FFD026");
            var cyanColor = (Brush)new BrushConverter().ConvertFrom("#38BDF8");
            var greenColor = (Brush)new BrushConverter().ConvertFrom("#84CC16");
            var normalColor = (Brush)new BrushConverter().ConvertFrom("#94A3B8");

            tabToptancilar.Background = _currentTab == 1 ? activeBg : inactiveBg;
            tabToptancilar.Foreground = _currentTab == 1 ? goldColor : normalColor;

            tabGiderler.Background = _currentTab == 2 ? activeBg : inactiveBg;
            tabGiderler.Foreground = _currentTab == 2 ? goldColor : normalColor;

            tabGunluk.Background = _currentTab == 3 ? activeBg : inactiveBg;
            tabGunluk.Foreground = _currentTab == 3 ? goldColor : normalColor;

            tabCariler.Background = _currentTab == 4 ? activeBg : inactiveBg;
            tabCariler.Foreground = _currentTab == 4 ? cyanColor : normalColor;

            tabVeresiye.Background = _currentTab == 5 ? activeBg : inactiveBg;
            tabVeresiye.Foreground = _currentTab == 5 ? greenColor : normalColor;

            gridToptanci.Visibility = _currentTab == 1 ? Visibility.Visible : Visibility.Collapsed;
            gridGiderler.Visibility = _currentTab == 2 ? Visibility.Visible : Visibility.Collapsed;
            gridGunluk.Visibility = _currentTab == 3 ? Visibility.Visible : Visibility.Collapsed;
            gridCariAlacaklar.Visibility = _currentTab == 4 ? Visibility.Visible : Visibility.Collapsed;
            gridVeresiyeAlacaklar.Visibility = _currentTab == 5 ? Visibility.Visible : Visibility.Collapsed;

            btnToptanciOdemeAc.Visibility = Visibility.Collapsed;
            btnGiderEkleAc.Visibility = _currentTab == 2 ? Visibility.Visible : Visibility.Collapsed;

            if (_currentTab == 1)
            {
                txtAktifSekmeBaslik.Text = "📦 Kullanılan Parça Maliyetleri";
                txtAktifSekmeAltBaslik.Text = "Bu ay servis ve satışlarda kullanılan parçaların maliyet dökümü (Toptancı ödemeleri Toptancı Yönetimi modülünden yapılır)";
                txtArama.Tag = "Parça veya toptancı adıyla ara...";
            }
            else if (_currentTab == 2)
            {
                txtAktifSekmeBaslik.Text = "🏢 Dükkan Sabit ve Genel Giderleri";
                txtAktifSekmeAltBaslik.Text = "Kira, fatura, personel ve diğer işletme masrafları";
                txtArama.Tag = "Kategori veya açıklamayla ara...";
            }
            else if (_currentTab == 3)
            {
                txtAktifSekmeBaslik.Text = "📈 Günlük Kasa & Ciro Dağılımı";
                txtAktifSekmeAltBaslik.Text = "Seçilen ayın gün bazında ciro, parça maliyeti ve net kasa dökümü";
                txtArama.Tag = "Güne göre ara...";
            }
            else if (_currentTab == 4)
            {
                txtAktifSekmeBaslik.Text = "👥 Bekleyen Cari Hesap Alacakları";
                txtAktifSekmeAltBaslik.Text = "Bayi, firma ve kurumsal carilerden kalan açık alacak bakiyeleri";
                txtArama.Tag = "Cari veya bayi adıyla ara...";
            }
            else if (_currentTab == 5)
            {
                txtAktifSekmeBaslik.Text = "📝 Bekleyen Veresiye Defteri Alacakları";
                txtAktifSekmeAltBaslik.Text = "Bireysel müşterilerin bekleyen veresiye borç kayıtları ve vadeleri";
                txtArama.Tag = "Müşteri adı veya telefonla ara...";
            }
        }

        private void tabToptancilar_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 1;
            UpdateTabVisuals();
            ApplyTabFilter();
        }

        private void tabGiderler_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 2;
            UpdateTabVisuals();
            ApplyTabFilter();
        }

        private void tabGunluk_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 3;
            UpdateTabVisuals();
            ApplyTabFilter();
        }

        private void tabCariler_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 4;
            UpdateTabVisuals();
            ApplyTabFilter();
        }

        private void tabVeresiye_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 5;
            UpdateTabVisuals();
            ApplyTabFilter();
        }

        private void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyTabFilter();
        }

        private void ApplyTabFilter()
        {
            string q = txtArama.Text.Trim().ToLowerInvariant();

            if (_currentTab == 1)
            {
                if (string.IsNullOrEmpty(q))
                    gridToptanci.ItemsSource = _ozetData.ToptanciAlimlari;
                else
                    gridToptanci.ItemsSource = _ozetData.ToptanciAlimlari?.Where(x =>
                        (x.ToptanciAdi != null && x.ToptanciAdi.ToLowerInvariant().Contains(q)) ||
                        (x.ParcaAdi != null && x.ParcaAdi.ToLowerInvariant().Contains(q)) ||
                        (x.Aciklama != null && x.Aciklama.ToLowerInvariant().Contains(q))).ToList();
            }
            else if (_currentTab == 2)
            {
                if (string.IsNullOrEmpty(q))
                    gridGiderler.ItemsSource = _ozetData.DigerGiderlerListesi;
                else
                    gridGiderler.ItemsSource = _ozetData.DigerGiderlerListesi?.Where(x =>
                        (x.Kategori != null && x.Kategori.ToLowerInvariant().Contains(q)) ||
                        (x.Aciklama != null && x.Aciklama.ToLowerInvariant().Contains(q))).ToList();
            }
            else if (_currentTab == 3)
            {
                if (string.IsNullOrEmpty(q))
                    gridGunluk.ItemsSource = _ozetData.GunlukDöküm;
                else
                    gridGunluk.ItemsSource = _ozetData.GunlukDöküm?.Where(x =>
                        x.Gun.ToString().Contains(q) ||
                        x.Tarih.ToString("dd.MM.yyyy").Contains(q)).ToList();
            }
            else if (_currentTab == 4)
            {
                if (string.IsNullOrEmpty(q))
                    gridCariAlacaklar.ItemsSource = _ozetData.CariAlacaklar;
                else
                    gridCariAlacaklar.ItemsSource = _ozetData.CariAlacaklar?.Where(x =>
                        (x.AdSoyadUnvan != null && x.AdSoyadUnvan.ToLowerInvariant().Contains(q)) ||
                        (x.BayiAdi != null && x.BayiAdi.ToLowerInvariant().Contains(q)) ||
                        (x.Telefon != null && x.Telefon.Contains(q))).ToList();
            }
            else if (_currentTab == 5)
            {
                if (string.IsNullOrEmpty(q))
                    gridVeresiyeAlacaklar.ItemsSource = _ozetData.VeresiyeAlacaklar;
                else
                    gridVeresiyeAlacaklar.ItemsSource = _ozetData.VeresiyeAlacaklar?.Where(x =>
                        (x.MusteriAdi != null && x.MusteriAdi.ToLowerInvariant().Contains(q)) ||
                        (x.Telefon != null && x.Telefon.Contains(q)) ||
                        (x.Aciklama != null && x.Aciklama.ToLowerInvariant().Contains(q)) ||
                        (x.Durum != null && x.Durum.ToLowerInvariant().Contains(q))).ToList();
            }
        }

        // ================= POPUP İŞLEMLERİ =================
        private async void btnToptanciOdemeAc_Click(object sender, RoutedEventArgs e)
        {
            if (_toptancilar == null || _toptancilar.Count == 0)
            {
                await LoadToptancilarAsync();
            }

            pnlOdemePopup.Visibility = Visibility.Visible;
            GuncelleSeciliToptanciBorcu();

            txtPopupOdemeTutar.Text = "0";
            txtPopupOdemeAciklama.Text = "";
            txtPopupOdemeTutar.Focus();
            txtPopupOdemeTutar.SelectAll();
        }

        private void GuncelleSeciliToptanciBorcu()
        {
            if (cmbPopupToptanci?.SelectedItem is ToptanciListeDto selected)
            {
                decimal borc = selected.GuncelBorc;
                decimal usdKur = _ozetData?.UsdKur > 0 ? _ozetData.UsdKur : 38.50m;
                decimal borcTl = Math.Round(borc * usdKur, 2);

                txtPopupToptanciBorc.Text = $"$ {borc:N2}";
                txtPopupToptanciBorcTl.Text = $"(~{borcTl:N2} ₺)";

                if (borc > 0)
                {
                    txtPopupToptanciBorc.Foreground = (Brush)new BrushConverter().ConvertFrom("#EF4444");
                    if (btnPopupBorcuDoldur != null) btnPopupBorcuDoldur.IsEnabled = true;
                }
                else
                {
                    txtPopupToptanciBorc.Foreground = (Brush)new BrushConverter().ConvertFrom("#10B981");
                    txtPopupToptanciBorc.Text = "$ 0.00 (Borç Yok)";
                    txtPopupToptanciBorcTl.Text = "";
                    if (btnPopupBorcuDoldur != null) btnPopupBorcuDoldur.IsEnabled = false;
                }
            }
            else
            {
                if (txtPopupToptanciBorc != null) txtPopupToptanciBorc.Text = "$ 0.00";
                if (txtPopupToptanciBorcTl != null) txtPopupToptanciBorcTl.Text = "";
                if (btnPopupBorcuDoldur != null) btnPopupBorcuDoldur.IsEnabled = false;
            }
        }

        private void cmbPopupToptanci_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            GuncelleSeciliToptanciBorcu();
        }

        private void btnPopupBorcuDoldur_Click(object sender, RoutedEventArgs e)
        {
            if (cmbPopupToptanci.SelectedItem is ToptanciListeDto selected && selected.GuncelBorc > 0)
            {
                txtPopupOdemeTutar.Text = selected.GuncelBorc.ToString("0.##", CultureInfo.InvariantCulture);
                txtPopupOdemeTutar.Focus();
                txtPopupOdemeTutar.SelectAll();
            }
        }

        private void btnGiderEkleAc_Click(object sender, RoutedEventArgs e)
        {
            pnlGiderPopup.Visibility = Visibility.Visible;
            txtPopupGiderTutar.Text = "0";
            txtPopupGiderAciklama.Text = "";
            txtPopupGiderTutar.Focus();
            txtPopupGiderTutar.SelectAll();
        }

        private void btnPopupKapat_Click(object sender, RoutedEventArgs e)
        {
            pnlOdemePopup.Visibility = Visibility.Collapsed;
            pnlGiderPopup.Visibility = Visibility.Collapsed;
        }

        private async void btnPopupOdemeKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (cmbPopupToptanci.SelectedValue == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir toptancı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtPopupOdemeTutar.Text, out decimal tutar) || tutar <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir ödeme tutarı girin (örn: 100.50 veya 100,50).", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dto = new ToptanciOdemeKaydetDto
            {
                ToptanciID = Convert.ToInt32(cmbPopupToptanci.SelectedValue),
                OdemeTutari = tutar,
                Aciklama = txtPopupOdemeAciklama.Text.Trim(),
                Tarih = new DateTime(_secilenYil, _secilenAy, Math.Min(DateTime.Now.Day, DateTime.DaysInMonth(_secilenYil, _secilenAy)))
            };

            var (success, msg) = await MuhasebeService.ToptanciOdemeYapAsync(dto);
            if (success)
            {
                pnlOdemePopup.Visibility = Visibility.Collapsed;
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Toptancı ödemesi başarıyla kaydedildi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadMuhasebeDataAsync();
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnPopupGiderKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (!alpsoftservistakip.Helpers.PriceParser.TryParse(txtPopupGiderTutar.Text, out decimal tutar) || tutar <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir gider tutarı girin (örn: 100.50 veya 100,50).", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dto = new AylikGiderKaydetDto
            {
                Kategori = cmbPopupGiderKategori.SelectedItem?.ToString() ?? "Diğer Gider",
                Aciklama = txtPopupGiderAciklama.Text.Trim(),
                Tutar = tutar,
                OdemeTuru = "Nakit",
                Tarih = new DateTime(_secilenYil, _secilenAy, Math.Min(DateTime.Now.Day, DateTime.DaysInMonth(_secilenYil, _secilenAy)))
            };

            var (success, msg) = await MuhasebeService.GiderEkleAsync(dto);
            if (success)
            {
                pnlGiderPopup.Visibility = Visibility.Collapsed;
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Aylık gider başarıyla kaydedildi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadMuhasebeDataAsync();
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnAylikVeresiyeWhatsApp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn && btn.Tag is AylikVeresiyeAlacakItemDto item)
                {
                    if (string.IsNullOrWhiteSpace(item.Telefon))
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu müşteriye ait telefon numarası bulunamadı!", "Telefon Eksik", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var waRes = await NotificationService.SendVeresiyeHatirlatmaWhatsAppAsync(
                        item.Telefon,
                        item.MusteriAdi,
                        item.KalanBorc,
                        item.VadeTarihi,
                        item.Aciklama
                    );

                    if (!waRes.Success)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp mesajı gönderilemedi: " + waRes.ErrorMessage, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else if (waRes.SentViaServer)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Hatırlatma mesajı şirket WhatsApp hattınız üzerinden {item.MusteriAdi} kişisine gönderildi.", "WhatsApp Gönderildi", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp hatırlatması gönderilirken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcelAktar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_ozetData == null)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Dışa aktarılacak mali bilanço verisi henüz yüklenmedi.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var sfd = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel CSV Dosyası (*.csv)|*.csv|Metin Dosyası (*.txt)|*.txt",
                    FileName = $"Aylik_Mali_Rapor_{_secilenYil}_{_secilenAy:D2}.csv",
                    Title = "Aylık Mali Muhasebe Raporunu Kaydet"
                };

                if (sfd.ShowDialog() == true)
                {
                    string csvContent = AylikMuhasebeCsvRaporuUret();
                    System.IO.File.WriteAllText(sfd.FileName, csvContent, System.Text.Encoding.UTF8);

                    var res = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        $"Aylık Mali Muhasebe Raporu başarıyla kaydedildi:\n{sfd.FileName}\n\nDosyayı şimdi Excel ile açmak ister misiniz?",
                        "Rapor Dışa Aktarıldı",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Information);

                    if (res == MessageBoxResult.Yes)
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Excel raporu oluşturulurken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string AylikMuhasebeCsvRaporuUret()
        {
            var sb = new System.Text.StringBuilder();

            string donemStr = txtSeciliDonemEtiket?.Text ?? $"{_secilenAy}/{_secilenYil}";
            string firma = NotificationService.GetGecerliFirmaAdi();

            // 1. Şirket & Başlık
            sb.AppendLine($"\"{firma.Replace("\"", "\"\"")}\"");
            sb.AppendLine($"\"AYLIK MALİ MUHASEBE VE FİNANSAL BİLANÇO RAPORU\"");
            sb.AppendLine($"\"Dönem:\";\"{donemStr}\"");
            sb.AppendLine($"\"Rapor Tarihi:\";\"{DateTime.Now:dd.MM.yyyy HH:mm}\"");
            sb.AppendLine();

            // 2. FİNANSAL ÖZET BİLANÇOSU
            sb.AppendLine("\"=== FİNANSAL ÖZET BİLANÇOSU ===\"");
            sb.AppendLine("\"Kalem\";\"Tutar (TL)\";\"Açıklama\"");
            sb.AppendLine($"\"Toplam Ciro (Servis Geliri)\";\"{_ozetData.ToplamGelir:N2}\";\"Nakit + Kart + Havale Toplamı\"");
            sb.AppendLine($"\"Toptancı Parça Maliyeti (TL)\";\"{_ozetData.ToptanciGideri:N2}\";\"Bu ay yapılan toptancı parça alımları\"");
            sb.AppendLine($"\"Sabit ve Genel Giderler\";\"{_ozetData.DigerGiderler:N2}\";\"Kira, fatura, personel vb.\"");
            sb.AppendLine($"\"NET KASA BİLANÇOSU (KÂR / ZARAR)\";\"{_ozetData.NetKar:N2}\";\"{(_ozetData.NetKar >= 0 ? "KÂR" : "ZARAR")}\"");
            sb.AppendLine($"\"Aktif Cari Alacakları\";\"{_ozetData.ToplamCariAlacak:N2}\";\"Bayi / Cari müşterilerden beklenen\"");
            sb.AppendLine($"\"Aktif Veresiye Alacakları\";\"{_ozetData.ToplamVeresiyeAlacak:N2}\";\"Müşteri açık veresiye borçları\"");
            sb.AppendLine($"\"Genel Kalan Toptancı Borcu\";\"{_ozetData.GenelKalanToptanciBorcu:N2} $\";\"Ödenecek toptancı borç bakiyesi\"");
            sb.AppendLine();

            // 3. VERESİYE ALACAKLAR LİSTESİ
            if (_ozetData.VeresiyeAlacaklar != null && _ozetData.VeresiyeAlacaklar.Count > 0)
            {
                sb.AppendLine("\"=== VERESİYE ALACAKLAR LİSTESİ ===\"");
                sb.AppendLine("\"Kayıt Tarihi\";\"Müşteri Adı\";\"Telefon\";\"Toplam Tutar\";\"Tahsil Edilen\";\"Kalan Borç\";\"Vade Tarihi\";\"Durum\";\"Açıklama\"");
                foreach (var v in _ozetData.VeresiyeAlacaklar)
                {
                    string vade = v.VadeTarihi.HasValue ? v.VadeTarihi.Value.ToString("dd.MM.yyyy") : "-";
                    sb.AppendLine($"\"{v.IslemTarihi:dd.MM.yyyy}\";\"{CleanCsv(v.MusteriAdi)}\";\"{CleanCsv(v.Telefon)}\";\"{v.ToplamTutar:N2}\";\"{v.OdenenTutar:N2}\";\"{v.KalanBorc:N2}\";\"{vade}\";\"{v.Durum}\";\"{CleanCsv(v.Aciklama)}\"");
                }
                sb.AppendLine();
            }

            // 4. CARİ ALACAKLAR LİSTESİ
            if (_ozetData.CariAlacaklar != null && _ozetData.CariAlacaklar.Count > 0)
            {
                sb.AppendLine("\"=== CARİ ALACAKLAR LİSTESİ ===\"");
                sb.AppendLine("\"Cari / Ünvan\";\"Bayi Adı\";\"Telefon\";\"Güncel Bakiye (Alacak)\";\"Bu Ay Borç\";\"Bu Ay Tahsilat\";\"Son İşlem Tarihi\"");
                foreach (var c in _ozetData.CariAlacaklar)
                {
                    string sonIslem = c.SonIslemTarihi.HasValue ? c.SonIslemTarihi.Value.ToString("dd.MM.yyyy") : "-";
                    sb.AppendLine($"\"{CleanCsv(c.AdSoyadUnvan)}\";\"{CleanCsv(c.BayiAdi)}\";\"{CleanCsv(c.Telefon)}\";\"{c.GuncelBakiye:N2}\";\"{c.BuAyBorc:N2}\";\"{c.BuAyTahsilat:N2}\";\"{sonIslem}\"");
                }
                sb.AppendLine();
            }

            // 5. TOPTANCI PARÇA ALIMLARI
            if (_ozetData.ToptanciAlimlari != null && _ozetData.ToptanciAlimlari.Count > 0)
            {
                sb.AppendLine("\"=== TOPTANCI PARÇA ALIMLARI ===\"");
                sb.AppendLine("\"Tarih\";\"Toptancı\";\"Parça Adı\";\"Adet\";\"Birim Fiyat ($)\";\"Toplam ($)\";\"Toplam (TL)\";\"Ödenen ($)\";\"Kalan Borç ($)\";\"Durum\";\"Açıklama\"");
                foreach (var t in _ozetData.ToptanciAlimlari)
                {
                    sb.AppendLine($"\"{t.IslemTarihi:dd.MM.yyyy}\";\"{CleanCsv(t.ToptanciAdi)}\";\"{CleanCsv(t.ParcaAdi)}\";\"{t.Adet}\";\"{t.BirimFiyati:N2}\";\"{t.ToplamTutar:N2}\";\"{t.ToplamTutarTl:N2}\";\"{t.OdenenTutar:N2}\";\"{t.BorcluTutar:N2}\";\"{t.Durum}\";\"{CleanCsv(t.Aciklama)}\"");
                }
                sb.AppendLine();
            }

            // 6. SABİT VE DİĞER GİDERLER
            if (_ozetData.DigerGiderlerListesi != null && _ozetData.DigerGiderlerListesi.Count > 0)
            {
                sb.AppendLine("\"=== SABİT VE GENEL GİDERLER ===\"");
                sb.AppendLine("\"Tarih\";\"Kategori\";\"Açıklama\";\"Ödeme Türü\";\"Tutar (TL)\"");
                foreach (var g in _ozetData.DigerGiderlerListesi)
                {
                    sb.AppendLine($"\"{g.IslemTarihi:dd.MM.yyyy HH:mm}\";\"{CleanCsv(g.Kategori)}\";\"{CleanCsv(g.Aciklama)}\";\"{g.OdemeTuru}\";\"{g.Tutar:N2}\"");
                }
                sb.AppendLine();
            }

            // 7. GÜNLÜK DAĞILIM
            if (_ozetData.GunlukDöküm != null && _ozetData.GunlukDöküm.Count > 0)
            {
                sb.AppendLine("\"=== GÜNLÜK CİRO VE DAĞILIM ===\"");
                sb.AppendLine("\"Gün\";\"Tarih\";\"Günlük Ciro\";\"Günlük Parça Maliyeti\";\"Günlük Net Kasa\"");
                foreach (var d in _ozetData.GunlukDöküm)
                {
                    sb.AppendLine($"\"{d.Gun}\";\"{d.Tarih:dd.MM.yyyy}\";\"{d.Gelir:N2}\";\"{d.Gider:N2}\";\"{d.Net:N2}\"");
                }
            }

            return sb.ToString();
        }

        private static string CleanCsv(string val)
        {
            if (string.IsNullOrEmpty(val)) return "";
            return val.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
