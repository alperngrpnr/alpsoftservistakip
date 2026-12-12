using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace alpsoftservistakip
{
    public partial class PageKategoriYonetimi : Page
    {
        private List<KategoriDto> _kategorilerList = new List<KategoriDto>();
        private List<MarkaDto> _markalarList = new List<MarkaDto>();
        private List<ModelDto> _modellerList = new List<ModelDto>();

        private int? _seciliKategoriId = null;
        private int? _seciliMarkaId = null;
        private int? _seciliModelId = null;

        public PageKategoriYonetimi()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await TumVerileriYenile();
        }

        private async Task TumVerileriYenile()
        {
            await KategorileriListele();
            await MarkalariListele();
            await ModelleriListele();
        }

        #region KATEGORİ İŞLEMLERİ

        private async Task KategorileriListele()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = await client.GetStringAsync($"{ApiConfig.Api}/Kategoriler");
                    _kategorilerList = JsonConvert.DeserializeObject<List<KategoriDto>>(json) ?? new List<KategoriDto>();

                    FiltreleKategoriler(txtAramaKategori.Text);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Kategoriler listelenirken hata oluştu:\n" + ex.Message);
            }
        }

        private void txtAramaKategori_TextChanged(object sender, TextChangedEventArgs e)
        {
            FiltreleKategoriler(txtAramaKategori.Text);
        }

        private void FiltreleKategoriler(string arama)
        {
            if (string.IsNullOrWhiteSpace(arama))
            {
                dgKategoriler.ItemsSource = _kategorilerList;
            }
            else
            {
                arama = arama.ToLower();
                dgKategoriler.ItemsSource = _kategorilerList.Where(k =>
                    k.KategoriAd != null && k.KategoriAd.ToLower().Contains(arama)
                ).ToList();
            }
        }

        private async void btnKategoriEkle_Click(object sender, RoutedEventArgs e)
        {
            string kategoriAdi = txtYeniKategori.Text.Trim();
            if (string.IsNullOrEmpty(kategoriAdi))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir kategori adı girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    KategoriDto dto = new KategoriDto { KategoriAd = kategoriAdi };
                    if (_seciliKategoriId.HasValue) dto.Id = _seciliKategoriId.Value;

                    string json = JsonConvert.SerializeObject(dto);
                    StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response;
                    if (_seciliKategoriId.HasValue)
                    {
                        response = await client.PutAsync($"{ApiConfig.Api}/Kategoriler/{_seciliKategoriId.Value}", content);
                    }
                    else
                    {
                        response = await client.PostAsync($"{ApiConfig.Api}/Kategoriler", content);
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başarısız:\n" + err);
                        return;
                    }
                }

                KategoriFormSifirla();
                await KategorileriListele();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata oluştu:\n" + ex.Message);
            }
        }

        private void btnKategoriDuzenle_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is KategoriDto item)
            {
                _seciliKategoriId = item.Id;
                txtYeniKategori.Text = item.KategoriAd;
                lblKategoriFormBaslik.Text = "Kategori Düzenle (#" + item.Id + ")";
                btnKategoriEkle.Content = "Değişiklikleri Kaydet";
                btnKategoriIptal.Visibility = Visibility.Visible;
                txtYeniKategori.Focus();
            }
        }

        private async void btnKategoriSil_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is KategoriDto item)
            {
                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{item.KategoriAd}' kategorisini silmek istediğinize emin misiniz?", "Silme Onayı", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (onay != MessageBoxResult.Yes) return;

                try
                {
                    using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                        var response = await client.DeleteAsync($"{ApiConfig.Api}/Kategoriler/{item.Id}");
                        if (!response.IsSuccessStatusCode)
                        {
                            string err = await response.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(err, "Silinemedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    if (_seciliKategoriId == item.Id) KategoriFormSifirla();
                    await KategorileriListele();
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme hatası:\n" + ex.Message);
                }
            }
        }

        private void btnKategoriIptal_Click(object sender, RoutedEventArgs e)
        {
            KategoriFormSifirla();
        }

        private void KategoriFormSifirla()
        {
            _seciliKategoriId = null;
            txtYeniKategori.Clear();
            lblKategoriFormBaslik.Text = "Yeni Kategori Ekle";
            btnKategoriEkle.Content = "Kategoriyi Kaydet";
            btnKategoriIptal.Visibility = Visibility.Collapsed;
        }

        #endregion

        #region MARKA İŞLEMLERİ

        private async Task MarkalariListele()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = await client.GetStringAsync($"{ApiConfig.Api}/Kategoriler/markalar");
                    _markalarList = JsonConvert.DeserializeObject<List<MarkaDto>>(json) ?? new List<MarkaDto>();

                    cmbModelIcinMarka.ItemsSource = _markalarList;
                    FiltreleMarkalar(txtAramaMarka.Text);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Markalar listelenirken hata oluştu:\n" + ex.Message);
            }
        }

        private void txtAramaMarka_TextChanged(object sender, TextChangedEventArgs e)
        {
            FiltreleMarkalar(txtAramaMarka.Text);
        }

        private void FiltreleMarkalar(string arama)
        {
            if (string.IsNullOrWhiteSpace(arama))
            {
                dgMarkalar.ItemsSource = _markalarList;
            }
            else
            {
                arama = arama.ToLower();
                dgMarkalar.ItemsSource = _markalarList.Where(m =>
                    m.MarkaAd != null && m.MarkaAd.ToLower().Contains(arama)
                ).ToList();
            }
        }

        private async void btnMarkaEkle_Click(object sender, RoutedEventArgs e)
        {
            string markaAdi = txtYeniMarka.Text.Trim();
            if (string.IsNullOrEmpty(markaAdi))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir marka adı girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    MarkaDto dto = new MarkaDto { MarkaAd = markaAdi };
                    if (_seciliMarkaId.HasValue) dto.Id = _seciliMarkaId.Value;

                    string json = JsonConvert.SerializeObject(dto);
                    StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response;
                    if (_seciliMarkaId.HasValue)
                    {
                        response = await client.PutAsync($"{ApiConfig.Api}/Kategoriler/markalar/{_seciliMarkaId.Value}", content);
                    }
                    else
                    {
                        response = await client.PostAsync($"{ApiConfig.Api}/Kategoriler/markalar", content);
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başarısız:\n" + err);
                        return;
                    }
                }

                MarkaFormSifirla();
                await MarkalariListele();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata oluştu:\n" + ex.Message);
            }
        }

        private void btnMarkaDuzenle_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is MarkaDto item)
            {
                _seciliMarkaId = item.Id;
                txtYeniMarka.Text = item.MarkaAd;
                lblMarkaFormBaslik.Text = "Marka Düzenle (#" + item.Id + ")";
                btnMarkaEkle.Content = "Değişiklikleri Kaydet";
                btnMarkaIptal.Visibility = Visibility.Visible;
                txtYeniMarka.Focus();
            }
        }

        private async void btnMarkaSil_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is MarkaDto item)
            {
                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{item.MarkaAd}' markasını silmek istediğinize emin misiniz?", "Silme Onayı", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (onay != MessageBoxResult.Yes) return;

                try
                {
                    using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                        var response = await client.DeleteAsync($"{ApiConfig.Api}/Kategoriler/markalar/{item.Id}");
                        if (!response.IsSuccessStatusCode)
                        {
                            string err = await response.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(err, "Silinemedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    if (_seciliMarkaId == item.Id) MarkaFormSifirla();
                    await MarkalariListele();
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme hatası:\n" + ex.Message);
                }
            }
        }

        private void btnMarkaIptal_Click(object sender, RoutedEventArgs e)
        {
            MarkaFormSifirla();
        }

        private void MarkaFormSifirla()
        {
            _seciliMarkaId = null;
            txtYeniMarka.Clear();
            lblMarkaFormBaslik.Text = "Yeni Marka Ekle";
            btnMarkaEkle.Content = "Markayı Kaydet";
            btnMarkaIptal.Visibility = Visibility.Collapsed;
        }

        #endregion

        #region MODEL İŞLEMLERİ

        private async Task ModelleriListele()
        {
            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = await client.GetStringAsync($"{ApiConfig.Api}/Kategoriler/modeller");
                    _modellerList = JsonConvert.DeserializeObject<List<ModelDto>>(json) ?? new List<ModelDto>();

                    FiltreleModeller(txtAramaModel.Text);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Modeller listelenirken hata oluştu:\n" + ex.Message);
            }
        }

        private void txtAramaModel_TextChanged(object sender, TextChangedEventArgs e)
        {
            FiltreleModeller(txtAramaModel.Text);
        }

        private void FiltreleModeller(string arama)
        {
            if (string.IsNullOrWhiteSpace(arama))
            {
                dgModeller.ItemsSource = _modellerList;
            }
            else
            {
                arama = arama.ToLower();
                dgModeller.ItemsSource = _modellerList.Where(m =>
                    (m.ModelAd != null && m.ModelAd.ToLower().Contains(arama)) ||
                    (m.MarkaAd != null && m.MarkaAd.ToLower().Contains(arama))
                ).ToList();
            }
        }

        private async void btnModelEkle_Click(object sender, RoutedEventArgs e)
        {
            string modelAdi = txtYeniModel.Text.Trim();

            if (cmbModelIcinMarka.SelectedValue == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen modelin bağlı olacağı markayı seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(modelAdi))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir model adı girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int secilenMarkaId = Convert.ToInt32(cmbModelIcinMarka.SelectedValue);

            try
            {
                using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string markaAd = (cmbModelIcinMarka.SelectedItem as MarkaDto)?.MarkaAd ?? "";
                    ModelDto dto = new ModelDto
                    {
                        MarkaId = secilenMarkaId,
                        MarkaAd = markaAd,
                        ModelAd = modelAdi
                    };
                    if (_seciliModelId.HasValue) dto.Id = _seciliModelId.Value;

                    string json = JsonConvert.SerializeObject(dto);
                    StringContent content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response;
                    if (_seciliModelId.HasValue)
                    {
                        response = await client.PutAsync($"{ApiConfig.Api}/Kategoriler/modeller/{_seciliModelId.Value}", content);
                    }
                    else
                    {
                        response = await client.PostAsync($"{ApiConfig.Api}/Kategoriler/modeller", content);
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        if (await SessionHelper.CheckSession(response)) return;
                        string err = await response.Content.ReadAsStringAsync();
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("İşlem başarısız:\n" + err);
                        return;
                    }
                }

                ModelFormSifirla();
                await ModelleriListele();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Hata oluştu:\n" + ex.Message);
            }
        }

        private void btnModelDuzenle_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is ModelDto item)
            {
                _seciliModelId = item.Id;
                txtYeniModel.Text = item.ModelAd;
                cmbModelIcinMarka.SelectedValue = item.MarkaId;
                lblModelFormBaslik.Text = "Model Düzenle (#" + item.Id + ")";
                btnModelEkle.Content = "Değişiklikleri Kaydet";
                btnModelIptal.Visibility = Visibility.Visible;
                txtYeniModel.Focus();
            }
        }

        private async void btnModelSil_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is ModelDto item)
            {
                var onay = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{item.ModelAd}' modelini silmek istediğinize emin misiniz?", "Silme Onayı", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (onay != MessageBoxResult.Yes) return;

                try
                {
                    using (HttpClient client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                        var response = await client.DeleteAsync($"{ApiConfig.Api}/Kategoriler/modeller/{item.Id}");
                        if (!response.IsSuccessStatusCode)
                        {
                            string err = await response.Content.ReadAsStringAsync();
                            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(err, "Silinemedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    if (_seciliModelId == item.Id) ModelFormSifirla();
                    await ModelleriListele();
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Silme hatası:\n" + ex.Message);
                }
            }
        }

        private void btnModelIptal_Click(object sender, RoutedEventArgs e)
        {
            ModelFormSifirla();
        }

        private void ModelFormSifirla()
        {
            _seciliModelId = null;
            txtYeniModel.Clear();
            cmbModelIcinMarka.SelectedIndex = -1;
            lblModelFormBaslik.Text = "Yeni Model Ekle";
            btnModelEkle.Content = "Modeli Kaydet";
            btnModelIptal.Visibility = Visibility.Collapsed;
        }

        #endregion

        private void btnGeri_Click(object sender, RoutedEventArgs e)
        {
            foreach (Window w in Application.Current.Windows)
            {
                if (w is Window3 win3)
                {
                    win3.GoBack();
                    return;
                }
            }

            if (NavigationService != null && NavigationService.CanGoBack)
                NavigationService.GoBack();
        }
    }
}
