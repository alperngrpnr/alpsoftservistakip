using System.Globalization;
using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public partial class TelefonAlimPage : ContentPage
{
    private readonly ApiService _apiService;
    private string _fotoBase64 = string.Empty;

    public TelefonAlimPage(ApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
        dpAlimTarihi.Date = DateTime.Today;
    }

    private async void BtnImeiOkut_Clicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new BarcodeScannerPage(kod =>
        {
            MainThread.BeginInvokeOnMainThread(() => txtImei.Text = kod.Trim());
        }));
    }

    private async void BtnKamera_Clicked(object? sender, EventArgs e)
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await GlassModal.AlertAsync(this, "Bilgi", "Bu cihazda kamera desteği bulunamadı.", "Tamam");
                return;
            }
            var photo = await MediaPicker.Default.CapturePhotoAsync();
            await LoadPhotoAsync(photo);
        }
        catch (Exception ex)
        {
            await GlassModal.AlertAsync(this, "Kamera Hatası", ex.Message, "Tamam");
        }
    }

    private async void BtnGaleri_Clicked(object? sender, EventArgs e)
    {
        try
        {
            var photos = await MediaPicker.Default.PickPhotosAsync();
            var photo = photos?.FirstOrDefault();
            await LoadPhotoAsync(photo);
        }
        catch (Exception ex)
        {
            await GlassModal.AlertAsync(this, "Galeri Hatası", ex.Message, "Tamam");
        }
    }

    private async Task LoadPhotoAsync(FileResult? photo)
    {
        if (photo == null) return;
        await using var stream = await photo.OpenReadAsync();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();
        _fotoBase64 = Convert.ToBase64String(bytes);
        imgFoto.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
        pnlFotoOnizleme.IsVisible = true;
    }

    private void BtnFotoKaldir_Clicked(object? sender, EventArgs e)
    {
        _fotoBase64 = string.Empty;
        imgFoto.Source = null;
        pnlFotoOnizleme.IsVisible = false;
    }

    private async void BtnKaydet_Clicked(object? sender, EventArgs e)
    {
        var marka = txtMarka.Text?.Trim() ?? "";
        var model = txtModel.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(marka) || string.IsNullOrWhiteSpace(model))
        {
            await GlassModal.AlertAsync(this, "Uyarı", "Marka ve Model alanları zorunludur.", "Tamam");
            return;
        }

        decimal.TryParse((txtAlisFiyat.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var alis);
        decimal.TryParse((txtSatisFiyat.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var satis);
        var kimden = string.IsNullOrWhiteSpace(txtKimden.Text) ? "Müşteri" : txtKimden.Text.Trim();

        var (ok, _, err) = await _apiService.PostAsync<object, object>("TelefonEnvanter/alim", new
        {
            Marka = marka,
            Model = model,
            IMEI = txtImei.Text?.Trim() ?? "",
            Hafiza = txtHafiza.Text?.Trim() ?? "",
            Renk = txtRenk.Text?.Trim() ?? "",
            PilSagligi = txtPil.Text?.Trim() ?? "",
            KozmetikDurum = txtKozmetik.Text?.Trim() ?? "",
            AlisHiyati = alis,
            SatisHiyati = satis,
            Adedi = 1,
            MusteriAdSoyad = kimden,
            MusteriTelefonNo = txtSaticiTel.Text?.Trim() ?? "",
            AlimTarihi = dpAlimTarihi.Date,
            Notlar = txtNotlar.Text?.Trim() ?? "",
            FotoBase64 = string.IsNullOrEmpty(_fotoBase64) ? null : _fotoBase64,
            KasayaGiderIsle = swKasayaGider.IsToggled
        });

        if (ok)
        {
            await GlassModal.AlertAsync(this, "Başarılı", "Telefon envantere eklendi.", "Tamam");
            await Navigation.PopAsync();
        }
        else
        {
            await GlassModal.AlertAsync(this, "Hata", err, "Tamam");
        }
    }
}
