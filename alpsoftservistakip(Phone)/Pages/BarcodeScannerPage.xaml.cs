using alpsoftservistakip_Phone_.Controls;
using ZXing.Net.Maui;

namespace alpsoftservistakip_Phone_.Pages;

public partial class BarcodeScannerPage : ContentPage
{
    private readonly Action<string> _onScanned;
    private bool _handled;

    public BarcodeScannerPage(Action<string> onScanned)
    {
        InitializeComponent();
        _onScanned = onScanned;
        barcodeReader.Options = new BarcodeReaderOptions
        {
            Formats = BarcodeFormats.All,
            AutoRotate = true,
            Multiple = false
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted)
            status = await Permissions.RequestAsync<Permissions.Camera>();

        if (status != PermissionStatus.Granted)
        {
            await GlassModal.AlertAsync(this, "Kamera İzni", "Barkod okutabilmek için kamera izni gereklidir.", "Tamam");
            await Navigation.PopModalAsync();
        }
    }

    private void BarcodeReader_BarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        if (_handled) return;
        var first = e.Results?.FirstOrDefault()?.Value;
        if (string.IsNullOrWhiteSpace(first)) return;

        _handled = true;
        barcodeReader.IsDetecting = false;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try { Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(60)); } catch { }
            await Navigation.PopModalAsync();
            _onScanned(first.Trim());
        });
    }

    private void BtnFlash_Clicked(object? sender, EventArgs e)
        => barcodeReader.IsTorchOn = !barcodeReader.IsTorchOn;

    private async void BtnKapat_Clicked(object? sender, EventArgs e)
        => await Navigation.PopModalAsync();
}
