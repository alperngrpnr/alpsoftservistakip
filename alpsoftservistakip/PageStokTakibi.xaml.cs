using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace alpsoftservistakip
{
    public partial class PageStokTakibi : Page
    {
        private static List<StokUrunListeDto> _urunlerCache = new List<StokUrunListeDto>();
        private List<StokUrunListeDto> _tumUrunler = new List<StokUrunListeDto>();
        private List<StokUrunListeDto> _urunler = new List<StokUrunListeDto>();
        private List<StokTedarikciDto> _toptancilar = new List<StokTedarikciDto>();
        private List<ToptanciListeDto> _toptanciYonetimListesi = new List<ToptanciListeDto>();
        private List<StokMalAlimKayitDto> _tumMalAlimKayitlari = new List<StokMalAlimKayitDto>();
        private List<BranchDto> _subeler = new List<BranchDto>();

        private Task _urunlerYuklemeGorevi = null;
        private bool _isLoaded = false;
        private bool _autoOpenHizliSatis = false;
        private bool _filtreComboYukleniyor = false;
        private bool _malAlimComboYukleniyor = false;
        private string _aktifDurumFiltre = "Tumu"; // "Tumu", "Kritik", "Stokta"

        private StokUrunListeDto _seciliMalAlimUrun = null;
        private StokUrunListeDto _aktifGecmisUrun = null;

        public PageStokTakibi(bool openHizliSatis = false)
        {
            _autoOpenHizliSatis = openHizliSatis;
            InitializeComponent();

            if (_urunlerCache != null && _urunlerCache.Count > 0)
            {
                _tumUrunler = new List<StokUrunListeDto>(_urunlerCache);
                _urunler = new List<StokUrunListeDto>(_urunlerCache);
                dgUrunler.ItemsSource = _urunler;
            }

            if (openHizliSatis)
            {
                HizliSatisAc();
            }

            this.IsVisibleChanged += (s, e) =>
            {
                if (this.IsVisible && _isLoaded)
                {
                    _ = YenileTumVerilerAsync();
                }
            };
        }

        public void HizliSatisAc(StokUrunListeDto seciliUrun = null)
        {
            HizliSatisModaliniAc(seciliUrun);
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_autoOpenHizliSatis)
                {
                    _autoOpenHizliSatis = false;
                    HizliSatisAc();
                }

                if (OverlayHizliSatis.Visibility == Visibility.Visible)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_seciliHizliSatisUrun == null)
                        {
                            txtHizliSatisBarkod.Focus();
                            Keyboard.Focus(txtHizliSatisBarkod);
                        }
                    }), System.Windows.Threading.DispatcherPriority.Input);
                }

                var kurTask = DolarKurunuAlAsync();
                var subeTask = SubeleriYukleAsync();
                var toptanciTask = ToptancilariGetirAsync();
                _urunlerYuklemeGorevi = UrunleriGetirAsync();
                var satisTask = BugunSatislariGetir();

                await Task.WhenAll(kurTask, subeTask, toptanciTask, _urunlerYuklemeGorevi, satisTask);
                KurBilgisiniUrunlereYansit();
                FiltreSecenekleriniGuncelle();
                UygulaCanliFiltre();
                OzetleriGuncelle();
                _isLoaded = true;
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Stok ekranı yüklenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task YenileTumVerilerAsync()
        {
            try
            {
                await Task.WhenAll(UrunleriGetirAsync(), ToptancilariGetirAsync(), BugunSatislariGetir());
                OzetleriGuncelle();
            }
            catch { }
        }

        private void KurBilgisiniUrunlereYansit()
        {
            decimal kur = _guncelDolarKuru > 0 ? _guncelDolarKuru : DovizKuruHelper.GuncelUsdKur;
            if (kur <= 0) kur = 38.50m;
            if (_tumUrunler != null)
            {
                foreach (var u in _tumUrunler)
                {
                    u.Kur = kur;
                }
            }
        }

        #region ŞUBE, TOPTANCI VE ÜRÜN VERİ YÜKLEME

        private async Task SubeleriYukleAsync()
        {
            try
            {
                var branches = await alpsoftservistakip.Services.BranchService.GetBranchesAsync();
                _subeler = new List<BranchDto>
                {
                    new BranchDto { BranchId = 0, BranchName = "Tüm Şubeler" }
                };
                if (branches != null && branches.Count > 0)
                {
                    _subeler.AddRange(branches);
                }

                cmbSubeFiltre.SelectionChanged -= cmbSubeFiltre_SelectionChanged;
                cmbSubeFiltre.ItemsSource = null;
                cmbSubeFiltre.ItemsSource = _subeler;
                cmbSubeFiltre.SelectedIndex = 0;
                cmbSubeFiltre.SelectionChanged += cmbSubeFiltre_SelectionChanged;
            }
            catch { }
        }

        private async Task ToptancilariGetirAsync()
        {
            try
            {
                var birlesik = new List<StokTedarikciDto>();
                var eklenenAdlar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());

                    // 1) Stok tedarikçileri
                    try
                    {
                        var respStok = await client.GetAsync(ApiConfig.Api + "/Stok/Tedarikciler");
                        if (respStok.IsSuccessStatusCode)
                        {
                            string json = await respStok.Content.ReadAsStringAsync();
                            var stokTed = JsonConvert.DeserializeObject<List<StokTedarikciDto>>(json) ?? new List<StokTedarikciDto>();
                            foreach (var t in stokTed)
                            {
                                if (string.IsNullOrWhiteSpace(t?.TedarikciAdi)) continue;
                                t.TedarikciAdi = t.TedarikciAdi.Trim();
                                if (eklenenAdlar.Add(t.TedarikciAdi))
                                    birlesik.Add(t);
                            }
                        }
                    }
                    catch { }

                    // 2) Toptancı Yönetimi tablosundaki toptancılar (şubeli ve genel)
                    var toptanciYonetim = new List<ToptanciListeDto>();
                    var toptanciUrls = new List<string> { ApiConfig.Api + "/Toptanci/liste" };
                    if (Class1.AktifSubeId > 0)
                        toptanciUrls.Insert(0, $"{ApiConfig.Api}/Toptanci/liste?branchId={Class1.AktifSubeId}");

                    foreach (var url in toptanciUrls)
                    {
                        try
                        {
                            var respTop = await client.GetAsync(url);
                            if (!respTop.IsSuccessStatusCode) continue;
                            string topJson = await respTop.Content.ReadAsStringAsync();
                            var topList = JsonConvert.DeserializeObject<List<ToptanciListeDto>>(topJson) ?? new List<ToptanciListeDto>();
                            foreach (var top in topList)
                            {
                                string ad = top?.FirmaAdi?.Trim();
                                if (string.IsNullOrWhiteSpace(ad)) continue;
                                if (!toptanciYonetim.Any(x => x.ID == top.ID))
                                    toptanciYonetim.Add(top);
                                if (eklenenAdlar.Add(ad))
                                {
                                    birlesik.Add(new StokTedarikciDto
                                    {
                                        TedarikciID = 0,
                                        TedarikciAdi = ad,
                                        Telefon = top.Telefon,
                                        Aciklama = top.Aciklama
                                    });
                                }
                            }
                        }
                        catch { }
                    }
                    _toptanciYonetimListesi = toptanciYonetim;
                }

                // 3) Ürün kartlarında kayıtlı tedarikçi adları varsa onları da ekle
                if (_tumUrunler != null)
                {
                    foreach (var u in _tumUrunler)
                    {
                        string ad = u?.ToptanciAdi?.Trim();
                        if (!string.IsNullOrWhiteSpace(ad) && eklenenAdlar.Add(ad))
                        {
                            birlesik.Add(new StokTedarikciDto
                            {
                                TedarikciID = u.ToptanciID ?? 0,
                                TedarikciAdi = ad
                            });
                        }
                    }
                }

                _toptancilar = birlesik
                    .OrderBy(x => x.TedarikciAdi, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                if (cmbMalAlimToptanci != null)
                {
                    string mevcutText = cmbMalAlimToptanci.Text;
                    cmbMalAlimToptanci.ItemsSource = null;
                    cmbMalAlimToptanci.ItemsSource = _toptancilar;
                    if (!string.IsNullOrWhiteSpace(mevcutText))
                        cmbMalAlimToptanci.Text = mevcutText;
                }
            }
            catch { }
        }

        private void cmbSubeFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UrunleriGetir();
        }

        private async Task UrunleriGetirAsync()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string url = ApiConfig.Api + "/Stok/Listele";

                    int branchId = 0;
                    if (cmbSubeFiltre?.SelectedValue != null)
                        int.TryParse(cmbSubeFiltre.SelectedValue.ToString(), out branchId);

                    if (branchId > 0)
                    {
                        url += "?branchId=" + branchId;
                    }

                    HttpResponseMessage response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ürünler alınamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    List<StokUrunListeDto> liste = JsonConvert.DeserializeObject<List<StokUrunListeDto>>(json) ?? new List<StokUrunListeDto>();

                    decimal kur = _guncelDolarKuru > 0 ? _guncelDolarKuru : DovizKuruHelper.GuncelUsdKur;
                    if (kur <= 0) kur = 38.50m;
                    foreach (var item in liste)
                    {
                        item.Kur = kur;
                    }

                    _tumUrunler = liste;
                    if (branchId == 0)
                    {
                        _urunlerCache = new List<StokUrunListeDto>(liste);
                    }

                    FiltreSecenekleriniGuncelle();
                    UygulaCanliFiltre();
                    OzetleriGuncelle();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ürünler yüklenirken hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UrunleriGetir(string filtre = "")
        {
            if (!string.IsNullOrWhiteSpace(filtre) && txtGenelArama != null && txtGenelArama.Text != filtre)
            {
                txtGenelArama.Text = filtre;
            }
            _urunlerYuklemeGorevi = UrunleriGetirAsync();
        }

        private async Task BugunSatislariGetir()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    HttpResponseMessage response = await client.GetAsync(ApiConfig.Api + "/Stok/BugunSatislar");

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    List<SonSatisDto> liste = JsonConvert.DeserializeObject<List<SonSatisDto>>(json) ?? new List<SonSatisDto>();

                    decimal kur = _guncelDolarKuru > 0 ? _guncelDolarKuru : DovizKuruHelper.GuncelUsdKur;
                    if (kur <= 0) kur = 38.50m;

                    decimal toplamUsd = liste.Sum(x => x.ToplamTutar);
                    decimal toplamTl = Math.Round(toplamUsd * kur, 2);

                    if (lblBugunSatisTutar != null)
                        lblBugunSatisTutar.Text = $"${toplamUsd:N2}";

                    if (lblBugunSatisAlt != null)
                        lblBugunSatisAlt.Text = liste.Count > 0
                            ? $"{liste.Count} işlem (≈ {toplamTl:N0} ₺) • Geçmiş →"
                            : "Bugün henüz satış yok • Geçmiş →";
                }
            }
            catch { }
        }

        #endregion

        #region CANLI AKILLI FİLTRELEME VE ÖZET KPI KARTLARI

        private void FiltreSecenekleriniGuncelle()
        {
            if (cmbKategoriFiltre == null || cmbToptanciFiltre == null) return;

            _filtreComboYukleniyor = true;
            try
            {
                string oncekiKategori = cmbKategoriFiltre.SelectedItem as string;
                string oncekiToptanci = cmbToptanciFiltre.SelectedItem as string;

                var kategoriler = new List<string> { "Tüm Kategoriler" };
                if (_tumUrunler != null)
                {
                    kategoriler.AddRange(
                        _tumUrunler
                            .Select(x => x.Kategori?.Trim())
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                            .Distinct(StringComparer.CurrentCultureIgnoreCase)
                            .OrderBy(x => x));
                }
                cmbKategoriFiltre.ItemsSource = kategoriler;
                cmbKategoriFiltre.SelectedItem = (!string.IsNullOrEmpty(oncekiKategori) && kategoriler.Contains(oncekiKategori))
                    ? oncekiKategori
                    : "Tüm Kategoriler";

                var toptanciAdlari = new List<string> { "Tüm Toptancılar", "Toptancısı Belirtilmeyenler" };
                var eklenenler = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);

                if (_toptancilar != null)
                {
                    foreach (var t in _toptancilar.Where(x => !string.IsNullOrWhiteSpace(x.TedarikciAdi)))
                    {
                        eklenenler.Add(t.TedarikciAdi.Trim());
                    }
                }
                if (_tumUrunler != null)
                {
                    foreach (var u in _tumUrunler.Where(x => !string.IsNullOrWhiteSpace(x.ToptanciAdi)))
                    {
                        eklenenler.Add(u.ToptanciAdi.Trim());
                    }
                }

                toptanciAdlari.AddRange(eklenenler.OrderBy(x => x));
                cmbToptanciFiltre.ItemsSource = toptanciAdlari;
                cmbToptanciFiltre.SelectedItem = (!string.IsNullOrEmpty(oncekiToptanci) && toptanciAdlari.Contains(oncekiToptanci))
                    ? oncekiToptanci
                    : "Tüm Toptancılar";
            }
            finally
            {
                _filtreComboYukleniyor = false;
            }
        }

        private void UygulaCanliFiltre()
        {
            if (_tumUrunler == null)
            {
                _urunler = new List<StokUrunListeDto>();
                if (dgUrunler != null) dgUrunler.ItemsSource = _urunler;
                return;
            }

            IEnumerable<StokUrunListeDto> sorgu = _tumUrunler;

            // 1. Akıllı Metin / Barkod / Toptancı Araması
            string arama = txtGenelArama?.Text?.Trim() ?? "";
            if (!string.IsNullOrWhiteSpace(arama))
            {
                sorgu = sorgu.Where(u =>
                    (!string.IsNullOrEmpty(u.UrunAdi) && TurkishStringHelper.Contains(u.UrunAdi, arama)) ||
                    (!string.IsNullOrEmpty(u.Barkod) && TurkishStringHelper.Contains(u.Barkod, arama)) ||
                    (!string.IsNullOrEmpty(u.UrunKodu) && TurkishStringHelper.Contains(u.UrunKodu, arama)) ||
                    (!string.IsNullOrEmpty(u.Marka) && TurkishStringHelper.Contains(u.Marka, arama)) ||
                    (!string.IsNullOrEmpty(u.Model) && TurkishStringHelper.Contains(u.Model, arama)) ||
                    (!string.IsNullOrEmpty(u.Kategori) && TurkishStringHelper.Contains(u.Kategori, arama)) ||
                    (!string.IsNullOrEmpty(u.UrunTuru) && TurkishStringHelper.Contains(u.UrunTuru, arama)) ||
                    (!string.IsNullOrEmpty(u.ToptanciAdi) && TurkishStringHelper.Contains(u.ToptanciAdi, arama)));
            }

            // 2. Kategori Seçimi
            string seciliKategori = cmbKategoriFiltre?.SelectedItem as string;
            if (!string.IsNullOrWhiteSpace(seciliKategori) && seciliKategori != "Tüm Kategoriler")
            {
                sorgu = sorgu.Where(u => !string.IsNullOrWhiteSpace(u.Kategori) &&
                                         TurkishStringHelper.IsMatch(u.Kategori.Trim(), seciliKategori));
            }

            // 3. Toptancı (Kimden Alındı) Seçimi
            string seciliToptanci = cmbToptanciFiltre?.SelectedItem as string;
            if (!string.IsNullOrWhiteSpace(seciliToptanci) && seciliToptanci != "Tüm Toptancılar")
            {
                if (seciliToptanci == "Toptancısı Belirtilmeyenler")
                {
                    sorgu = sorgu.Where(u => string.IsNullOrWhiteSpace(u.ToptanciAdi));
                }
                else
                {
                    sorgu = sorgu.Where(u => !string.IsNullOrWhiteSpace(u.ToptanciAdi) &&
                                             TurkishStringHelper.IsMatch(u.ToptanciAdi.Trim(), seciliToptanci));
                }
            }

            // 4. Durum Hapları (Tümü / Kritik / Stokta Var)
            if (_aktifDurumFiltre == "Kritik")
            {
                sorgu = sorgu.Where(u => u.IsKritik);
            }
            else if (_aktifDurumFiltre == "Stokta")
            {
                sorgu = sorgu.Where(u => u.MevcutStok > 0);
            }

            _urunler = sorgu.ToList();
            if (dgUrunler != null)
            {
                dgUrunler.ItemsSource = _urunler;
            }
        }

        private void GuncelleDurumPillGörünümü()
        {
            if (btnPillTumu == null || btnPillKritik == null || btnPillStokta == null) return;

            // Tümü
            if (_aktifDurumFiltre == "Tumu")
            {
                btnPillTumu.Background = BrushFromHex("#FFD026");
                btnPillTumu.Foreground = BrushFromHex("#121418");
                btnPillTumu.BorderThickness = new Thickness(0);
            }
            else
            {
                btnPillTumu.Background = BrushFromHex("#1E293B");
                btnPillTumu.Foreground = BrushFromHex("#CBD5E1");
                btnPillTumu.BorderThickness = new Thickness(0);
            }

            // Kritik
            if (_aktifDurumFiltre == "Kritik")
            {
                btnPillKritik.Background = BrushFromHex("#EF4444");
                btnPillKritik.Foreground = Brushes.White;
                btnPillKritik.BorderThickness = new Thickness(0);
            }
            else
            {
                btnPillKritik.Background = BrushFromHex("#1E293B");
                btnPillKritik.Foreground = BrushFromHex("#FCA5A5");
                btnPillKritik.BorderThickness = new Thickness(0);
            }

            // Stokta Var
            if (_aktifDurumFiltre == "Stokta")
            {
                btnPillStokta.Background = BrushFromHex("#10B981");
                btnPillStokta.Foreground = Brushes.White;
                btnPillStokta.BorderThickness = new Thickness(0);
            }
            else
            {
                btnPillStokta.Background = BrushFromHex("#1E293B");
                btnPillStokta.Foreground = BrushFromHex("#CBD5E1");
                btnPillStokta.BorderThickness = new Thickness(0);
            }
        }

        private static SolidColorBrush BrushFromHex(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }

        private void OzetleriGuncelle()
        {
            var kaynak = _tumUrunler ?? new List<StokUrunListeDto>();

            int toplamCesit = kaynak.Count;
            int toplamRafAdet = kaynak.Sum(x => Math.Max(0, x.MevcutStok));
            decimal stokDegeriUsd = kaynak.Sum(x => x.AlisFiyati * Math.Max(0, x.MevcutStok));
            int kritikSayisi = kaynak.Count(x => x.IsKritik);

            decimal kur = _guncelDolarKuru > 0 ? _guncelDolarKuru : DovizKuruHelper.GuncelUsdKur;
            if (kur <= 0) kur = 38.50m;
            decimal stokDegeriTl = Math.Round(stokDegeriUsd * kur, 2);

            if (lblToplamUrun != null)
                lblToplamUrun.Text = $"{toplamCesit} Çeşit";

            if (lblToplamStokAdet != null)
                lblToplamStokAdet.Text = $"Toplam {toplamRafAdet} adet ürün rafta";

            if (lblStokDegeri != null)
                lblStokDegeri.Text = $"${stokDegeriUsd:N2}";

            if (lblStokDegeriTl != null)
                lblStokDegeriTl.Text = $"≈ {stokDegeriTl:N2} ₺ (Kur: {kur:N2})";

            if (lblKritikSayi != null)
                lblKritikSayi.Text = $"{kritikSayisi} Ürün";

            if (lblKritikStokYok != null)
                lblKritikStokYok.Text = kritikSayisi > 0
                    ? "Kritik / bitenleri görmek için tıklayın"
                    : "Tüm ürünlerin stoğu yeterli 👍";
        }

        private void txtGenelArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (lblAramaPlaceholder != null)
            {
                lblAramaPlaceholder.Visibility = string.IsNullOrEmpty(txtGenelArama.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            UygulaCanliFiltre();
        }

        private void txtGenelArama_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string aranan = txtGenelArama.Text?.Trim() ?? "";
                if (!string.IsNullOrWhiteSpace(aranan) && _tumUrunler != null)
                {
                    // Barkod okuyucuyla okutulup Enter basıldığında birebir eşleşme varsa direkt seç ve Hızlı Satış'ı hazırla
                    var tamEslesen = _tumUrunler.FirstOrDefault(x =>
                        (!string.IsNullOrWhiteSpace(x.Barkod) && TurkishStringHelper.IsMatch(x.Barkod.Trim(), aranan)) ||
                        (!string.IsNullOrWhiteSpace(x.UrunKodu) && TurkishStringHelper.IsMatch(x.UrunKodu.Trim(), aranan)));

                    if (tamEslesen != null)
                    {
                        dgUrunler.SelectedItem = tamEslesen;
                        dgUrunler.ScrollIntoView(tamEslesen);
                    }
                }
            }
        }

        private void FiltreCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_filtreComboYukleniyor) return;
            UygulaCanliFiltre();
        }

        private void btnPillTumu_Click(object sender, RoutedEventArgs e)
        {
            _aktifDurumFiltre = "Tumu";
            chkKritikStok.IsChecked = false;
            GuncelleDurumPillGörünümü();
            UygulaCanliFiltre();
        }

        private void btnPillKritik_Click(object sender, RoutedEventArgs e)
        {
            _aktifDurumFiltre = _aktifDurumFiltre == "Kritik" ? "Tumu" : "Kritik";
            chkKritikStok.IsChecked = _aktifDurumFiltre == "Kritik";
            GuncelleDurumPillGörünümü();
            UygulaCanliFiltre();
        }

        private void btnPillStokta_Click(object sender, RoutedEventArgs e)
        {
            _aktifDurumFiltre = _aktifDurumFiltre == "Stokta" ? "Tumu" : "Stokta";
            chkKritikStok.IsChecked = false;
            GuncelleDurumPillGörünümü();
            UygulaCanliFiltre();
        }

        private void btnFiltreTemizle_Click(object sender, RoutedEventArgs e)
        {
            _filtreComboYukleniyor = true;
            try
            {
                txtGenelArama.Clear();
                if (cmbKategoriFiltre.Items.Count > 0) cmbKategoriFiltre.SelectedIndex = 0;
                if (cmbToptanciFiltre.Items.Count > 0) cmbToptanciFiltre.SelectedIndex = 0;
                _aktifDurumFiltre = "Tumu";
                chkKritikStok.IsChecked = false;
                GuncelleDurumPillGörünümü();
            }
            finally
            {
                _filtreComboYukleniyor = false;
            }
            UygulaCanliFiltre();
        }

        private void kpiTumu_Click(object sender, MouseButtonEventArgs e)
        {
            btnFiltreTemizle_Click(sender, e);
        }

        private void pnlKritikStok_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            btnPillKritik_Click(sender, e);
        }

        private void kpiBugunSatis_Click(object sender, MouseButtonEventArgs e)
        {
            btnSatisGecmisi_Click(sender, e);
        }

        #endregion

        #region ÜST AKSİYONLAR VE TABLO SATIR İŞLEMLERİ

        private void ExecuteOnMainWindow(Action<Window3> action)
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window3 mainWindow)
                {
                    action(mainWindow);
                    return;
                }
            }
            if (Application.Current.MainWindow is Window3 main)
            {
                action(main);
            }
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            ExecuteOnMainWindow(main => main.GoBack());
        }

        private void btnMalAlimAc_Click(object sender, RoutedEventArgs e)
        {
            var secili = dgUrunler.SelectedItem as StokUrunListeDto;
            MalAlimModaliniAc(secili);
        }

        private void btnYeniUrun_Click(object sender, RoutedEventArgs e)
        {
            var page = new PageStokUrunEkle();
            page.OnIslemTamamlandi = async () =>
            {
                await YenileTumVerilerAsync();
            };
            ExecuteOnMainWindow(main => main.ShowOverlayPage(page));
        }

        private void btnSatisYap_Click(object sender, RoutedEventArgs e)
        {
            ExecuteOnMainWindow(main => main.ShowOverlayPage(new PageStokSatis()));
        }

        private void btnDigerIslemler_Click(object sender, RoutedEventArgs e)
        {
            if (btnDigerIslemler?.ContextMenu != null)
            {
                btnDigerIslemler.ContextMenu.PlacementTarget = btnDigerIslemler;
                btnDigerIslemler.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
                btnDigerIslemler.ContextMenu.IsOpen = true;
            }
        }

        private void btnKategoriYonetimi_Click(object sender, RoutedEventArgs e)
        {
            ExecuteOnMainWindow(main => main.ShowOverlayPage(new PageKategoriYonetimi()));
        }

        private void btnTopluBarkodBas_Click(object sender, RoutedEventArgs e)
        {
            WindowBarkodYazdir win = new WindowBarkodYazdir();
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();
        }

        private void btnSatisGecmisi_Click(object sender, RoutedEventArgs e)
        {
            ExecuteOnMainWindow(main => main.ShowOverlayPage(new PageSatisGecmisi()));
        }

        private StokUrunListeDto ResolveRowDto(object sender)
        {
            if (sender is FrameworkElement fe)
            {
                if (fe.DataContext is StokUrunListeDto direct)
                    return direct;

                if (fe is MenuItem mi && mi.Parent is ContextMenu cm)
                {
                    if (cm.DataContext is StokUrunListeDto cmDto)
                        return cmDto;
                    if ((cm.PlacementTarget as FrameworkElement)?.DataContext is StokUrunListeDto targetDto)
                        return targetDto;
                }
            }
            return dgUrunler?.SelectedItem as StokUrunListeDto;
        }

        private void dgUrunler_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // Satır içindeki butonlara tıklandıysa çift tıklama tetiklenmesin
            if (e.OriginalSource is DependencyObject dep)
            {
                while (dep != null && !(dep is DataGridRow))
                {
                    if (dep is Button) return;
                    dep = VisualTreeHelper.GetParent(dep);
                }
            }

            if (dgUrunler.SelectedItem is StokUrunListeDto secili)
            {
                UrunGecmisModaliniAc(secili);
            }
        }

        private async void btnRowStokAzalt_Click(object sender, RoutedEventArgs e)
        {
            var urun = ResolveRowDto(sender);
            if (urun == null) return;
            if (urun.MevcutStok <= 0) return;

            await HizliStokAdetDegistirAsync(urun, -1);
        }

        private async void btnRowStokArtir_Click(object sender, RoutedEventArgs e)
        {
            var urun = ResolveRowDto(sender);
            if (urun == null) return;

            await HizliStokAdetDegistirAsync(urun, +1);
        }

        private async Task HizliStokAdetDegistirAsync(StokUrunListeDto urun, int degisim)
        {
            int eskiStok = urun.MevcutStok;
            int yeniStok = Math.Max(0, eskiStok + degisim);
            if (yeniStok == eskiStok) return;

            // Anında akıcı arayüz güncellemesi
            urun.MevcutStok = yeniStok;
            OzetleriGuncelle();

            try
            {
                int? branchId = null;
                if (cmbSubeFiltre?.SelectedValue != null && int.TryParse(cmbSubeFiltre.SelectedValue.ToString(), out int bId) && bId > 0)
                    branchId = bId;
                else if (Class1.AktifSubeId > 0)
                    branchId = Class1.AktifSubeId;

                var istek = new HizliStokDegistirDto
                {
                    UrunID = urun.UrunID,
                    Degisim = degisim,
                    BranchID = branchId,
                    Aciklama = degisim > 0 ? "Tablodan hızlı stok artırımı (+1)" : "Tablodan hızlı stok düşümü (-1)"
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = JsonConvert.SerializeObject(istek);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var response = await client.PostAsync(ApiConfig.Api + "/Stok/HizliStokDegistir", content);

                    if (!response.IsSuccessStatusCode)
                    {
                        urun.MevcutStok = eskiStok;
                        OzetleriGuncelle();
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Stok güncellenemedi:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                urun.MevcutStok = eskiStok;
                OzetleriGuncelle();
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Stok güncellenirken hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnRowMalAl_Click(object sender, RoutedEventArgs e)
        {
            var dto = ResolveRowDto(sender);
            MalAlimModaliniAc(dto);
        }

        private void btnRowGecmis_Click(object sender, RoutedEventArgs e)
        {
            var dto = ResolveRowDto(sender);
            if (dto != null)
            {
                UrunGecmisModaliniAc(dto);
            }
        }

        private void btnRowMenu_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.ContextMenu != null)
            {
                btn.ContextMenu.DataContext = btn.DataContext;
                btn.ContextMenu.PlacementTarget = btn;
                btn.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
                btn.ContextMenu.IsOpen = true;
            }
        }

        private void menuRowDuzenle_Click(object sender, RoutedEventArgs e)
        {
            var dto = ResolveRowDto(sender);
            if (dto != null && dto.UrunID > 0)
            {
                var page = new PageStokUrunEkle(dto.UrunID);
                page.OnIslemTamamlandi = async () =>
                {
                    await YenileTumVerilerAsync();
                };
                ExecuteOnMainWindow(main => main.ShowOverlayPage(page));
            }
        }

        private void menuRowBarkod_Click(object sender, RoutedEventArgs e)
        {
            var dto = ResolveRowDto(sender);
            if (dto != null)
            {
                WindowBarkodYazdir win = new WindowBarkodYazdir(dto);
                win.Owner = Window.GetWindow(this);
                win.ShowDialog();
            }
        }

        private void menuRowTransfer_Click(object sender, RoutedEventArgs e)
        {
            var dto = ResolveRowDto(sender);
            if (dto == null) return;

            try
            {
                int? branchId = null;
                if (cmbSubeFiltre?.SelectedValue != null)
                {
                    int bid = Convert.ToInt32(cmbSubeFiltre.SelectedValue);
                    if (bid > 0) branchId = bid;
                }

                var wnd = new StokTransferWindow(branchId, dto.UrunID);
                wnd.Owner = Window.GetWindow(this);
                if (wnd.ShowDialog() == true)
                {
                    _ = YenileTumVerilerAsync();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Transfer penceresi açılırken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void menuRowSil_Click(object sender, RoutedEventArgs e)
        {
            var dto = ResolveRowDto(sender);
            if (dto == null || dto.UrunID <= 0) return;

            var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"'{dto.UrunAdi}' ürününü silmek istediğinize emin misiniz?\n\nBu işlem geri alınamaz!",
                "Ürün Sil",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.DeleteAsync($"{ApiConfig.Api}/stok/urun-sil/{dto.UrunID}");
                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme işlemi başarısız:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("✅ Ürün başarıyla silindi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await YenileTumVerilerAsync();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region OVERLAY 1: 📥 BAĞIMSIZ MAL ALIM / STOK GİRİŞİ

        private async void MalAlimModaliniAc(StokUrunListeDto seciliUrun = null)
        {
            OverlayMalAlim.Visibility = Visibility.Visible;

            if (_toptancilar == null || _toptancilar.Count == 0)
            {
                await ToptancilariGetirAsync();
            }
            else
            {
                _ = ToptancilariGetirAsync();
            }

            cmbMalAlimUrun.SelectionChanged -= cmbMalAlimUrun_SelectionChanged;
            cmbMalAlimUrun.ItemsSource = _tumUrunler;
            cmbMalAlimToptanci.ItemsSource = null;
            cmbMalAlimToptanci.ItemsSource = _toptancilar;

            txtMalAlimAdet.Text = "1";
            txtMalAlimNot.Clear();
            chkMalAlimToptanciIsle.IsChecked = true;
            rbMalAlimPesin.IsChecked = true;
            pnlMalAlimOdemeDetay.Visibility = Visibility.Visible;
            pnlMalAlimKismiTutar.Visibility = Visibility.Collapsed;
            txtMalAlimOdenenUsd.Text = "0";

            if (seciliUrun != null)
            {
                cmbMalAlimUrun.SelectedItem = _tumUrunler.FirstOrDefault(x => x.UrunID == seciliUrun.UrunID) ?? seciliUrun;
                MalAlimUrunSecildiUygula(seciliUrun);
            }
            else
            {
                _seciliMalAlimUrun = null;
                cmbMalAlimUrun.SelectedIndex = -1;
                cmbMalAlimUrun.Text = "";
                cmbMalAlimToptanci.SelectedIndex = -1;
                cmbMalAlimToptanci.Text = "";
                txtMalAlimBirimFiyat.Text = "0.00";
                txtMalAlimSatisFiyat.Text = "0.00";
                lblMalAlimMevcutBilgi.Text = "Lütfen barkod okutun veya listeden ürün seçin";
                MalAlimToplamHesapla();
            }

            cmbMalAlimUrun.SelectionChanged += cmbMalAlimUrun_SelectionChanged;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (seciliUrun != null)
                {
                    if (string.IsNullOrWhiteSpace(cmbMalAlimToptanci.Text))
                        cmbMalAlimToptanci.Focus();
                    else
                    {
                        txtMalAlimAdet.Focus();
                        txtMalAlimAdet.SelectAll();
                    }
                }
                else
                {
                    cmbMalAlimUrun.Focus();
                }
            }), System.Windows.Threading.DispatcherPriority.Input);
        }

        private void MalAlimUrunSecildiUygula(StokUrunListeDto urun)
        {
            _seciliMalAlimUrun = urun;
            if (urun == null)
            {
                lblMalAlimMevcutBilgi.Text = "Seçili ürün yok";
                MalAlimToplamHesapla();
                return;
            }

            lblMalAlimMevcutBilgi.Text = $"Mevcut Stok: {urun.MevcutStok} Adet  •  Son Alış: ${urun.AlisFiyati:N2}  •  Barkod: {urun.BarkodVeyaKod}";
            txtMalAlimBirimFiyat.Text = urun.AlisFiyati.ToString("0.##", CultureInfo.InvariantCulture);
            txtMalAlimSatisFiyat.Text = urun.SatisFiyati.ToString("0.##", CultureInfo.InvariantCulture);

            // Kayıtlı stok tedarikçisini otomatik getir
            if (urun.ToptanciID.HasValue && urun.ToptanciID.Value > 0 && _toptancilar != null)
            {
                var eslesenTop = _toptancilar.FirstOrDefault(t => t.TedarikciID == urun.ToptanciID.Value);
                if (eslesenTop != null)
                {
                    cmbMalAlimToptanci.SelectedItem = eslesenTop;
                }
                else
                {
                    cmbMalAlimToptanci.SelectedIndex = -1;
                    cmbMalAlimToptanci.Text = urun.ToptanciAdi ?? "";
                }
            }
            else if (!string.IsNullOrWhiteSpace(urun.ToptanciAdi))
            {
                var eslesenTop = _toptancilar?.FirstOrDefault(t =>
                    !string.IsNullOrWhiteSpace(t.TedarikciAdi) &&
                    TurkishStringHelper.IsMatch(t.TedarikciAdi.Trim(), urun.ToptanciAdi.Trim()));

                if (eslesenTop != null)
                    cmbMalAlimToptanci.SelectedItem = eslesenTop;
                else
                {
                    cmbMalAlimToptanci.SelectedIndex = -1;
                    cmbMalAlimToptanci.Text = urun.ToptanciAdi;
                }
            }

            MalAlimToplamHesapla();
        }

        private void cmbMalAlimUrun_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbMalAlimUrun.SelectedItem is StokUrunListeDto secili)
            {
                MalAlimUrunSecildiUygula(secili);
            }
        }

        private void cmbMalAlimUrun_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string aranan = cmbMalAlimUrun.Text?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(aranan) || _tumUrunler == null) return;

                var bulunan = _tumUrunler.FirstOrDefault(x => !string.IsNullOrEmpty(x.Barkod) && TurkishStringHelper.IsMatch(x.Barkod, aranan))
                           ?? _tumUrunler.FirstOrDefault(x => !string.IsNullOrEmpty(x.UrunKodu) && TurkishStringHelper.IsMatch(x.UrunKodu, aranan))
                           ?? _tumUrunler.FirstOrDefault(x => !string.IsNullOrEmpty(x.UrunAdi) && TurkishStringHelper.Contains(x.UrunAdi, aranan));

                if (bulunan != null)
                {
                    cmbMalAlimUrun.SelectedItem = bulunan;
                    MalAlimUrunSecildiUygula(bulunan);
                    txtMalAlimAdet.Focus();
                    txtMalAlimAdet.SelectAll();
                    e.Handled = true;
                }
            }
        }

        private void btnMalAlimAdetAzalt_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtMalAlimAdet.Text, out int adet) && adet > 1)
                txtMalAlimAdet.Text = (adet - 1).ToString();
            else
                txtMalAlimAdet.Text = "1";
        }

        private void btnMalAlimAdetArtir_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtMalAlimAdet.Text, out int adet) && adet >= 1)
                txtMalAlimAdet.Text = (adet + 1).ToString();
            else
                txtMalAlimAdet.Text = "1";
        }

        private void MalAlimHesapla_TextChanged(object sender, TextChangedEventArgs e)
        {
            MalAlimToplamHesapla();
        }

        private void MalAlimToplamHesapla()
        {
            if (lblMalAlimToplamUsd == null || lblMalAlimToplamTl == null || lblMalAlimStokSonrasi == null)
                return;

            int adet = 0;
            if (txtMalAlimAdet != null) int.TryParse(txtMalAlimAdet.Text, out adet);
            if (adet < 0) adet = 0;

            decimal birimAlis = 0;
            if (txtMalAlimBirimFiyat != null) PriceParser.TryParse(txtMalAlimBirimFiyat.Text, out birimAlis);
            if (birimAlis < 0) birimAlis = 0;

            decimal toplamUsd = Math.Round(adet * birimAlis, 2);
            decimal kur = _guncelDolarKuru > 0 ? _guncelDolarKuru : DovizKuruHelper.GuncelUsdKur;
            if (kur <= 0) kur = 38.50m;
            decimal toplamTl = Math.Round(toplamUsd * kur, 2);

            lblMalAlimToplamUsd.Text = $"${toplamUsd:N2}";
            lblMalAlimToplamTl.Text = $"≈ {toplamTl:N2} ₺ (Kur: {kur:N2})";

            int mevcut = _seciliMalAlimUrun?.MevcutStok ?? 0;
            lblMalAlimStokSonrasi.Text = _seciliMalAlimUrun != null
                ? $"Stok: {mevcut} → {mevcut + adet} Adet olacak"
                : $"Eklenecek Miktar: +{adet} Adet";
        }

        private void chkMalAlimToptanciIsle_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlMalAlimOdemeDetay != null)
            {
                pnlMalAlimOdemeDetay.Visibility = chkMalAlimToptanciIsle.IsChecked == true
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void MalAlimOdemeTipi_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlMalAlimKismiTutar != null)
            {
                pnlMalAlimKismiTutar.Visibility = rbMalAlimKismi?.IsChecked == true
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void btnMalAlimKapat_Click(object sender, RoutedEventArgs e)
        {
            OverlayMalAlim.Visibility = Visibility.Collapsed;
            _seciliMalAlimUrun = null;
        }

        private void OverlayMalAlim_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                btnMalAlimKapat_Click(sender, e);
                e.Handled = true;
            }
        }

        private async void btnMalAlimKaydet_Click(object sender, RoutedEventArgs e)
        {
            var seciliUrun = _seciliMalAlimUrun ?? (cmbMalAlimUrun.SelectedItem as StokUrunListeDto);
            if (seciliUrun == null || seciliUrun.UrunID <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen stok girişi yapılacak ürünü seçin veya barkodunu okutun.", "Ürün Seçilmedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbMalAlimUrun.Focus();
                return;
            }

            if (!int.TryParse(txtMalAlimAdet.Text, out int adet) || adet <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir alınan adet giriniz (en az 1).", "Geçersiz Adet", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtMalAlimAdet.Focus();
                return;
            }

            if (!PriceParser.TryParse(txtMalAlimBirimFiyat.Text, out decimal birimAlis) || birimAlis < 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir birim alış fiyatı ($) giriniz.", "Geçersiz Fiyat", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtMalAlimBirimFiyat.Focus();
                return;
            }

            decimal? yeniSatis = null;
            if (!string.IsNullOrWhiteSpace(txtMalAlimSatisFiyat.Text) && PriceParser.TryParse(txtMalAlimSatisFiyat.Text, out decimal parsedSatis) && parsedSatis >= 0)
            {
                yeniSatis = parsedSatis;
            }

            int? toptanciId = null;
            string toptanciAdi = cmbMalAlimToptanci.Text?.Trim() ?? "";
            if (cmbMalAlimToptanci.SelectedItem is StokTedarikciDto seciliTop && seciliTop.TedarikciID > 0 &&
                string.Equals(seciliTop.TedarikciAdi?.Trim(), toptanciAdi, StringComparison.OrdinalIgnoreCase))
            {
                toptanciId = seciliTop.TedarikciID;
                toptanciAdi = seciliTop.TedarikciAdi;
            }

            decimal toplamTutar = Math.Round(adet * birimAlis, 2);
            string odemeDurumu = "Peşin Ödendi";
            decimal odenenTutar = toplamTutar;

            if (rbMalAlimAcikHesap.IsChecked == true)
            {
                odemeDurumu = "Açık Hesap";
                odenenTutar = 0;
            }
            else if (rbMalAlimKismi.IsChecked == true)
            {
                odemeDurumu = "Kısmi Ödeme";
                PriceParser.TryParse(txtMalAlimOdenenUsd.Text, out odenenTutar);
                if (odenenTutar < 0) odenenTutar = 0;
                if (odenenTutar > toplamTutar) odenenTutar = toplamTutar;
            }

            int? branchId = null;
            if (cmbSubeFiltre?.SelectedValue != null && int.TryParse(cmbSubeFiltre.SelectedValue.ToString(), out int bId) && bId > 0)
                branchId = bId;
            else if (Class1.AktifSubeId > 0)
                branchId = Class1.AktifSubeId;

            btnMalAlimKaydet.IsEnabled = false;
            try
            {
                var dto = new StokMalAlimDto
                {
                    UrunID = seciliUrun.UrunID,
                    Adet = adet,
                    BirimAlisFiyati = birimAlis,
                    YeniSatisFiyati = yeniSatis,
                    ToptanciID = toptanciId,
                    ToptanciAdi = toptanciAdi,
                    OdemeDurumu = odemeDurumu,
                    ToptanciHesabinaIsle = false,
                    OdenenTutar = odenenTutar,
                    BranchID = branchId,
                    Aciklama = txtMalAlimNot.Text?.Trim() ?? ""
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var response = await client.PostAsync(ApiConfig.Api + "/Stok/MalAlimGirisi", content);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Mal alımı kaydedilemedi:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (!string.IsNullOrWhiteSpace(toptanciAdi))
                    {
                        var eslesenTop = _toptanciYonetimListesi.FirstOrDefault(x =>
                            string.Equals(x?.FirmaAdi?.Trim(), toptanciAdi.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (eslesenTop != null && eslesenTop.ID > 0)
                        {
                            try
                            {
                                var topPayload = new
                                {
                                    ToptanciID = eslesenTop.ID,
                                    ParcaAdi = seciliUrun.UrunAdi,
                                    Adet = adet,
                                    BirimFiyati = birimAlis,
                                    OdenenTutar = odenenTutar,
                                    Aciklama = string.IsNullOrWhiteSpace(dto.Aciklama)
                                        ? "Stok Mal Alımı"
                                        : $"Stok Mal Alımı - {dto.Aciklama}"
                                };
                                var topContent = new StringContent(JsonConvert.SerializeObject(topPayload), Encoding.UTF8, "application/json");
                                await client.PostAsync(ApiConfig.Api + "/Toptanci/parca-alimi-ekle", topContent);
                            }
                            catch { }
                        }
                    }

                    string tedarikciMesaj = !string.IsNullOrWhiteSpace(toptanciAdi) ? toptanciAdi : "Belirtilmedi";
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        $"✅ Mal alımı ve stok girişi başarıyla kaydedildi!\n\n" +
                        $"• Ürün: {seciliUrun.UrunAdi}\n" +
                        $"• Stok Tedarikçisi: {tedarikciMesaj}\n" +
                        $"• Eklenen Miktar: +{adet} Adet\n" +
                        $"• Toplam Alım Tutarı: ${toplamTutar:N2} ({odemeDurumu})",
                        "Stok Girişi Tamamlandı",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    btnMalAlimKapat_Click(sender, e);
                    await YenileTumVerilerAsync();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Mal alımı sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnMalAlimKaydet.IsEnabled = true;
            }
        }

        #endregion

        #region OVERLAY 2B: 📑 BAĞIMSIZ STOK MAL ALIM KAYITLARI TABLOSU

        private async void btnMalAlimListesiAc_Click(object sender, RoutedEventArgs e)
        {
            await MalAlimListesiniAcAsync();
        }

        private async Task MalAlimListesiniAcAsync()
        {
            OverlayMalAlimListesi.Visibility = Visibility.Visible;
            txtMalAlimListeArama.Clear();
            lblMalAlimListePlaceholder.Visibility = Visibility.Visible;
            dgMalAlimKayitlari.ItemsSource = null;
            lblMalAlimListeBos.Visibility = Visibility.Collapsed;

            await MalAlimKayitlariniGetirAsync();
        }

        private async Task MalAlimKayitlariniGetirAsync()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync(ApiConfig.Api + "/Stok/MalAlimlari");
                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        lblMalAlimListeBos.Text = "Mal alım kayıtları alınamadı.";
                        lblMalAlimListeBos.Visibility = Visibility.Visible;
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    _tumMalAlimKayitlari = JsonConvert.DeserializeObject<List<StokMalAlimKayitDto>>(json) ?? new List<StokMalAlimKayitDto>();

                    _malAlimComboYukleniyor = true;
                    try
                    {
                        string oncekiSecim = cmbMalAlimListeTedarikci.SelectedItem as string;
                        var tedList = new List<string> { "Tüm Tedarikçiler", "Açık Bakiyesi Olanlar" };
                        tedList.AddRange(
                            _tumMalAlimKayitlari
                                .Select(x => x.TedarikciAdi?.Trim())
                                .Where(x => !string.IsNullOrWhiteSpace(x))
                                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                                .OrderBy(x => x));

                        cmbMalAlimListeTedarikci.ItemsSource = tedList;
                        cmbMalAlimListeTedarikci.SelectedItem = (!string.IsNullOrEmpty(oncekiSecim) && tedList.Contains(oncekiSecim))
                            ? oncekiSecim
                            : "Tüm Tedarikçiler";
                    }
                    finally
                    {
                        _malAlimComboYukleniyor = false;
                    }

                    UygulaMalAlimListeFiltre();
                }
            }
            catch (Exception ex)
            {
                lblMalAlimListeBos.Text = "Mal alımları yüklenirken hata: " + ex.Message;
                lblMalAlimListeBos.Visibility = Visibility.Visible;
            }
        }

        private void UygulaMalAlimListeFiltre()
        {
            IEnumerable<StokMalAlimKayitDto> sorgu = _tumMalAlimKayitlari ?? new List<StokMalAlimKayitDto>();

            string arama = txtMalAlimListeArama?.Text?.Trim() ?? "";
            if (!string.IsNullOrWhiteSpace(arama))
            {
                sorgu = sorgu.Where(x =>
                    (!string.IsNullOrEmpty(x.UrunAdi) && TurkishStringHelper.Contains(x.UrunAdi, arama)) ||
                    (!string.IsNullOrEmpty(x.Barkod) && TurkishStringHelper.Contains(x.Barkod, arama)) ||
                    (!string.IsNullOrEmpty(x.TedarikciAdi) && TurkishStringHelper.Contains(x.TedarikciAdi, arama)) ||
                    (!string.IsNullOrEmpty(x.Aciklama) && TurkishStringHelper.Contains(x.Aciklama, arama)) ||
                    (!string.IsNullOrEmpty(x.FaturaNo) && TurkishStringHelper.Contains(x.FaturaNo, arama)));
            }

            string seciliTed = cmbMalAlimListeTedarikci?.SelectedItem as string;
            if (!string.IsNullOrWhiteSpace(seciliTed) && seciliTed != "Tüm Tedarikçiler")
            {
                if (seciliTed == "Açık Bakiyesi Olanlar")
                {
                    sorgu = sorgu.Where(x => x.BorcVarMi);
                }
                else
                {
                    sorgu = sorgu.Where(x => !string.IsNullOrEmpty(x.TedarikciAdi) &&
                                             TurkishStringHelper.IsMatch(x.TedarikciAdi.Trim(), seciliTed));
                }
            }

            var sonuc = sorgu.ToList();
            dgMalAlimKayitlari.ItemsSource = sonuc;
            lblMalAlimListeBos.Visibility = sonuc.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (sonuc.Count == 0)
                lblMalAlimListeBos.Text = "Seçili filtreye uygun mal alım kaydı bulunamadı.";

            int topAdet = sonuc.Sum(x => x.Adet);
            decimal topTutar = sonuc.Sum(x => x.ToplamTutar);
            decimal kalanBorc = sonuc.Sum(x => x.KalanBorc);

            lblAlimListeToplamAdet.Text = $"{sonuc.Count} Kayıt ({topAdet} Adet)";
            lblAlimListeToplamTutar.Text = $"${topTutar:N2}";
            lblAlimListeKalanBorc.Text = $"${kalanBorc:N2}";
        }

        private void txtMalAlimListeArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (lblMalAlimListePlaceholder != null)
            {
                lblMalAlimListePlaceholder.Visibility = string.IsNullOrEmpty(txtMalAlimListeArama.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            UygulaMalAlimListeFiltre();
        }

        private void cmbMalAlimListeTedarikci_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_malAlimComboYukleniyor) return;
            UygulaMalAlimListeFiltre();
        }

        private async void btnMalAlimBorcKapat_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as FrameworkElement)?.DataContext is StokMalAlimKayitDto kayit) || kayit.AlimID <= 0)
                return;

            var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"'{kayit.UrunAdi}' ({kayit.TedarikciAdi}) alımına ait ${kayit.KalanBorc:N2} açık bakiyeyi ödendi olarak işaretlemek istiyor musunuz?",
                "Açık Bakiyeyi Kapat",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (onay != MessageBoxResult.Yes) return;

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.PostAsync($"{ApiConfig.Api}/Stok/MalAlimBorcKapat/{kayit.AlimID}", null);
                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başarısız:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    await MalAlimKayitlariniGetirAsync();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnAlimListesindenYeniAlim_Click(object sender, RoutedEventArgs e)
        {
            OverlayMalAlimListesi.Visibility = Visibility.Collapsed;
            MalAlimModaliniAc(dgUrunler.SelectedItem as StokUrunListeDto);
        }

        private void btnMalAlimListesiKapat_Click(object sender, RoutedEventArgs e)
        {
            OverlayMalAlimListesi.Visibility = Visibility.Collapsed;
        }

        private void OverlayMalAlimListesi_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                btnMalAlimListesiKapat_Click(sender, e);
                e.Handled = true;
            }
        }

        #endregion

        #region OVERLAY 2: 📋 ÜRÜN ALIM & STOK HAREKET GEÇMİŞİ

        private async void UrunGecmisModaliniAc(StokUrunListeDto urun)
        {
            if (urun == null) return;

            _aktifGecmisUrun = urun;
            OverlayHareketGecmisi.Visibility = Visibility.Visible;

            lblGecmisUrunAdi.Text = urun.UrunAdi;
            lblGecmisUrunAlt.Text = $"Barkod/Kod: {urun.BarkodVeyaKod}  •  Güncel Alış: ${urun.AlisFiyati:N2}  •  Güncel Satış: ${urun.SatisFiyati:N2}";
            lblGecmisToptanci.Text = urun.ToptanciGoster;
            lblGecmisToplamAlim.Text = "Yükleniyor...";
            lblGecmisToplamSatis.Text = "Yükleniyor...";
            lblGecmisMevcutStok.Text = $"{urun.MevcutStok} Adet";
            dgUrunHareketleri.ItemsSource = null;
            lblGecmisBosUyari.Visibility = Visibility.Collapsed;

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync($"{ApiConfig.Api}/Stok/UrunHareketleri/{urun.UrunID}");
                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        lblGecmisToplamAlim.Text = "-";
                        lblGecmisToplamSatis.Text = "-";
                        lblGecmisBosUyari.Text = "Ürün hareket geçmişi alınamadı.";
                        lblGecmisBosUyari.Visibility = Visibility.Visible;
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();
                    var ozet = JsonConvert.DeserializeObject<StokUrunGecmisOzetDto>(json);
                    if (ozet == null) return;

                    lblGecmisToptanci.Text = !string.IsNullOrWhiteSpace(ozet.ToptanciAdi) ? ozet.ToptanciAdi : "Belirtilmedi";
                    lblGecmisToplamAlim.Text = $"{ozet.ToplamAlinanAdet} Adet (${ozet.ToplamAlimTutariUsd:N2})";
                    lblGecmisToplamSatis.Text = $"{ozet.ToplamSatilanAdet} Adet (${ozet.ToplamSatisTutariUsd:N2})";
                    lblGecmisMevcutStok.Text = $"{ozet.MevcutStok} Adet";

                    dgUrunHareketleri.ItemsSource = ozet.Hareketler;
                    if (ozet.Hareketler == null || ozet.Hareketler.Count == 0)
                    {
                        lblGecmisBosUyari.Text = "Bu ürüne ait kayıtlı alım veya satış hareketi henüz bulunmuyor.";
                        lblGecmisBosUyari.Visibility = Visibility.Visible;
                    }
                }
            }
            catch (Exception ex)
            {
                lblGecmisBosUyari.Text = "Hareket geçmişi yüklenirken hata: " + ex.Message;
                lblGecmisBosUyari.Visibility = Visibility.Visible;
            }
        }

        private void btnGecmisKapat_Click(object sender, RoutedEventArgs e)
        {
            OverlayHareketGecmisi.Visibility = Visibility.Collapsed;
        }

        private void OverlayHareketGecmisi_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                btnGecmisKapat_Click(sender, e);
                e.Handled = true;
            }
        }

        private void btnGecmistenMalAl_Click(object sender, RoutedEventArgs e)
        {
            var urun = _aktifGecmisUrun;
            OverlayHareketGecmisi.Visibility = Visibility.Collapsed;
            MalAlimModaliniAc(urun);
        }

        private void btnGecmistenDuzenle_Click(object sender, RoutedEventArgs e)
        {
            var urun = _aktifGecmisUrun;
            if (urun == null || urun.UrunID <= 0) return;

            OverlayHareketGecmisi.Visibility = Visibility.Collapsed;
            var page = new PageStokUrunEkle(urun.UrunID);
            page.OnIslemTamamlandi = async () =>
            {
                await YenileTumVerilerAsync();
            };
            ExecuteOnMainWindow(main => main.ShowOverlayPage(page));
        }

        #endregion

        #region OVERLAY 3: ⚡ HIZLI PERAKENDE SATIŞI (AYAK MÜŞTERİ)

        private StokUrunListeDto _seciliHizliSatisUrun = null;
        private static decimal _guncelDolarKuru = DovizKuruHelper.VarsayilanUsdKur;
        private static DateTime _sonKurCekilme = DateTime.MinValue;

        private async Task<decimal> DolarKurunuAlAsync()
        {
            if (_guncelDolarKuru > 0 && (DateTime.Now - _sonKurCekilme).TotalMinutes < 30)
                return _guncelDolarKuru;

            try
            {
                var kurlar = await DovizKuruHelper.GetGuncelKurlarAsync();
                if (kurlar != null && kurlar.UsdSatis > 0)
                {
                    _guncelDolarKuru = kurlar.UsdSatis;
                    _sonKurCekilme = DateTime.Now;
                    return _guncelDolarKuru;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Dolar kuru alınamadı: " + ex.Message);
            }

            if (_guncelDolarKuru <= 0)
            {
                _guncelDolarKuru = DovizKuruHelper.GuncelUsdKur;
            }
            return _guncelDolarKuru;
        }

        private void btnHizliSatis_Click(object sender, RoutedEventArgs e)
        {
            StokUrunListeDto secili = dgUrunler.SelectedItem as StokUrunListeDto;
            HizliSatisModaliniAc(secili);
        }

        private void btnHizliSatRow_Click(object sender, RoutedEventArgs e)
        {
            StokUrunListeDto dto = ResolveRowDto(sender);
            HizliSatisModaliniAc(dto);
        }

        private void HizliSatisModaliniAc(StokUrunListeDto urun)
        {
            OverlayHizliSatis.Visibility = Visibility.Visible;
            _seciliHizliSatisUrun = urun;
            txtHizliSatisBarkod.Clear();
            lblHizliSatisBarkodPlaceholder.Visibility = Visibility.Visible;
            rbHizliNakit.IsChecked = true;

            decimal kur = _guncelDolarKuru > 0 ? _guncelDolarKuru : DovizKuruHelper.GuncelUsdKur;
            if (kur <= 0) kur = 38.50m;

            if (urun != null)
            {
                lblHizliUrunAdi.Text = urun.UrunAdi;
                string barkodGoster = !string.IsNullOrWhiteSpace(urun.Barkod) ? urun.Barkod : (!string.IsNullOrWhiteSpace(urun.UrunKodu) ? urun.UrunKodu : "-");
                lblHizliUrunBarkod.Text = "Barkod: " + barkodGoster;
                lblHizliUrunKategori.Text = "Kategori: " + (!string.IsNullOrWhiteSpace(urun.Kategori) ? urun.Kategori : "-");
                lblHizliMevcutStok.Text = $"{urun.MevcutStok} Adet";

                if (urun.MevcutStok <= 0)
                {
                    pnlHizliStokBadge.Background = BrushFromHex("#2D1214");
                    pnlHizliStokBadge.BorderBrush = BrushFromHex("#7F1D1D");
                    lblHizliMevcutStok.Foreground = BrushFromHex("#EF4444");
                }
                else
                {
                    pnlHizliStokBadge.Background = BrushFromHex("#064E3B");
                    pnlHizliStokBadge.BorderBrush = BrushFromHex("#059669");
                    lblHizliMevcutStok.Foreground = BrushFromHex("#34D399");
                }

                txtHizliSatisAdet.Text = "1";

                decimal dolarFiyat = urun.SatisFiyati;
                decimal tlBirimFiyat = Math.Round(dolarFiyat * kur, 2);
                txtHizliSatisBirimFiyat.Text = tlBirimFiyat.ToString("N2", new CultureInfo("tr-TR"));

                lblHizliKurBilgisi.Text = $"Liste: ${dolarFiyat:N2} | Kur: 1 $ = {kur:N2} ₺";
                txtHizliSatisNot.Text = $"Perakende Satış (${dolarFiyat:N2} × {kur:N2} ₺)";

                HizliSatisToplamHesapla();
            }
            else
            {
                lblHizliUrunAdi.Text = "Lütfen bir ürün seçin veya barkod okutun";
                lblHizliUrunBarkod.Text = "Barkod: -";
                lblHizliUrunKategori.Text = "Kategori: -";
                lblHizliMevcutStok.Text = "0 Adet";
                pnlHizliStokBadge.Background = BrushFromHex("#1E293B");
                pnlHizliStokBadge.BorderBrush = BrushFromHex("#334155");
                lblHizliMevcutStok.Foreground = BrushFromHex("#94A3B8");

                lblHizliKurBilgisi.Text = $"Güncel Kur: 1 $ = {kur:N2} ₺";
                txtHizliSatisNot.Text = "Perakende Satış";

                txtHizliSatisAdet.Text = "1";
                txtHizliSatisBirimFiyat.Text = "0,00";
                lblHizliSatisGenelToplam.Text = "0,00 ₺";
            }

            if (urun == null)
            {
                txtHizliSatisBarkod.Focus();
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    txtHizliSatisBarkod.Focus();
                    Keyboard.Focus(txtHizliSatisBarkod);
                }), System.Windows.Threading.DispatcherPriority.Input);
            }
            else
            {
                txtHizliSatisAdet.Focus();
                txtHizliSatisAdet.SelectAll();
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    txtHizliSatisAdet.Focus();
                    txtHizliSatisAdet.SelectAll();
                    Keyboard.Focus(txtHizliSatisAdet);
                }), System.Windows.Threading.DispatcherPriority.Input);
            }

            _ = Task.Run(async () =>
            {
                decimal guncel = await DolarKurunuAlAsync();
                if (guncel > 0 && guncel != kur)
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (OverlayHizliSatis.Visibility == Visibility.Visible)
                        {
                            if (_seciliHizliSatisUrun != null)
                            {
                                decimal dFiyat = _seciliHizliSatisUrun.SatisFiyati;
                                decimal tl = Math.Round(dFiyat * guncel, 2);
                                txtHizliSatisBirimFiyat.Text = tl.ToString("N2", new CultureInfo("tr-TR"));
                                lblHizliKurBilgisi.Text = $"Liste: ${dFiyat:N2} | Kur: 1 $ = {guncel:N2} ₺";
                                txtHizliSatisNot.Text = $"Perakende Satış (${dFiyat:N2} × {guncel:N2} ₺)";
                                HizliSatisToplamHesapla();
                            }
                            else
                            {
                                lblHizliKurBilgisi.Text = $"Güncel Kur: 1 $ = {guncel:N2} ₺";
                            }
                        }
                    });
                }
            });
        }

        private void btnHizliSatisKapat_Click(object sender, RoutedEventArgs e)
        {
            OverlayHizliSatis.Visibility = Visibility.Collapsed;
            _seciliHizliSatisUrun = null;
        }

        private void txtHizliSatisBarkod_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblHizliSatisBarkodPlaceholder.Visibility = string.IsNullOrEmpty(txtHizliSatisBarkod.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private async void txtHizliSatisBarkod_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string aranan = txtHizliSatisBarkod.Text.Trim();
                if (string.IsNullOrWhiteSpace(aranan)) return;

                if ((_tumUrunler == null || _tumUrunler.Count == 0) && _urunlerYuklemeGorevi != null && !_urunlerYuklemeGorevi.IsCompleted)
                {
                    try { await _urunlerYuklemeGorevi; } catch { }
                }

                var kaynak = (_tumUrunler != null && _tumUrunler.Count > 0) ? _tumUrunler : _urunler;
                if (kaynak == null || kaynak.Count == 0)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Stok ürün listesi henüz yüklenemedi. Lütfen biraz bekleyin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var bulunan = kaynak.FirstOrDefault(x => !string.IsNullOrEmpty(x.Barkod) && TurkishStringHelper.IsMatch(x.Barkod, aranan))
                           ?? kaynak.FirstOrDefault(x => !string.IsNullOrEmpty(x.UrunKodu) && TurkishStringHelper.IsMatch(x.UrunKodu, aranan))
                           ?? kaynak.FirstOrDefault(x => !string.IsNullOrEmpty(x.UrunAdi) && TurkishStringHelper.Contains(x.UrunAdi, aranan));

                if (bulunan != null)
                {
                    HizliSatisModaliniAc(bulunan);
                    txtHizliSatisBarkod.Text = aranan;
                    lblHizliSatisBarkodPlaceholder.Visibility = Visibility.Collapsed;
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{aranan}' barkoduna veya adına ait ürün bulunamadı.", "Ürün Bulunamadı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtHizliSatisBarkod.SelectAll();
                }
                e.Handled = true;
            }
        }

        private void btnAdetAzalt_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtHizliSatisAdet.Text.Replace(".", ","), NumberStyles.Any, new CultureInfo("tr-TR"), out decimal adet))
            {
                if (adet > 1)
                {
                    txtHizliSatisAdet.Text = (adet - 1).ToString("0.##");
                }
            }
            else
            {
                txtHizliSatisAdet.Text = "1";
            }
        }

        private void btnAdetArtir_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtHizliSatisAdet.Text.Replace(".", ","), NumberStyles.Any, new CultureInfo("tr-TR"), out decimal adet))
            {
                txtHizliSatisAdet.Text = (adet + 1).ToString("0.##");
            }
            else
            {
                txtHizliSatisAdet.Text = "1";
            }
        }

        private void txtHizliSatisHesapla_TextChanged(object sender, TextChangedEventArgs e)
        {
            HizliSatisToplamHesapla();
        }

        private void HizliSatisToplamHesapla()
        {
            if (lblHizliSatisGenelToplam == null) return;

            decimal adet = 1;
            if (txtHizliSatisAdet != null && PriceParser.TryParse(txtHizliSatisAdet.Text, out decimal parsedAdet) && parsedAdet > 0)
            {
                adet = parsedAdet;
            }

            decimal birimFiyat = 0;
            if (txtHizliSatisBirimFiyat != null && PriceParser.TryParse(txtHizliSatisBirimFiyat.Text, out decimal parsedFiyat) && parsedFiyat >= 0)
            {
                birimFiyat = parsedFiyat;
            }

            decimal toplam = adet * birimFiyat;
            lblHizliSatisGenelToplam.Text = toplam.ToString("N2", new CultureInfo("tr-TR")) + " ₺";
        }

        private void txtHizliSatisInputs_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                btnHizliSatisOnayla_Click(sender, e);
                e.Handled = true;
            }
        }

        private void OverlayHizliSatis_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                btnHizliSatisKapat_Click(sender, e);
                e.Handled = true;
            }
        }

        private async void btnHizliSatisOnayla_Click(object sender, RoutedEventArgs e)
        {
            if (_seciliHizliSatisUrun == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen önce satışı yapılacak ürünü seçin veya barkodunu okutun.", "Ürün Seçilmedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtHizliSatisBarkod.Focus();
                return;
            }

            if (!PriceParser.TryParse(txtHizliSatisAdet.Text, out decimal adet) || adet <= 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir satış adedi giriniz (En az 1).", "Geçersiz Adet", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtHizliSatisAdet.Focus();
                return;
            }

            if (!PriceParser.TryParse(txtHizliSatisBirimFiyat.Text, out decimal birimFiyat) || birimFiyat < 0)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen geçerli bir birim satış fiyatı giriniz (örn: 50.50 veya 50,50).", "Geçersiz Fiyat", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtHizliSatisBirimFiyat.Focus();
                return;
            }

            if (_seciliHizliSatisUrun.MevcutStok < adet)
            {
                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"DİKKAT: '{_seciliHizliSatisUrun.UrunAdi}' ürününün mevcut stoğu ({_seciliHizliSatisUrun.MevcutStok}), girdiğiniz satış adedinden ({adet}) daha az!\n\nYine de satışı tamamlayıp eksi stoğa düşmek istiyor musunuz?",
                    "Yetersiz Stok Uyarısı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (onay != MessageBoxResult.Yes) return;
            }

            string odemeTuru = "Nakit";
            if (rbHizliKart.IsChecked == true) odemeTuru = "Kredi Kartı";
            else if (rbHizliHavale.IsChecked == true) odemeTuru = "Havale";

            string aciklama = string.IsNullOrWhiteSpace(txtHizliSatisNot.Text)
                ? "Perakende Satış"
                : txtHizliSatisNot.Text.Trim();

            decimal birimFiyatTl = birimFiyat;
            decimal toplamTl = Math.Round(adet * birimFiyatTl, 2);

            decimal kur = await DolarKurunuAlAsync();
            if (kur <= 0) kur = 38.50m;

            decimal birimFiyatDolar;
            if (_seciliHizliSatisUrun != null && Math.Abs(birimFiyatTl - Math.Round(_seciliHizliSatisUrun.SatisFiyati * kur, 2)) < 0.05m)
            {
                birimFiyatDolar = _seciliHizliSatisUrun.SatisFiyati;
            }
            else
            {
                birimFiyatDolar = Math.Round(birimFiyatTl / kur, 2);
            }
            decimal toplamDolar = Math.Round(adet * birimFiyatDolar, 2);

            btnHizliSatisOnayla.IsEnabled = false;

            int? seciliSubeId = null;
            if (cmbSubeFiltre?.SelectedValue != null && int.TryParse(cmbSubeFiltre.SelectedValue.ToString(), out int bId) && bId > 0)
                seciliSubeId = bId;
            else if (Class1.AktifSubeId > 0)
                seciliSubeId = Class1.AktifSubeId;

            try
            {
                var satisModel = new SatisTamamlaDto
                {
                    MusteriId = null,
                    OdemeTuru = odemeTuru,
                    Aciklama = aciklama,
                    KasaTutarTl = toplamTl,
                    Kur = kur,
                    BranchId = seciliSubeId,
                    Kalemler = new List<SatisKalemDto>
                    {
                        new SatisKalemDto
                        {
                            UrunID = _seciliHizliSatisUrun.UrunID,
                            Adet = adet,
                            BirimFiyat = birimFiyatDolar
                        }
                    }
                };

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = JsonConvert.SerializeObject(satisModel);
                    StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await client.PostAsync(ApiConfig.Api + "/Satis/Tamamla", content);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Satış kaydedilemedi:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string sonucJson = await response.Content.ReadAsStringAsync();
                    SatisTamamlaSonucDto sonuc = JsonConvert.DeserializeObject<SatisTamamlaSonucDto>(sonucJson);

                    decimal gosterilecekTl = sonuc.ToplamTutarTl ?? toplamTl;

                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        $"✅ Hızlı Satış Başarıyla Tamamlandı!\n\n" +
                        $"Fiş No: {sonuc.FisNo}\n" +
                        $"Ürün: {_seciliHizliSatisUrun.UrunAdi}\n" +
                        $"Adet: {adet}\n" +
                        $"Toplam Tutar: ${toplamDolar:N2} (≈ {gosterilecekTl:N2} ₺)\n" +
                        $"Ödeme Türü: {odemeTuru}\n\n" +
                        $"• Satış geçmişine ${toplamDolar:N2} olarak kaydedildi.\n" +
                        $"• Stoktan {adet} adet düşüldü.\n" +
                        $"• Kasaya anında {gosterilecekTl:N2} ₺ gelir olarak işlendi.",
                        "Satış Tamamlandı",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    btnHizliSatisKapat_Click(sender, e);
                    await YenileTumVerilerAsync();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Satış işlemi sırasında bir hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnHizliSatisOnayla.IsEnabled = true;
            }
        }

        #endregion

        #region ŞUBELER ARASI STOK TRANSFERİ VE EXCEL İÇE AKTARMA

        private void btnStokTransfer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int? branchId = null;
                if (cmbSubeFiltre?.SelectedValue != null)
                {
                    int bid = Convert.ToInt32(cmbSubeFiltre.SelectedValue);
                    if (bid > 0) branchId = bid;
                }

                var secilen = dgUrunler.SelectedItem as StokUrunListeDto;
                int? productId = secilen?.UrunID;

                var wnd = new StokTransferWindow(branchId, productId);
                wnd.Owner = Window.GetWindow(this);
                if (wnd.ShowDialog() == true)
                {
                    _ = YenileTumVerilerAsync();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Transfer penceresi açılırken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnExcelAktar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var wnd = new ExcelStokAktarWindow();
                wnd.Owner = Window.GetWindow(this);
                if (wnd.ShowDialog() == true || wnd.IsImportSuccessful)
                {
                    _ = YenileTumVerilerAsync();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Excel aktarma penceresi açılırken hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion
    }
}
