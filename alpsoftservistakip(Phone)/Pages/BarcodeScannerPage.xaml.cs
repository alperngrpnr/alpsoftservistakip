using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Services;
using ZXing.Net.Maui;

namespace alpsoftservistakip_Phone_.Pages;

public partial class BarcodeScannerPage : ContentPage
{
    private readonly Action<string> _onScanned;
    private bool _handled;
    private bool _closing;

    public BarcodeScannerPage(Action<string> onScanned)
    {
        InitializeComponent();
        _onScanned = onScanned;
        barcodeReader.Options = new BarcodeReaderOptions
        {
            Formats = BarcodeFormats.All,
            AutoRotate = true,
            Multiple = false,
            TryHarder = true
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_handled || _closing) return;

        try
        {
            LocalizationService.LocalizePage(this);
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();

            if (status != PermissionStatus.Granted)
            {
                lblKameraDurum.Text = LocalizationService.T("Kamera izni verilmedi");
                await GlassModal.AlertAsync(this, "Kamera İzni", "Barkod okutabilmek için Ayarlar'dan kamera izni vermeniz veya 'Elle Gir' butonunu kullanmanız gerekir.", "Tamam");
                return;
            }

            // iOS 18 AVCaptureVideoPreviewLayer yerleşimi için kısa bekleme
            await Task.Delay(140);
            if (_handled || _closing || Handler == null) return;

            barcodeReader.CameraLocation = CameraLocation.Rear;
            barcodeReader.IsDetecting = true;
            lblKameraDurum.Text = LocalizationService.T("Kamera Aktif · Barkod Taranıyor");
        }
        catch (Exception ex)
        {
            lblKameraDurum.Text = LocalizationService.T("Kamera başlatılamadı");
            await GlassModal.AlertAsync(this, "Kamera Hatası", ex.Message, "Tamam");
        }
    }

    protected override void OnDisappearing()
    {
        StopCameraSafely();
        base.OnDisappearing();
    }

    private void StopCameraSafely()
    {
        try { barcodeReader.IsDetecting = false; } catch { }
        try { barcodeReader.IsTorchOn = false; } catch { }
    }

    private void BarcodeReader_BarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        if (_handled || _closing) return;
        var first = e.Results?.FirstOrDefault()?.Value;
        if (string.IsNullOrWhiteSpace(first)) return;

        _handled = true;
        StopCameraSafely();

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try { Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(60)); } catch { }
            await CloseModalSafelyAsync();
            _onScanned(first.Trim());
        });
    }

    private void BtnFlash_Clicked(object? sender, EventArgs e)
    {
        try
        {
            barcodeReader.IsTorchOn = !barcodeReader.IsTorchOn;
            btnFlash.BackgroundColor = barcodeReader.IsTorchOn
                ? Color.FromArgb("#FFD026")
                : Color.FromArgb("#1EFFFFFF");
            btnFlash.TextColor = barcodeReader.IsTorchOn
                ? Color.FromArgb("#0B0F17")
                : Colors.White;
        }
        catch { }
    }

    private async void BtnManuel_Clicked(object? sender, EventArgs e)
    {
        StopCameraSafely();
        var kod = await GlassModal.PromptAsync(this, "Barkod / Kod Girin", "Barkod veya seri numarasını yazın:", "Uygula", "İptal");
        if (!string.IsNullOrWhiteSpace(kod))
        {
            _handled = true;
            await CloseModalSafelyAsync();
            _onScanned(kod.Trim());
        }
        else if (!_closing && !_handled)
        {
            try { barcodeReader.IsDetecting = true; } catch { }
        }
    }

    private async void BtnKapat_Clicked(object? sender, EventArgs e)
    {
        await CloseModalSafelyAsync();
    }

    private async Task CloseModalSafelyAsync()
    {
        if (_closing) return;
        _closing = true;
        StopCameraSafely();
        try
        {
            if (Navigation.ModalStack.Contains(this))
                await Navigation.PopModalAsync();
        }
        catch { }
    }
}
