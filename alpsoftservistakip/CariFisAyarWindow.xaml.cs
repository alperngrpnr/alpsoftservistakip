using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;

namespace alpsoftservistakip
{
    public partial class CariFisAyarWindow : Window
    {
        private readonly int _cariId;
        private readonly string _musteriAdi;
        private readonly decimal _guncelBakiye;
        private readonly string _durum;
        private readonly List<CariHareketDto> _tumHareketler;
        private readonly string _belgeBasligi;
        private readonly string _belgeAltKategori;
        private readonly string _pencereBaslik;
        private string _telefon;
        private bool _isInitializing = true;

        public CariFisAyarWindow(
            int cariId, 
            string musteriAdi, 
            decimal guncelBakiye, 
            string durum, 
            List<CariHareketDto> tumHareketler, 
            DateTime? initialStart = null, 
            DateTime? initialEnd = null,
            string belgeBasligi = "CARİ HESAP EKSTRESİ",
            string pencereBaslik = "Cari Fiş ve Ekstre Görüntüleme",
            string belgeAltKategori = "HESAP EKSTRESİ VE MUTABAKAT",
            string telefon = "")
        {
            InitializeComponent();
            _cariId = cariId;
            _musteriAdi = (musteriAdi ?? "").Replace(" - Cari Hesabı", "").Trim();
            _guncelBakiye = guncelBakiye;
            _durum = durum ?? "";
            _tumHareketler = tumHareketler ?? new List<CariHareketDto>();
            _belgeBasligi = !string.IsNullOrWhiteSpace(belgeBasligi) ? belgeBasligi : "CARİ HESAP EKSTRESİ";
            _belgeAltKategori = !string.IsNullOrWhiteSpace(belgeAltKategori) ? belgeAltKategori : "HESAP EKSTRESİ VE MUTABAKAT";
            _pencereBaslik = !string.IsNullOrWhiteSpace(pencereBaslik) ? pencereBaslik : "Cari Fiş ve Ekstre Görüntüleme";
            _telefon = telefon ?? "";

            if (txtPencereBaslik != null) txtPencereBaslik.Text = _pencereBaslik;
            if (txtMusteriTelefon != null) txtMusteriTelefon.Text = _telefon;
            if (rbA4Ekstre != null)
            {
                string turKisa = _belgeBasligi.IndexOf("Veresiye", StringComparison.OrdinalIgnoreCase) >= 0 ? "Veresiye" : "Cari";
                rbA4Ekstre.Content = $"A4 Kurumsal {turKisa} Ekstresi";
            }

            string sirketKisa = NotificationService.GetGecerliFirmaAdi();
            string iletisim = NotificationService.GetGecerliFirmaTelefon();
            if (string.IsNullOrWhiteSpace(iletisim)) iletisim = Class1.AktifKullanici?.IletisimBilgisi ?? "";
            string kayitliIban = NotificationService.GetGecerliIban();

            txtSirketBasligi.Text = sirketKisa;
            txtIletisim.Text = iletisim;
            txtIbanMetni.Text = !string.IsNullOrWhiteSpace(kayitliIban)
                ? (kayitliIban.IndexOf(sirketKisa, StringComparison.OrdinalIgnoreCase) >= 0 ? kayitliIban : $"{kayitliIban} • {sirketKisa}")
                : $"TR-- ---- ---- ---- ---- ---- -- • {sirketKisa}";
            txtOzelNot.Text = "Lütfen ödemelerinizde cari unvanınızı veya hesap kodunuzu belirtiniz. Zamanında yapılan ödemeleriniz için teşekkür ederiz.";

            if (string.IsNullOrWhiteSpace(kayitliIban))
            {
                Loaded += async (s, ev) =>
                {
                    try
                    {
                        using (var client = new System.Net.Http.HttpClient())
                        {
                            client.BaseAddress = new Uri(Helpers.ApiConfig.Api + "/");
                            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                            var res = await client.GetAsync("Settings/company");
                            if (res.IsSuccessStatusCode)
                            {
                                string json = await res.Content.ReadAsStringAsync();
                                var comp = Newtonsoft.Json.JsonConvert.DeserializeObject<CompanySettingsDto>(json);
                                if (!string.IsNullOrWhiteSpace(comp?.Iban))
                                {
                                    string apiIban = comp.Iban.Trim();
                                    var pSet = Helpers.PatronRaporSettings.Load();
                                    pSet.FirmaIban = apiIban;
                                    pSet.Save();
                                    if (Class1.AktifKullanici != null) Class1.AktifKullanici.Iban = apiIban;
                                    txtIbanMetni.Text = apiIban.IndexOf(sirketKisa, StringComparison.OrdinalIgnoreCase) >= 0
                                        ? apiIban
                                        : $"{apiIban} • {sirketKisa}";
                                    GuncelleOnizleme();
                                }
                            }
                        }
                    }
                    catch { }
                };
            }

            if (initialStart.HasValue || initialEnd.HasValue)
            {
                rbFiltreliTarih.IsChecked = true;
                dpBaslangic.SelectedDate = initialStart;
                dpBitis.SelectedDate = initialEnd;
            }

            PreviewKeyDown += (s, ev) =>
            {
                if (ev.Key == Key.Escape)
                {
                    this.Close();
                }
            };

            _isInitializing = false;
            GuncelleOnizleme();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void OptionChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            GuncelleOnizleme();
        }

