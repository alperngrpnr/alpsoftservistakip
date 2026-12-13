using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Services;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace alpsoftservistakip_Phone_.Pages;

public partial class BarcodeScannerPage : ContentPage
{
    private readonly Action<string> _onScanned;
    private CameraBarcodeReaderView? _barcodeReader;
    private bool _handled;
    private bool _closing;
    private bool _torchOn;

    public BarcodeScannerPage(Action<string> onScanned)
    {
        InitializeComponent();
        _onScanned = onScanned;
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

            // İzin onaylandıktan sonra PreviewView / AVCaptureVideoPreviewLayer yerleşimi için kısa bekleme
            await Task.Delay(150);
            if (_handled || _closing || Handler == null) return;

            BaslatKamera();
            lblKameraDurum.Text = LocalizationService.T("Kamera Aktif · Barkod Taranıyor");
        }
        catch (Exception ex)
        {
            lblKameraDurum.Text = LocalizationService.T("Kamera başlatılamadı");
            await GlassModal.AlertAsync(this, "Kamera Hatası", ex.Message, "Tamam");
        }
    }

    private void BaslatKamera()
    {
        if (_barcodeReader != null)
        {
            _barcodeReader.CameraLocation = CameraLocation.Rear;
            _barcodeReader.IsDetecting = true;
            return;
        }

        _barcodeReader = new CameraBarcodeReaderView
        {
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            CameraLocation = CameraLocation.Rear,
            IsDetecting = true,
            IsTorchOn = _torchOn,
            Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormats.All,
                AutoRotate = true,
                Multiple = false,
                TryHarder = true
            }
        };
        _barcodeReader.BarcodesDetected += BarcodeReader_BarcodesDetected;
        cameraHost.Children.Clear();
        cameraHost.Children.Add(_barcodeReader);
    }

    protected override void OnDisappearing()
    {
        StopCameraSafely();
        base.OnDisappearing();
    }

    private void StopCameraSafely()
    {
        try
        {
            if (_barcodeReader != null)
            {
                _barcodeReader.IsTorchOn = false;
                _barcodeReader.IsDetecting = false;
            }
        }
        catch { }
        _torchOn = false;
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

    private async void BtnFlash_Clicked(object? sender, EventArgs e)
    {
        _torchOn = !_torchOn;
        bool uygulandi = false;

        if (_barcodeReader != null)
        {
            try
            {
                _barcodeReader.IsTorchOn = _torchOn;
                uygulandi = true;
            }
            catch { }
        }

        if (!uygulandi)
        {
            try
            {
                if (_torchOn) await Flashlight.Default.TurnOnAsync();
                else await Flashlight.Default.TurnOffAsync();
                uygulandi = true;
            }
            catch { }
        }

        if (!uygulandi)
        {
            _torchOn = !_torchOn;
            return;
        }

        btnFlash.Text = _torchOn ? "Flaş: Açık" : "Flaş";
        btnFlash.BackgroundColor = _torchOn
            ? Color.FromArgb("#FFD026")
            : Color.FromArgb("#1EFFFFFF");
        btnFlash.TextColor = _torchOn
            ? Color.FromArgb("#0B0F17")
            : Colors.White;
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
        else if (!_closing && !_handled && _barcodeReader != null)
        {
            try { _barcodeReader.IsDetecting = true; } catch { }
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
