using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using alpsoftservistakip_Phone_.Services;

namespace alpsoftservistakip_Phone_.Pages;

public sealed class FisBelgeModel
{
    public string BelgeTipi { get; init; } = "SERVİS FİŞİ";
    public string BelgeNo { get; init; } = "";
    public DateTime Tarih { get; init; } = DateTime.Now;
    public string MusteriAdi { get; init; } = "";
    public string MusteriTel { get; init; } = "";
    public string MusteriAltBilgi { get; init; } = "";
    public string OdemeBilgisi { get; init; } = "";
    public string VadeBilgisi { get; init; } = "";
    public string ToplamBaslik { get; init; } = "TOPLAM TUTAR";
    public string ToplamTutar { get; init; } = "0,00 ₺";
    public string AltNot { get; init; } = "";
    public string WebPdfUrl { get; init; } = "";
    public string WhatsAppMesaj { get; init; } = "";
    public List<FisKalem> Kalemler { get; init; } = new();
}

public sealed class FisKalem
{
    public string Baslik { get; init; } = "";
    public string AltBilgi { get; init; } = "";
    public string SagDeger { get; init; } = "";
    public string DegerRenk { get; init; } = "#0F172A";
}

public partial class FisOnizlemePage : ContentPage
{
    private readonly FisBelgeModel _model;

    public FisOnizlemePage(FisBelgeModel model)
    {
        InitializeComponent();
        _model = model;
        Doldur();
    }

    private void Doldur()
    {
        Title = LocalizationService.T(_model.BelgeTipi);
        lblFirmaAdi.Text = string.IsNullOrWhiteSpace(AppSession.CompanyName) ? "ALPSOFT SERVİS" : AppSession.CompanyName.ToUpperInvariant();
        var firmaTel = string.IsNullOrWhiteSpace(AppSession.CompanyPhone) ? "" : $"Tel: {AppSession.CompanyPhone}";
        var subeStr = string.IsNullOrWhiteSpace(AppSession.ActiveBranchName) ? "" : AppSession.ActiveBranchName;
        lblFirmaDetay.Text = string.Join(" · ", new[] { subeStr, firmaTel }.Where(x => !string.IsNullOrWhiteSpace(x)));

        lblBelgeTipi.Text = LocalizationService.T(_model.BelgeTipi);
        lblBelgeNo.Text = _model.BelgeNo;
        lblMusteriAdi.Text = string.IsNullOrWhiteSpace(_model.MusteriAdi)
            ? LocalizationService.T("Müşteri")
            : LocalizationService.T(_model.MusteriAdi);
        lblTarih.Text = _model.Tarih.ToString("dd.MM.yyyy HH:mm");
        lblMusteriAlt.Text = string.Join(" · ", new[] { _model.MusteriTel, LocalizationService.T(_model.MusteriAltBilgi) }.Where(x => !string.IsNullOrWhiteSpace(x)));
        lblMusteriAlt.IsVisible = !string.IsNullOrWhiteSpace(lblMusteriAlt.Text);

        pnlKalemler.Children.Clear();
        foreach (var k in _model.Kalemler)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 10,
                Padding = new Thickness(4, 5)
            };

            var left = new VerticalStackLayout { Spacing = 2 };
            left.Children.Add(new Label
            {
                Text = LocalizationService.T(k.Baslik),
                TextColor = Color.FromArgb("#0F172A"),
                FontSize = 13,
                FontAttributes = FontAttributes.Bold
            });
            if (!string.IsNullOrWhiteSpace(k.AltBilgi))
            {
                left.Children.Add(new Label
                {
                    Text = LocalizationService.T(k.AltBilgi),
                    TextColor = Color.FromArgb("#64748B"),
                    FontSize = 11.5
                });
            }
            grid.Add(left, 0, 0);

            if (!string.IsNullOrWhiteSpace(k.SagDeger))
            {
                grid.Add(new Label
                {
                    Text = LocalizationService.T(k.SagDeger),
                    TextColor = Color.FromArgb(k.DegerRenk),
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.End
                }, 1, 0);
            }

            pnlKalemler.Children.Add(grid);
            pnlKalemler.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#F1F5F9") });
        }

        lblOdemeTipi.Text = string.IsNullOrWhiteSpace(_model.OdemeBilgisi) ? "" : LocalizationService.T(_model.OdemeBilgisi);
        lblVadeBilgi.Text = LocalizationService.T(_model.VadeBilgisi);
        lblToplamBaslik.Text = LocalizationService.T(_model.ToplamBaslik);
        lblToplamTutar.Text = _model.ToplamTutar;
        if (!string.IsNullOrWhiteSpace(_model.AltNot))
        {
            lblAltNot.Text = LocalizationService.T(_model.AltNot);
            lblAltNot.IsVisible = true;
        }

        btnPdfAc.IsVisible = !string.IsNullOrWhiteSpace(_model.WebPdfUrl);
    }

    private async void BtnGorselPaylas_Clicked(object? sender, EventArgs e)
    {
        try
        {
            var shot = await docCard.CaptureAsync();
            if (shot == null)
            {
                await GlassModal.AlertAsync(this, "Hata", "Belge görseli oluşturulamadı.", "Tamam");
                return;
            }

            string fileName = $"AlpSoft_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            string filePath = Path.Combine(FileSystem.CacheDirectory, fileName);
            await using (var fs = File.Create(filePath))
            {
                await shot.CopyToAsync(fs, ScreenshotFormat.Png);
            }

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = $"{_model.BelgeTipi} - {_model.MusteriAdi}",
                File = new ShareFile(filePath, "image/png")
            });
        }
        catch (Exception ex)
        {
            await GlassModal.AlertAsync(this, "Paylaşım Hatası", ex.Message, "Tamam");
        }
    }

    private async void BtnWhatsApp_Clicked(object? sender, EventArgs e)
    {
        var salutation = LocalizationService.CurrentLang switch
        {
            "en" => $"Dear {_model.MusteriAdi},",
            "de" => $"Sehr geehrte(r) {_model.MusteriAdi},",
            "sq" => $"I/E nderuar {_model.MusteriAdi},",
            "pl" => $"Szanowny/a {_model.MusteriAdi},",
            _ => $"Sayın {_model.MusteriAdi},"
        };
        var msg = string.IsNullOrWhiteSpace(_model.WhatsAppMesaj)
            ? $"{salutation}\n{LocalizationService.T(_model.BelgeTipi)} ({_model.BelgeNo})\n{LocalizationService.T(_model.ToplamBaslik)}: {_model.ToplamTutar}"
            : _model.WhatsAppMesaj;
        await MobileActions.OpenWhatsAppAsync(_model.MusteriTel, msg);
    }

    private async void BtnPdfAc_Clicked(object? sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_model.WebPdfUrl))
            await Launcher.Default.OpenAsync(_model.WebPdfUrl);
    }
}