        private void DatePicker_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            if (rbFiltreliTarih != null && rbFiltreliTarih.IsChecked != true)
            {
                rbFiltreliTarih.IsChecked = true;
            }
            GuncelleOnizleme();
        }

        private void TextBox_Changed(object sender, TextChangedEventArgs e)
        {
            if (_isInitializing) return;
            GuncelleOnizleme();
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private List<CariHareketDto> FiltrelenmisHareketleriAl()
        {
            var list = _tumHareketler.AsEnumerable();

            // Eğer tabloda seçili kayıtlar varsa önceliklendir
            var secililer = _tumHareketler.Where(x => x.Secili).ToList();
            if (secililer.Count > 0)
            {
                return secililer;
            }

            if (rbFiltreliTarih.IsChecked == true)
            {
                if (dpBaslangic.SelectedDate.HasValue)
                {
                    list = list.Where(x => x.IslemTarihi.Date >= dpBaslangic.SelectedDate.Value.Date);
                }
                if (dpBitis.SelectedDate.HasValue)
                {
                    list = list.Where(x => x.IslemTarihi.Date <= dpBitis.SelectedDate.Value.Date);
                }
            }

            return list.OrderByDescending(x => x.IslemTarihi).ToList();
        }

        private void GuncelleOnizleme()
        {
            if (pnlOnizlemeIcerik == null) return;
            pnlOnizlemeIcerik.Children.Clear();

            var hareketler = FiltrelenmisHareketleriAl();
            bool isA4 = rbA4Ekstre.IsChecked == true;

            if (isA4)
            {
                RenderA4Ekstre(hareketler);
            }
            else
            {
                RenderTermalFis(hareketler);
            }

            try
            {
                Helpers.LocalizationService.ApplyToTree(bdrKagit);
            }
            catch { }
        }

        private void RenderA4Ekstre(List<CariHareketDto> hareketler)
        {
            bdrKagit.Width = 710;
            pnlOnizlemeIcerik.Width = 660;
            txtOnizlemeModu.Text = "A4 Kurumsal Ekstre";
            txtOnizlemeModu.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));

            // 1. ÜST BAŞLIK & LOGO
            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string sirketKisa = !string.IsNullOrWhiteSpace(txtSirketBasligi?.Text) ? txtSirketBasligi.Text.Trim().ToUpper() : "TEKNİK SERVİS";
            string iletisim = !string.IsNullOrWhiteSpace(txtIletisim?.Text) ? txtIletisim.Text.Trim() : "Müşteri İletişim & Destek Servisi";

