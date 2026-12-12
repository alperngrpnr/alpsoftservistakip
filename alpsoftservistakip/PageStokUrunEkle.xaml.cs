using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;

using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;


namespace alpsoftservistakip
{
    public partial class PageStokUrunEkle : Page
    {

        private readonly int? _urunId;
        string aktifEklemeTuru = ""; // Popup yönetimi için
        private bool _isDataLoading = false; // Detay yüklenirken tetiklenmeleri önleme bayrağı

        // --- DELEGE / ACTION TANIMLAMASI ---
        // Sayfa kapandığında ya da işlem bittiğinde pencereyi haberdar edecek güvenli mekanizma
        public Action OnIslemTamamlandi { get; set; }

        public PageStokUrunEkle(int? urunId = null)
        {
            InitializeComponent();
            _urunId = urunId;
            this.IsVisibleChanged += (s, e) =>
            {
                if (this.IsVisible)
                {
                    KategorileriDoldur();
                    MarkalariDoldur();
                    ToptancilariDoldur();
                }
            };
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            // Sayfa açıldığında Kategorileri, Markaları ve Toptancıları yükle
            KategorileriDoldur();
            MarkalariDoldur();
            ToptancilariDoldur();

            if (_urunId.HasValue)
            {
                if (pnlIlkAlimToptanci != null) pnlIlkAlimToptanci.Visibility = Visibility.Collapsed;
                await UrunDetayGetir(_urunId.Value);
            }
            else if (string.IsNullOrWhiteSpace(txtUrunKodu.Text))
            {
                if (pnlIlkAlimToptanci != null) pnlIlkAlimToptanci.Visibility = Visibility.Visible;
                txtUrunKodu.Text = await GetNextUrunKodu();
            }
        }

        private async void ToptancilariDoldur()
        {
            try
            {
                var birlesik = new List<StokTedarikciDto>();
                var eklenenAdlar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri((ApiConfig.Api + "/"));
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    if (Class1.AktifSubeId > 0)
                        client.DefaultRequestHeaders.Add("X-Branch-Id", Class1.AktifSubeId.ToString());

                    try
                    {
                        var response = await client.GetAsync("Stok/Tedarikciler");
                        if (response.IsSuccessStatusCode)
                        {
                            string json = await response.Content.ReadAsStringAsync();
                            var liste = JsonConvert.DeserializeObject<List<StokTedarikciDto>>(json) ?? new List<StokTedarikciDto>();
                            foreach (var t in liste)
                            {
                                if (string.IsNullOrWhiteSpace(t?.TedarikciAdi)) continue;
                                t.TedarikciAdi = t.TedarikciAdi.Trim();
                                if (eklenenAdlar.Add(t.TedarikciAdi))
                                    birlesik.Add(t);
                            }
                        }
                    }
                    catch { }

                    var topRotalar = new List<string> { "Toptanci/liste" };
                    if (Class1.AktifSubeId > 0)
                        topRotalar.Insert(0, $"Toptanci/liste?branchId={Class1.AktifSubeId}");

                    foreach (var rota in topRotalar)
                    {
                        try
                        {
                            var respTop = await client.GetAsync(rota);
                            if (!respTop.IsSuccessStatusCode) continue;
                            string topJson = await respTop.Content.ReadAsStringAsync();
                            var topList = JsonConvert.DeserializeObject<List<ToptanciListeDto>>(topJson) ?? new List<ToptanciListeDto>();
                            foreach (var top in topList)
                            {
                                string ad = top?.FirmaAdi?.Trim();
                                if (string.IsNullOrWhiteSpace(ad)) continue;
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

                    birlesik.Sort((a, b) => string.Compare(a.TedarikciAdi, b.TedarikciAdi, StringComparison.CurrentCultureIgnoreCase));

                    string mevcutMetin = cmbToptanci.Text;
                    cmbToptanci.ItemsSource = null;
                    cmbToptanci.ItemsSource = birlesik;
                    if (!string.IsNullOrWhiteSpace(mevcutMetin))
                        cmbToptanci.Text = mevcutMetin;
                }
            }
            catch { }
        }

        private void chkToptanciHesabinaIsle_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlToptanciOdemeSecenek != null)
            {
                pnlToptanciOdemeSecenek.Visibility = chkToptanciHesabinaIsle.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        #region VERİ YÜKLEME VE ARDIŞIK (CASCADING) MANTIK

        // Kategorileri bağımsız olarak doldurur
        private async void KategorileriDoldur()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri((ApiConfig.Api + "/"));
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync("stok/kategoriler");

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kategoriler alınamadı");
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();

                    var liste = Newtonsoft.Json.JsonConvert
                        .DeserializeObject<List<KategoriDto>>(json);

                    cmbKategori.ItemsSource = liste;
                    cmbKategori.DisplayMemberPath = "KategoriAd";
                    cmbKategori.SelectedValuePath = "KategoriAd";
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message);
            }
        }