            StackPanel leftHeader = new StackPanel();
            StackPanel brandPill = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            Border logoBox = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 8, 0)
            };
            logoBox.Child = new TextBlock { Text = sirketKisa, FontSize = 12, FontWeight = FontWeights.Black, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026")) };
            brandPill.Children.Add(logoBox);
            brandPill.Children.Add(new TextBlock { Text = _belgeAltKategori ?? "HESAP EKSTRESİ VE MUTABAKAT", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155")), VerticalAlignment = VerticalAlignment.Center });
            leftHeader.Children.Add(brandPill);

            leftHeader.Children.Add(new TextBlock { Text = _belgeBasligi ?? "CARİ HESAP EKSTRESİ", FontSize = 22, FontWeight = FontWeights.Black, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")) });
            leftHeader.Children.Add(new TextBlock { Text = iletisim, FontSize = 10.5, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")), Margin = new Thickness(0, 2, 0, 0) });
            Grid.SetColumn(leftHeader, 0);
            header.Children.Add(leftHeader);

            Border rightBadge = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 6, 12, 6),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel rightStack = new StackPanel();
            rightStack.Children.Add(new TextBlock { Text = $"EKSTRE NO: EKS-{_cariId:D5}", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), HorizontalAlignment = HorizontalAlignment.Right });
            rightStack.Children.Add(new TextBlock { Text = $"TARİH: {DateTime.Now:dd.MM.yyyy HH:mm}", FontSize = 10, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) });
            rightBadge.Child = rightStack;
            Grid.SetColumn(rightBadge, 1);
            header.Children.Add(rightBadge);

            pnlOnizlemeIcerik.Children.Add(header);
            pnlOnizlemeIcerik.Children.Add(new Border { Height = 1.5, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), Margin = new Thickness(0, 0, 0, 14) });

            // 2. MÜŞTERİ BİLGİSİ VE BAKİYE KARTI
            Grid infoGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border custCard = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 10, 12, 10)
            };
            StackPanel custStack = new StackPanel();
            custStack.Children.Add(new TextBlock { Text = "MÜŞTERİ / CARİ UNVANI", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")) });
            custStack.Children.Add(new TextBlock { Text = _musteriAdi, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap });
            if (rbFiltreliTarih.IsChecked == true && (dpBaslangic.SelectedDate.HasValue || dpBitis.SelectedDate.HasValue))
            {
                string b = dpBaslangic.SelectedDate?.ToString("dd.MM.yyyy") ?? "Tüm Geçmiş";
                string s = dpBitis.SelectedDate?.ToString("dd.MM.yyyy") ?? "Bugün";
                custStack.Children.Add(new TextBlock { Text = $"Dönem Aralığı: {b} - {s}", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB")), Margin = new Thickness(0, 4, 0, 0) });
            }
            custCard.Child = custStack;
            Grid.SetColumn(custCard, 0);
            infoGrid.Children.Add(custCard);

            if (chkBakiyeOzet.IsChecked == true)
            {
                Border balCard = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7")),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDE68A")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 10, 12, 10)
                };
                StackPanel balStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
                balStack.Children.Add(new TextBlock { Text = "GÜNCEL HESAP BAKİYESİ", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#92400E")), HorizontalAlignment = HorizontalAlignment.Right });
                balStack.Children.Add(new TextBlock { Text = _guncelBakiye.ToString("N2", new CultureInfo("tr-TR")) + " ₺", FontSize = 18, FontWeight = FontWeights.Black, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#78350F")), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) });
                balStack.Children.Add(new TextBlock { Text = _durum, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309")), HorizontalAlignment = HorizontalAlignment.Right });
                balCard.Child = balStack;
                Grid.SetColumn(balCard, 2);
                infoGrid.Children.Add(balCard);
            }

            pnlOnizlemeIcerik.Children.Add(infoGrid);

            // 3. HAREKETLER TABLOSU
            Border tableBox = new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Background = Brushes.White,
                Margin = new Thickness(0, 0, 0, 12)
            };

            StackPanel tableStack = new StackPanel();

            // Table Header
            Grid tableHeader = new Grid { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), Height = 32 };
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(85) });
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });

            void AddHeaderCol(string text, int col, HorizontalAlignment align = HorizontalAlignment.Left)
            {
                TextBlock tb = new TextBlock
                {
                    Text = text,
                    Foreground = Brushes.White,
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = align,
                    Margin = new Thickness(col == 0 ? 8 : 4, 0, col == 4 ? 8 : 4, 0)
                };
                Grid.SetColumn(tb, col);
                tableHeader.Children.Add(tb);
            }

            AddHeaderCol("TARİH", 0);
            AddHeaderCol("İŞLEM TÜRÜ", 1);
            AddHeaderCol("AÇIKLAMA", 2);
            AddHeaderCol("İŞLEM YAPAN", 3);
            AddHeaderCol("TUTAR", 4, HorizontalAlignment.Right);
            tableStack.Children.Add(tableHeader);

            // Table Rows
            decimal topBorc = 0;
            decimal topTahsilat = 0;
            int rowIndex = 0;

            foreach (var h in hareketler)
            {
                bool isOdendi = (h.IslemTipi ?? "").IndexOf("Ödendi", StringComparison.OrdinalIgnoreCase) >= 0 || (h.IslemTipi ?? "").IndexOf("Odendi", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isTahsilat = (h.IslemTipi ?? "").IndexOf("Tahsilat", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isBorc = !isOdendi && !isTahsilat && (h.IslemTipi ?? "").IndexOf("Borç", StringComparison.OrdinalIgnoreCase) >= 0;

                if (isBorc) topBorc += h.Tutar; 
                else if (isTahsilat) topTahsilat += h.Tutar;

                Grid rowGrid = new Grid
                {
                    Background = rowIndex % 2 == 1 ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC")) : Brushes.White,
                    MinHeight = 28
                };
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(85) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });

                void AddRowCol(string text, int col, bool bold = false, Brush brush = null, HorizontalAlignment align = HorizontalAlignment.Left)
                {
                    TextBlock tb = new TextBlock
                    {
                        Text = text,
                        Foreground = brush ?? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B")),
                        FontSize = 10.5,
                        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = align,
                        Margin = new Thickness(col == 0 ? 8 : 4, 4, col == 4 ? 8 : 4, 4),
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    Grid.SetColumn(tb, col);
                    rowGrid.Children.Add(tb);
                }

                Brush badgeBrush = isBorc 
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626")) 
                    : (isOdendi 
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#16A34A")) 
                        : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0284C7")));

                AddRowCol(h.IslemTarihi.ToString("dd.MM.yyyy"), 0);
                AddRowCol(Helpers.LocalizationService.T(h.IslemTipi ?? "-"), 1, true, badgeBrush);
                AddRowCol(h.Aciklama ?? "-", 2);
                AddRowCol(h.IslemYapan ?? "-", 3, false, new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")));
                AddRowCol(h.Tutar.ToString("N2", new CultureInfo("tr-TR")) + " ₺", 4, true, badgeBrush, HorizontalAlignment.Right);

                tableStack.Children.Add(rowGrid);
                tableStack.Children.Add(new Border { Height = 1, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F1F5F9")) });
                rowIndex++;
            }

            if (hareketler.Count == 0)
            {
                TextBlock emptyTb = new TextBlock
                {
                    Text = "Seçilen kriterlerde hesap hareketi bulunamadı.",
                    FontSize = 11,
                    Foreground = Brushes.Gray,
                    FontStyle = FontStyles.Italic,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 20)
                };
                tableStack.Children.Add(emptyTb);
            }

            tableBox.Child = tableStack;
            pnlOnizlemeIcerik.Children.Add(tableBox);

            // 4. İSTATİSTİK TOPLAMLAR (Varsa)
            if (chkToplamlar.IsChecked == true)
            {
                Border statBox = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC")),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 12)
                };
                Grid statGrid = new Grid();
                statGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                statGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                statGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                void AddStat(string title, string val, Brush valBrush, int col)
                {
                    StackPanel sp = new StackPanel { HorizontalAlignment = col == 0 ? HorizontalAlignment.Left : (col == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Center) };
                    sp.Children.Add(new TextBlock { Text = title, FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")) });
                    sp.Children.Add(new TextBlock { Text = val, FontSize = 13, FontWeight = FontWeights.Black, Foreground = valBrush, Margin = new Thickness(0, 2, 0, 0) });
                    Grid.SetColumn(sp, col);
                    statGrid.Children.Add(sp);
                }

                AddStat("DÖNEM TOPLAM BORÇ", topBorc.ToString("N2", new CultureInfo("tr-TR")) + " ₺", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626")), 0);
                AddStat("DÖNEM TOPLAM TAHSİLAT", topTahsilat.ToString("N2", new CultureInfo("tr-TR")) + " ₺", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#16A34A")), 1);
                AddStat("KAYIT SAYISI", $"{hareketler.Count} İŞLEM", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), 2);

                statBox.Child = statGrid;
                pnlOnizlemeIcerik.Children.Add(statBox);
            }

            // 5. IBAN BİLGİSİ
            if (chkIbanGoster.IsChecked == true && !string.IsNullOrWhiteSpace(txtIbanMetni.Text))
            {
                Border ibanBox = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EFF6FF")),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DBEAFE")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                StackPanel sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = "HAVALE / EFT BANKA HESAP BİLGİLERİ:", FontSize = 9.5, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E40AF")) });
                sp.Children.Add(new TextBlock { Text = txtIbanMetni.Text, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E3A8A")), Margin = new Thickness(0, 2, 0, 0) });
                ibanBox.Child = sp;
                pnlOnizlemeIcerik.Children.Add(ibanBox);
            }

            // 6. ALT NOT
            if (chkOzelNotGoster.IsChecked == true && !string.IsNullOrWhiteSpace(txtOzelNot.Text))
            {
                TextBlock notTb = new TextBlock
                {
                    Text = "NOT: " + txtOzelNot.Text,
                    FontSize = 9.5,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")),
                    FontStyle = FontStyles.Italic,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 14)
                };
                pnlOnizlemeIcerik.Children.Add(notTb);
            }

            // 7. İMZA ALANI
            if (chkImzaAlani.IsChecked == true)
            {
                Grid signGrid = new Grid { Margin = new Thickness(0, 8, 0, 10) };
                signGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                signGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
                signGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                StackPanel leftSign = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                leftSign.Children.Add(new Border { BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")), BorderThickness = new Thickness(0, 1, 0, 0), Width = 180, Margin = new Thickness(0, 0, 0, 4) });
                leftSign.Children.Add(new TextBlock { Text = "Müşteri Yetkilisi (Kaşe / İmza)", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), HorizontalAlignment = HorizontalAlignment.Center });
                Grid.SetColumn(leftSign, 0);
                signGrid.Children.Add(leftSign);

                StackPanel rightSign = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                rightSign.Children.Add(new Border { BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")), BorderThickness = new Thickness(0, 1, 0, 0), Width = 180, Margin = new Thickness(0, 0, 0, 4) });
                rightSign.Children.Add(new TextBlock { Text = sirketKisa + " Finans / Muhasebe", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), HorizontalAlignment = HorizontalAlignment.Center });
                Grid.SetColumn(rightSign, 2);
                signGrid.Children.Add(rightSign);

                pnlOnizlemeIcerik.Children.Add(signGrid);
            }

            // 8. FOOTER
            pnlOnizlemeIcerik.Children.Add(new Border { Height = 1, Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0")), Margin = new Thickness(0, 6, 0, 4) });
            Grid footer = new Grid();
            footer.Children.Add(new TextBlock { Text = $"Bu ekstre {sirketKisa} Sistemi üzerinden üretilmiştir.", FontSize = 8.5, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")), HorizontalAlignment = HorizontalAlignment.Left });
            footer.Children.Add(new TextBlock { Text = "Resmi Müşteri Nüshasıdır", FontSize = 8.5, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")), HorizontalAlignment = HorizontalAlignment.Right });
            pnlOnizlemeIcerik.Children.Add(footer);
        }

        private void RenderTermalFis(List<CariHareketDto> hareketler)
        {
            bdrKagit.Width = 320;
            pnlOnizlemeIcerik.Width = 272;
            txtOnizlemeModu.Text = "80mm Termal Slip Fiş";
            txtOnizlemeModu.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026"));

            string sirketKisa = !string.IsNullOrWhiteSpace(txtSirketBasligi?.Text) ? txtSirketBasligi.Text.Trim().ToUpper() : "TEKNİK SERVİS";
            string iletisim = !string.IsNullOrWhiteSpace(txtIletisim?.Text) ? txtIletisim.Text.Trim() : "";

            // 1. TERMAL BAŞLIK
            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = sirketKisa, FontSize = 15, FontWeight = FontWeights.Black, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center });
            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "CARİ HESAP EKSTRE FİŞİ", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 1, 0, 4) });
            if (!string.IsNullOrWhiteSpace(iletisim))
            {
                pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = iletisim, FontSize = 9, Foreground = Brushes.DimGray, HorizontalAlignment = HorizontalAlignment.Center });
            }

            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "--------------------------------------------------", FontSize = 8, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 2) });

            // 2. MÜŞTERİ & TARİH
            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "MÜŞTERİ: " + _musteriAdi, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap });
            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "TARİH  : " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"), FontSize = 9.5, Foreground = Brushes.Black });
            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "FİŞ NO : EKS-" + _cariId.ToString("D5"), FontSize = 9.5, Foreground = Brushes.Black });

            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "--------------------------------------------------", FontSize = 8, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 4) });

            // 3. TERMAL HAREKETLER LİSTESİ
            decimal topBorc = 0;
            decimal topTahsilat = 0;

            foreach (var h in hareketler.Take(15)) // Termal fişte makul sayıda işlem göster
            {
                bool isOdendi = (h.IslemTipi ?? "").IndexOf("Ödendi", StringComparison.OrdinalIgnoreCase) >= 0 || (h.IslemTipi ?? "").IndexOf("Odendi", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isTahsilat = (h.IslemTipi ?? "").IndexOf("Tahsilat", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isBorc = !isOdendi && !isTahsilat && (h.IslemTipi ?? "").IndexOf("Borç", StringComparison.OrdinalIgnoreCase) >= 0;

                if (isBorc) topBorc += h.Tutar; 
                else if (isTahsilat) topTahsilat += h.Tutar;

                Grid itemGrid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });

                TextBlock t1 = new TextBlock { Text = h.IslemTarihi.ToString("dd.MM.yy"), FontSize = 8.5, Foreground = Brushes.Black, VerticalAlignment = VerticalAlignment.Center };
                TextBlock t2 = new TextBlock { Text = Helpers.LocalizationService.T(h.IslemTipi ?? "") + " " + (h.Aciklama ?? ""), FontSize = 8.5, Foreground = Brushes.Black, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 2, 0) };
                TextBlock t3 = new TextBlock { Text = h.Tutar.ToString("N2", new CultureInfo("tr-TR")) + " ₺", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

                Grid.SetColumn(t1, 0); itemGrid.Children.Add(t1);
                Grid.SetColumn(t2, 1); itemGrid.Children.Add(t2);
                Grid.SetColumn(t3, 2); itemGrid.Children.Add(t3);

                pnlOnizlemeIcerik.Children.Add(itemGrid);
            }

            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "==================================", FontSize = 9, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 4) });

            // 4. BAKİYE ÖZETİ
            if (chkBakiyeOzet.IsChecked == true)
            {
                Grid totGrid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                totGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                totGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBlock lblTot = new TextBlock { Text = "GÜNCEL BAKİYE:", FontSize = 12, FontWeight = FontWeights.Black, Foreground = Brushes.Black };
                TextBlock valTot = new TextBlock { Text = _guncelBakiye.ToString("N2", new CultureInfo("tr-TR")) + " ₺", FontSize = 13, FontWeight = FontWeights.Black, Foreground = Brushes.Black };

                Grid.SetColumn(lblTot, 0); totGrid.Children.Add(lblTot);
                Grid.SetColumn(valTot, 1); totGrid.Children.Add(valTot);
                pnlOnizlemeIcerik.Children.Add(totGrid);

                pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = _durum, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brushes.DimGray, HorizontalAlignment = HorizontalAlignment.Right });
            }

            // 5. IBAN & NOT
            if (chkIbanGoster.IsChecked == true && !string.IsNullOrWhiteSpace(txtIbanMetni.Text))
            {
                pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "--------------------------------------------------", FontSize = 8, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center });
                pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "IBAN: " + txtIbanMetni.Text, FontSize = 8.5, Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap });
            }

            if (chkOzelNotGoster.IsChecked == true && !string.IsNullOrWhiteSpace(txtOzelNot.Text))
            {
                pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = txtOzelNot.Text, FontSize = 8.5, Foreground = Brushes.Black, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
            }

            // 6. DİSCLAIMER / BARKOD SİMÜLASYONU
            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "--------------------------------------------------", FontSize = 8, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center });

            // Barcode
            StackPanel barPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Height = 18, Margin = new Thickness(0, 4, 0, 2) };
            for (int i = 0; i < 24; i++)
            {
                double w = (i % 3 == 0) ? 2.5 : ((i % 2 == 0) ? 1.2 : 0.8);
                barPanel.Children.Add(new Rectangle { Width = w, Fill = Brushes.Black, Margin = new Thickness(0, 0, 1.2, 0) });
            }
            pnlOnizlemeIcerik.Children.Add(barPanel);

            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = $"* EKS-{_cariId:D5} *", FontSize = 8.5, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center });
            pnlOnizlemeIcerik.Children.Add(new TextBlock { Text = "Mali Değeri Yoktur - Bilgi Fişidir", FontSize = 8, FontStyle = FontStyles.Italic, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
        }

        private void btnYazdir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string docTitle = rbA4Ekstre.IsChecked == true ? $"{_belgeBasligi} - {_musteriAdi}" : $"Hesap Fişi - {_musteriAdi}";
                WpfPrintService.ShowPrintPreview(bdrKagit, docTitle, $"{_belgeBasligi.ToUpper()} BASKI VE YAZDIRMA ÖNİZLEMESİ");
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma hatası: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnPdfGonder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string rawTel = txtMusteriTelefon?.Text?.Trim() ?? _telefon ?? "";
                if (string.IsNullOrWhiteSpace(rawTel) || rawTel == "-")
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Müşteriye ait geçerli bir telefon numarası bulunamadı!\nLütfen sol paneldeki 'Müşteri Telefon / WhatsApp' kutusuna geçerli bir numara giriniz.", "Telefon Numarası Eksik", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtMusteriTelefon?.Focus();
                    return;
                }

                string unvan = (_musteriAdi ?? "").Replace(" - Cari Hesabı", "").Trim();
                if (string.IsNullOrWhiteSpace(unvan)) unvan = "Musteri";

                // 1. Ekranda görüntülenen belgeyi (bdrKagit) yüksek kaliteli PDF olarak üret
                string pdfPath = null;
                try
                {
                    if (bdrKagit != null)
                    {
                        pdfPath = PdfExportService.GeneratePdfFromVisual(bdrKagit, $"Ekstre_{unvan}");
                    }
                }
                catch (Exception exVisual)
                {
                    System.Diagnostics.Debug.WriteLine("Görselden PDF üretilemedi, vektörel deneniyor: " + exVisual.Message);
                }

                // Fallback: Görselden üretilemezse vektörel kurumsal PDF üret
                if (string.IsNullOrEmpty(pdfPath) || !System.IO.File.Exists(pdfPath))
                {
                    var hareketler = FiltrelenmisHareketleriAl().OrderBy(x => x.IslemTarihi).ToList();
                    string sirketKisa = txtSirketBasligi?.Text?.Trim() ?? "";
                    string iletisim = txtIletisim?.Text?.Trim() ?? "";
                    string iban = chkIbanGoster.IsChecked == true ? (txtIbanMetni?.Text ?? "") : "";
                    string ozelNot = chkOzelNotGoster.IsChecked == true ? (txtOzelNot?.Text ?? "") : "";

                    pdfPath = PdfExportService.GenerateCariEkstrePdf(
                        unvan,
                        _guncelBakiye,
                        _durum,
                        hareketler,
                        _belgeBasligi,
                        sirketKisa,
                        iletisim,
                        iban,
                        ozelNot,
                        _cariId
                    );
                }

                // 2. WhatsApp'ı kesinlikle HİÇBİR MESAJ YAZMADAN aç ve PDF dosyasını panoya kopyala
                string err;
                bool ok = PdfExportService.SendPdfViaWhatsApp(rawTel, pdfPath, out err);
                if (!ok)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp açılamadı: " + err, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 3. Kullanıcıya net bilgilendirme sun
                string dosyaAdi = System.IO.Path.GetFileName(pdfPath);
                string bildirim = "📄 PDF BELGESİ HAZIRLANDI!\n\n" +
                                  $"Dosya Adı: {dosyaAdi}\n\n" +
                                  "🟢 WhatsApp açıldı ve PDF belgesi panoya kopyalandı.\n" +
                                  "📋 WhatsApp sohbet penceresinde 'Ctrl + V' (Yapıştır) yaparak PDF belgesini tek tıkla gönderebilirsiniz.\n" +
                                  "(WhatsApp metin kutusuna hiçbir mesaj yazılmamıştır, sadece belge gönderilir.)\n\n" +
                                  "PDF belgesini şimdi açmak ister misiniz?";

                var res = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(bildirim, "PDF Belgesi Gönderilmeye Hazır", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    PdfExportService.OpenPdf(pdfPath);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("PDF ekstresi gönderilirken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