        // Tüm Markaları bağımsız olarak doldurur
        private async void MarkalariDoldur()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri((ApiConfig.Api + "/"));
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync("stok/markalar");

                    string json = await response.Content.ReadAsStringAsync();

                    var liste = JsonConvert.DeserializeObject<List<MarkaDto>>(json);

                    cmbMarka.ItemsSource = liste;
                    cmbMarka.DisplayMemberPath = "MarkaAd";
                    cmbMarka.SelectedValuePath = "Id";
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(ex.Message);
            }
        }

        // Marka seçildiğinde otomatik olarak Modelleri filtreler
        private void cmbMarka_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isDataLoading) return;

            cmbModel.ItemsSource = null;

            int secilenMarkaId = 0;
            if (cmbMarka.SelectedValue != null && int.TryParse(cmbMarka.SelectedValue.ToString(), out int valId))
            {
                secilenMarkaId = valId;
            }
            else if (cmbMarka.SelectedItem is MarkaDto mDto && mDto.Id > 0)
            {
                secilenMarkaId = mDto.Id;
            }

            if (secilenMarkaId > 0)
            {
                ModelleriFiltrele(secilenMarkaId);
            }
        }

        // Seçilen Markaya ait Modelleri getirir
        private async void ModelleriFiltrele(int markaId)
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri((ApiConfig.Api + "/"));
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync($"stok/modeller?markaId={markaId}");
                    if (!response.IsSuccessStatusCode)
                    {
                        response = await client.GetAsync($"stok/modeller/{markaId}");
                    }

                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        var liste = JsonConvert.DeserializeObject<List<ModelDto>>(json) ?? new List<ModelDto>();

                        cmbModel.ItemsSource = liste;
                        cmbModel.DisplayMemberPath = "ModelAd";
                        cmbModel.SelectedValuePath = "Id";
                    }
                    else
                    {
                        cmbModel.ItemsSource = null;
                    }
                }
            }
            catch (Exception ex)
            {
                // Sessizce geç
            }
        }

        #endregion

        #region ÜRÜN DETAY GETİRME (DÜZENLEME MODU)

        private async Task UrunDetayGetir(int urunId)
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri((ApiConfig.Api + "/"));
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var response = await client.GetAsync($"stok/urun-detay/{urunId}");
                    if (!response.IsSuccessStatusCode)
                    {
                        response = await client.GetAsync($"stok/urun/{urunId}");
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ürün detayları sunucudan alınamadı.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    string json = await response.Content.ReadAsStringAsync();

                    var r = JsonConvert.DeserializeObject<UrunDto>(json);

                    if (r == null) return;

                    _isDataLoading = true;

                    txtBarkod.Text = r.Barkod ?? "";
                    txtUrunKodu.Text = r.UrunKodu ?? "";
                    txtUrunAdi.Text = r.UrunAdi ?? "";
                    txtUrunTuru.Text = r.UrunTuru ?? "";

                    cmbKategori.Text = r.Kategori ?? "";
                    cmbMarka.Text = r.Marka ?? "";
                    cmbModel.Text = r.Model ?? "";

                    txtAlisFiyati.Text = r.AlisFiyati.ToString("0.##", CultureInfo.InvariantCulture);
                    txtSatisFiyati.Text = r.SatisFiyati.ToString("0.##", CultureInfo.InvariantCulture);
                    txtStok.Text = r.MevcutStok.ToString();
                    txtKritik.Text = r.KritikStokSeviyesi.ToString();
                    txtAciklama.Text = r.Aciklama ?? "";

                    if (r.ToptanciID.HasValue && r.ToptanciID.Value > 0)
                        cmbToptanci.SelectedValue = r.ToptanciID.Value;
                    if (!string.IsNullOrWhiteSpace(r.ToptanciAdi))
                        cmbToptanci.Text = r.ToptanciAdi;

                    _isDataLoading = false;
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ürün detay yüklenirken hata oluştu:\n" + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task<int?> GetIdFromTable(
    string tablo,
    string kolon,
    string deger,
    string parentKolon = null,
    int? parentId = null)
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    string url =
                        $"{ApiConfig.Api}/Stok/GetId" +
                        $"?tablo={tablo}" +
                        $"&kolon={kolon}" +
                        $"&deger={deger}";

                    if (!string.IsNullOrEmpty(parentKolon))
                        url += $"&parentKolon={parentKolon}";

                    if (parentId.HasValue)
                        url += $"&parentId={parentId.Value}";

                    HttpResponseMessage response =
                        await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                        return null;

                    string json =
                        await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrWhiteSpace(json) || json == "null")
                        return null;

                    return Convert.ToInt32(json);
                }
            }
            catch
            {
                return null;
            }
        }
        #endregion

        #region HIZLI EKLEME (POPUP) OLAYLARI

        private void btnKategoriEkle_Click(object sender, RoutedEventArgs e)
        {
            lblPopupBaslik.Text = "Yeni Kategori Ekle";
            aktifEklemeTuru = "Kategori";
            txtPopupInput.Text = "";
            GridPopup.Visibility = Visibility.Visible;
        }

        private void btnMarkaEkle_Click(object sender, RoutedEventArgs e)
        {
            lblPopupBaslik.Text = "Yeni Marka Ekle";
            aktifEklemeTuru = "Marka";
            txtPopupInput.Text = "";
            GridPopup.Visibility = Visibility.Visible;
        }

        private void btnModelEkle_Click(object sender, RoutedEventArgs e)
        {
            if (cmbMarka.SelectedValue == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen önce modelin ekleneceği Üst Markayı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            lblPopupBaslik.Text = "Yeni Model Ekle";
            aktifEklemeTuru = "Model";
            txtPopupInput.Text = "";
            GridPopup.Visibility = Visibility.Visible;
        }

        private void btnPopupKapat_Click(object sender, RoutedEventArgs e)
        {
            GridPopup.Visibility = Visibility.Collapsed;
        }

        private async void btnPopupEkle_Click(object sender, RoutedEventArgs e)
        {
            string girilenDeger = txtPopupInput.Text.Trim();

            if (string.IsNullOrWhiteSpace(girilenDeger))
                return;

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {


                    client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer",
                        Class1.JwtToken);

                    HttpResponseMessage response;

                    if (aktifEklemeTuru == "Kategori")
                    {
                        response = await client.PostAsync(
                            (ApiConfig.Api + "/Stok/KategoriEkle"), new System.Net.Http.StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(new KategoriDto
                            {
                                KategoriAd = girilenDeger
                            }), System.Text.Encoding.UTF8, "application/json"));
                    }
                    else if (aktifEklemeTuru == "Marka")
                    {
                        response = await client.PostAsync(
                            $"{ApiConfig.Api}/Stok/MarkaEkle", new System.Net.Http.StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(new MarkaDto
                            {
                                MarkaAd = girilenDeger
                            }), System.Text.Encoding.UTF8, "application/json"));
                    }
                    else
                    {
                        string seciliMarkaAd = (cmbMarka.SelectedItem as MarkaDto)?.MarkaAd ?? "";
                        response = await client.PostAsync(
                            $"{ApiConfig.Api}/Stok/ModelEkle", new System.Net.Http.StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(new ModelDto
                            {
                                ModelAd = girilenDeger,
                                MarkaId = Convert.ToInt32(cmbMarka.SelectedValue),
                                MarkaAd = seciliMarkaAd
                            }), System.Text.Encoding.UTF8, "application/json"));
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await alpsoftservistakip.Helpers.SessionHelper.CheckSession(response)) return;
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt işlemi başarısız.");
                        return;
                    }

                    if (aktifEklemeTuru == "Kategori")
                    {
                        KategorileriDoldur();
                        cmbKategori.SelectedValue = girilenDeger;
                    }
                    else if (aktifEklemeTuru == "Marka")
                    {
                        MarkalariDoldur();
                    }
                    else
                    {
                        ModelleriFiltrele(
                           Convert.ToInt32(cmbMarka.SelectedValue));
                    }

                    GridPopup.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(ex.Message);
            }
        }

        #endregion

        #region SİLME İŞLEMLERİ

        private async void btnKategoriSil_Click(object sender, RoutedEventArgs e)
        {
            if (cmbKategori.SelectedValue == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen silinecek kategoriyi seçin.");
                return;
            }

            int kategoriId = Convert.ToInt32(cmbKategori.SelectedValue);

            await SilKategoriYaMarkaYaModel(
                "Kategoriler",
                kategoriId,
                cmbKategori.Text);

            KategorileriDoldur();

            cmbKategori.Text = "";
        }

        private async void btnMarkaSil_Click(object sender, RoutedEventArgs e)
        {
            if (cmbMarka.SelectedValue == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen silinecek markayı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int markaId = Convert.ToInt32(cmbMarka.SelectedValue);

            await SilKategoriYaMarkaYaModel(
                "Markalar",
                markaId,
                cmbMarka.Text);

            MarkalariDoldur();

            cmbMarka.Text = "";
            cmbModel.ItemsSource = null;
        }

        private async void btnModelSil_Click(object sender, RoutedEventArgs e)
        {
            if (cmbModel.SelectedValue == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen silinecek modeli seçin.");
                return;
            }

            int modelId = Convert.ToInt32(cmbModel.SelectedValue);

            await SilKategoriYaMarkaYaModel(
                "Modeller",
                modelId,
                cmbModel.Text);

            if (cmbMarka.SelectedValue != null)
            {
                ModelleriFiltrele(Convert.ToInt32(cmbMarka.SelectedValue));
            }

            cmbModel.Text = "";
        }

        private async Task SilKategoriYaMarkaYaModel(
                string tip,
                int id,
                string ad)
        {
            MessageBoxResult result = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"'{ad}' öğesini silmek istediğinize emin misiniz?\n\nBu işlem geri alınamaz!",
                "Silme Onayı",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    HttpResponseMessage response =
                        await client.DeleteAsync(
                            $"{ApiConfig.Api}/Stok/{tip}/{id}");

                    if (response.IsSuccessStatusCode)
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            $"✅ '{ad}' başarıyla silindi.",
                            "Başarılı",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                    else
                    {
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                            await response.Content.ReadAsStringAsync(),
                            "Hata");
                    }
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    "Silme hatası : " + ex.Message);
            }
        }

        #endregion

        #region ANA ÜRÜN KAYDET / GERİ

        private void btnOtomatikBarkod_Click(object sender, RoutedEventArgs e)
        {
            txtBarkod.Text = BarcodeGenerator.GenerateUniqueEan13();
        }

        private void btnBarkodBasBuUrun_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUrunAdi.Text))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen önce ürün adını giriniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            alpsoftservistakip.Helpers.PriceParser.TryParse(txtSatisFiyati.Text, out decimal sf);
            int.TryParse(txtStok.Text, out int st);

            var urun = new StokUrunListeDto
            {
                UrunID = _urunId ?? 0,
                Barkod = string.IsNullOrWhiteSpace(txtBarkod.Text) ? txtUrunKodu.Text : txtBarkod.Text,
                UrunKodu = txtUrunKodu.Text,
                UrunAdi = txtUrunAdi.Text,
                SatisFiyati = sf,
                MevcutStok = st
            };

            WindowBarkodYazdir win = new WindowBarkodYazdir(urun);
            win.Owner = Window.GetWindow(this);
            win.ShowDialog();
        }

        private async void btnKaydet_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtUrunAdi.Text))
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen ürün adını giriniz.", "Eksik Bilgi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtUrunAdi.Focus();
                    return;
                }

                decimal alisFiyati = 0;
                if (!string.IsNullOrWhiteSpace(txtAlisFiyati.Text))
                    alpsoftservistakip.Helpers.PriceParser.TryParse(txtAlisFiyati.Text, out alisFiyati);

                decimal satisFiyati = 0;
                if (!string.IsNullOrWhiteSpace(txtSatisFiyati.Text))
                    alpsoftservistakip.Helpers.PriceParser.TryParse(txtSatisFiyati.Text, out satisFiyati);

                int mevcutStok = 0;
                if (!string.IsNullOrWhiteSpace(txtStok.Text))
                    int.TryParse(txtStok.Text, out mevcutStok);

                int kritikStok = 0;
                if (!string.IsNullOrWhiteSpace(txtKritik.Text))
                    int.TryParse(txtKritik.Text, out kritikStok);

                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string secilenKategori = (cmbKategori.SelectedItem as KategoriDto)?.KategoriAd
                        ?? cmbKategori.SelectedValue?.ToString()
                        ?? cmbKategori.Text?.Trim()
                        ?? "";

                    string secilenMarka = (cmbMarka.SelectedItem as MarkaDto)?.MarkaAd
                        ?? cmbMarka.Text?.Trim()
                        ?? "";

                    string secilenModel = (cmbModel.SelectedItem as ModelDto)?.ModelAd
                        ?? cmbModel.Text?.Trim()
                        ?? "";

                    int? secilenToptanciId = null;
                    string secilenToptanciAdi = cmbToptanci.Text?.Trim() ?? "";
                    if (cmbToptanci.SelectedItem is StokTedarikciDto topDto && topDto.TedarikciID > 0 &&
                        string.Equals(topDto.TedarikciAdi?.Trim(), secilenToptanciAdi, StringComparison.OrdinalIgnoreCase))
                    {
                        secilenToptanciId = topDto.TedarikciID;
                        secilenToptanciAdi = topDto.TedarikciAdi;
                    }

                    bool toptanciHesabinaIsle = !_urunId.HasValue && chkToptanciHesabinaIsle?.IsChecked == true;
                    decimal toplamIlkAlim = alisFiyati * mevcutStok;
                    decimal odenenTutar = (!toptanciHesabinaIsle || rbIlkAlimPesin?.IsChecked == true) ? toplamIlkAlim : 0;

                    var dto = new UrunDto
                    {
                        UrunId = _urunId ?? 0,
                        Barkod = string.IsNullOrWhiteSpace(txtBarkod.Text) ? "" : txtBarkod.Text.Trim(),
                        UrunKodu = string.IsNullOrWhiteSpace(txtUrunKodu.Text) ? "" : txtUrunKodu.Text.Trim(),
                        UrunAdi = txtUrunAdi.Text.Trim(),
                        UrunTuru = string.IsNullOrWhiteSpace(txtUrunTuru.Text) ? "" : txtUrunTuru.Text.Trim(),
                        Kategori = secilenKategori,
                        Marka = secilenMarka,
                        Model = secilenModel,
                        AlisFiyati = alisFiyati,
                        SatisFiyati = satisFiyati,
                        MevcutStok = mevcutStok,
                        KritikStokSeviyesi = kritikStok,
                        Aciklama = string.IsNullOrWhiteSpace(txtAciklama.Text) ? "" : txtAciklama.Text.Trim(),
                        ToptanciID = secilenToptanciId,
                        ToptanciAdi = secilenToptanciAdi,
                        ToptanciHesabinaIsle = toptanciHesabinaIsle,
                        OdenenTutar = odenenTutar
                    };

                    string json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.PostAsync($"{ApiConfig.Api}/stok/urun-kaydet", content);

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kayıt başarısız:\n" + err, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("✅ Ürün başarıyla kaydedildi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    OnIslemTamamlandi?.Invoke();

                    // Overlay'i kapat
                    KapatSayfayi();
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            KapatSayfayi();
        }

        private void btnKategoriYonetimeGit_Click(object sender, RoutedEventArgs e)
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window3 mainWindow)
                {
                    mainWindow.ShowOverlayPage(new PageKategoriYonetimi());
                    return;
                }
            }

            if (NavigationService != null)
                NavigationService.Navigate(new PageKategoriYonetimi());
        }

        private void KapatSayfayi()
        {
            foreach (Window window in Application.Current.Windows)
            {
                if (window is Window3 mainWindow)
                {
                    mainWindow.GoBack();
                    return;
                }
            }

            if (NavigationService != null && NavigationService.CanGoBack)
                NavigationService.GoBack();
        }

        #endregion

        #region YARDIMCI FONKSİYONLAR

        private async Task<string> GetNextUrunKodu()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri((ApiConfig.Api + "/"));

                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            Class1.JwtToken);

                    var response =
                        await client.GetAsync("stok/sonraki-urun-kodu");

                    if (!response.IsSuccessStatusCode)
                        return "BG0001";

                    return await response.Content.ReadAsStringAsync();
                }
            }
            catch
            {
                return "BG0001";
            }
        }

        private static bool TryDecimal(string input, out decimal val)
        {
            if (string.IsNullOrWhiteSpace(input)) { val = 0; return true; }
            return alpsoftservistakip.Helpers.PriceParser.TryParse(input, out val);
        }

        #endregion
    }
}

