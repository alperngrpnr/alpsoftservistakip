using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Documents;
using System.Windows.Media;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using alpsoftservistakip.ViewModels;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace alpsoftservistakip
{
    public partial class PageVeresiyeDefteri : Page
    {
        private List<DebtLedgerItemDto> _tumKayitlar = new List<DebtLedgerItemDto>();

        public PageVeresiyeDefteri()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await VerileriYukleAsync();
        }

        public async Task VerileriYukleAsync()
        {
            try
            {
                (Window.GetWindow(this) as Window3)?.SetLoading(true, "⏳ Veresiye defteri yükleniyor...", "Açık borç ve tahsilat kayıtları getiriliyor...");
                bool sadeceBorclular = chkSadeceBorclular.IsChecked == true;
                string arama = txtArama.Text.Trim();

                // Borç defteri ve KPI özetini paralel çek
                var listeTask = VeresiyeService.GetDebtLedgerAsync(sadeceBorclular, arama);
                var ozetTask = VeresiyeService.GetOzetAsync();
                await Task.WhenAll(listeTask, ozetTask);

                _tumKayitlar = await listeTask;
                dgVeresiye.ItemsSource = _tumKayitlar;
                txtKayitSayisi.Text = $"{_tumKayitlar.Count} Kayıt Listelendi";

                var ozet = await ozetTask;
                txtKpiToplamBorc.Text = ozet.ToplamAcikBorc.ToString("N2") + " ₺";
                txtKpiBorcluSayisi.Text = ozet.ToplamBorcluSayisi + " Kişi";
                txtKpiBuAyTahsilat.Text = ozet.BuAyTahsilat.ToString("N2") + " ₺";
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Veresiye defteri yüklenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                (Window.GetWindow(this) as Window3)?.SetLoading(false);
            }
        }

        private async void btnYenile_Click(object sender, RoutedEventArgs e)
        {
            await VerileriYukleAsync();
        }

        private async void FilterDegisti(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) await VerileriYukleAsync();
        }

        private async void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) await VerileriYukleAsync();
        }

        private void btnRowOdemeAl_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is DebtLedgerItemDto item)
            {
                OdemeAlPenceresiAc(item);
            }
        }

        private async void btnRowWhatsApp_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is DebtLedgerItemDto item)
            {
                await WhatsAppHatirlatmaGonderAsync(item);
            }
        }

        private void btnSeciliOdemeAl_Click(object sender, RoutedEventArgs e)
        {
            if (dgVeresiye.SelectedItem is DebtLedgerItemDto item)
            {
                OdemeAlPenceresiAc(item);
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen ödeme almak veya borcunu kapatmak istediğiniz veresiye kaydını tablodan seçiniz!", "Seçim Yapılmadı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void btnSeciliWhatsAppHatirlat_Click(object sender, RoutedEventArgs e)
        {
            if (dgVeresiye.SelectedItem is DebtLedgerItemDto item)
            {
                await WhatsAppHatirlatmaGonderAsync(item);
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen WhatsApp hatırlatması göndermek istediğiniz veresiye kaydını tablodan seçiniz!", "Seçim Yapılmadı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void btnSeciliWhatsAppEkstre_Click(object sender, RoutedEventArgs e)
        {
            if (dgVeresiye.SelectedItem is DebtLedgerItemDto item)
            {
                await WhatsAppEkstreGonderAsync(item);
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen hesap ekstresi göndermek istediğiniz müşteriyi tablodan seçiniz!", "Seçim Yapılmadı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnSeciliEkstreYazdir_Click(object sender, RoutedEventArgs e)
        {
            if (dgVeresiye.SelectedItem is DebtLedgerItemDto item)
            {
                EkstreYazdir(item);
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen ekstre yazdırmak istediğiniz müşteriyi tablodan seçiniz!", "Seçim Yapılmadı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task WhatsAppHatirlatmaGonderAsync(DebtLedgerItemDto item)
        {
            if (item == null) return;

            if (item.IsPaid)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu borç zaten tamamen ödenmiştir. Hatırlatma gönderilmesine gerek yoktur.", "Borç Kapalı", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(item.Phone))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Seçili müşteriye ait telefon numarası bulunamadı!", "Telefon Eksik", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var waRes = await NotificationService.SendVeresiyeHatirlatmaWhatsAppAsync(
                item.Phone,
                item.CustomerName,
                item.RemainingBalance,
                item.DueDate,
                item.Description
            );

            if (!waRes.Success)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp mesajı gönderilemedi: " + waRes.ErrorMessage, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (waRes.SentViaServer)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Hatırlatma mesajı şirket WhatsApp hattınız üzerinden {item.CustomerName} kişisine gönderildi.", "WhatsApp Gönderildi", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async Task WhatsAppEkstreGonderAsync(DebtLedgerItemDto item)
        {
            if (item == null) return;

            if (string.IsNullOrWhiteSpace(item.Phone))
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Seçili müşteriye ait telefon numarası bulunamadı!", "Telefon Eksik", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Müşterinin tüm kayıtlarını topla
                var musteriKayitlari = _tumKayitlar != null 
                    ? _tumKayitlar.FindAll(x => (item.CustomerID > 0 && x.CustomerID == item.CustomerID) || (!string.IsNullOrWhiteSpace(x.CustomerName) && x.CustomerName == item.CustomerName))
                    : new List<DebtLedgerItemDto> { item };

                var hareketler = new List<CariHareketDto>();
                decimal topBorc = 0;
                decimal topTahsilat = 0;

                foreach (var k in musteriKayitlari.OrderBy(x => x.TransactionDate))
                {
                    string aciklama = !string.IsNullOrWhiteSpace(k.Description) 
                        ? k.Description.Trim() 
                        : (k.RefTag == "SERVIS" ? "Teknik Servis Onarım Bedeli" : "Veresiye Borcu");

                    if (k.DueDate.HasValue)
                    {
                        aciklama += $" (Vade: {k.DueDate.Value:dd.MM.yyyy})";
                    }

                    hareketler.Add(new CariHareketDto
                    {
                        HareketID = k.DebtID,
                        IslemTarihi = k.TransactionDate,
                        IslemTipi = "Veresiye Borcu",
                        Aciklama = aciklama,
                        IslemYapan = "Veresiye Sistemi",
                        Tutar = k.TotalAmount
                    });
                    topBorc += k.TotalAmount;

                    if (k.PaidAmount > 0)
                    {
                        DateTime payDate = k.LastPaymentDate ?? k.TransactionDate;
                        hareketler.Add(new CariHareketDto
                        {
                            HareketID = k.DebtID,
                            IslemTarihi = payDate,
                            IslemTipi = "Tahsilat",
                            Aciklama = $"Tahsilat / Ödeme ({(!string.IsNullOrWhiteSpace(k.Description) ? k.Description.Trim() : "Veresiye Borcu")})",
                            IslemYapan = "Kasa / Tahsilat",
                            Tutar = k.PaidAmount
                        });
                        topTahsilat += k.PaidAmount;
                    }
                }

                decimal kalanBakiye = topBorc - topTahsilat;
                string durum = kalanBakiye > 0 
                    ? "BORÇLU (Açık Hesap)" 
                    : (kalanBakiye < 0 ? "ALACAKLI" : "HESAP KAPALI (Ödendi)");

                string sirketKisa = NotificationService.GetGecerliFirmaAdi();
                string iletisim = NotificationService.GetGecerliFirmaTelefon();

                // 1. Resmi A4 Kurumsal PDF Belgesi Üret
                string pdfPath = PdfExportService.GenerateCariEkstrePdf(
                    item.CustomerName,
                    kalanBakiye,
                    durum,
                    hareketler,
                    belgeBasligi: "HESAP & VERESİYE EKSTRESİ",
                    sirketAdi: sirketKisa,
                    sirketTelefon: iletisim,
                    cariId: item.CustomerID > 0 ? item.CustomerID : item.DebtID
                );

                // 2. Önce sunucu WhatsApp köprüsü (bağlıysa direkt PDF gönderir), değilse yerel WhatsApp + pano
                var waRes = await NotificationService.SendWhatsAppMediaSmartAsync(item.Phone, pdfPath, $"Sayın {item.CustomerName}, hesap ekstreniz ektedir.");
                if (!waRes.Success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp gönderilemedi: " + waRes.ErrorMessage, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 3. Kullanıcıya net bilgilendirme sun
                string dosyaAdi = System.IO.Path.GetFileName(pdfPath);
                string bildirim = waRes.SentViaServer
                    ? "✅ VERESİYE & HESAP EKSTRESİ WHATSAPP İLE GÖNDERİLDİ!\n\n" +
                      $"Dosya Adı: {dosyaAdi}\n\n" +
                      "Şirket WhatsApp hattınız üzerinden PDF belgesi doğrudan müşteriye iletildi.\n\n" +
                      "PDF belgesini şimdi görüntülemek ister misiniz?"
                    : "📄 PDF EKSTRESİ BELGE OLARAK HAZIRLANDI!\n\n" +
                      $"Dosya Adı: {dosyaAdi}\n\n" +
                      "🟢 WhatsApp açıldı ve PDF belgesi panoya kopyalandı.\n" +
                      "📋 WhatsApp sohbet penceresinde 'Ctrl + V' (Yapıştır) yaparak PDF belgesini tek tıkla gönderebilirsiniz.\n" +
                      "(WhatsApp metin kutusuna hiçbir mesaj yazılmamıştır, sadece belge gönderilir.)\n\n" +
                      "PDF belgesini şimdi açmak ister misiniz?";

                var res = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(bildirim, "PDF Belgesi", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (res == MessageBoxResult.Yes)
                {
                    PdfExportService.OpenPdf(pdfPath);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("WhatsApp ekstresi gönderilirken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EkstreYazdir(DebtLedgerItemDto item)
        {
            if (item == null) return;

            try
            {
                var musteriKayitlari = _tumKayitlar != null 
                    ? _tumKayitlar.FindAll(x => (item.CustomerID > 0 && x.CustomerID == item.CustomerID) || (!string.IsNullOrWhiteSpace(x.CustomerName) && x.CustomerName == item.CustomerName))
                    : new List<DebtLedgerItemDto> { item };

                var hareketler = new List<CariHareketDto>();
                decimal topBorc = 0;
                decimal topTahsilat = 0;

                foreach (var k in musteriKayitlari.OrderBy(x => x.TransactionDate))
                {
                    string aciklama = !string.IsNullOrWhiteSpace(k.Description) 
                        ? k.Description.Trim() 
                        : (k.RefTag == "SERVIS" ? "Teknik Servis Onarım Bedeli" : "Veresiye Borcu");

                    if (k.DueDate.HasValue)
                    {
                        aciklama += $" (Vade: {k.DueDate.Value:dd.MM.yyyy})";
                    }

                    // 1. Veresiye Borç Kaydı
                    hareketler.Add(new CariHareketDto
                    {
                        HareketID = k.DebtID,
                        IslemTarihi = k.TransactionDate,
                        IslemTipi = "Veresiye Borcu",
                        Aciklama = aciklama,
                        IslemYapan = "Veresiye Sistemi",
                        Tutar = k.TotalAmount
                    });
                    topBorc += k.TotalAmount;

                    // 2. Tahsilat / Ödeme varsa ekle
                    if (k.PaidAmount > 0)
                    {
                        DateTime payDate = k.LastPaymentDate ?? k.TransactionDate;
                        hareketler.Add(new CariHareketDto
                        {
                            HareketID = k.DebtID,
                            IslemTarihi = payDate,
                            IslemTipi = "Tahsilat",
                            Aciklama = $"Tahsilat / Ödeme ({(!string.IsNullOrWhiteSpace(k.Description) ? k.Description.Trim() : "Veresiye Borcu")})",
                            IslemYapan = "Kasa / Tahsilat",
                            Tutar = k.PaidAmount
                        });
                        topTahsilat += k.PaidAmount;
                    }
                }

                decimal kalanBakiye = topBorc - topTahsilat;
                string durum = kalanBakiye > 0 
                    ? "BORÇLU (Açık Hesap)" 
                    : (kalanBakiye < 0 ? "ALACAKLI" : "HESAP KAPALI (Ödendi)");

                var ayarWindow = new CariFisAyarWindow(
                    item.CustomerID > 0 ? item.CustomerID : item.DebtID,
                    item.CustomerName,
                    kalanBakiye,
                    durum,
                    hareketler,
                    belgeBasligi: "HESAP & VERESİYE EKSTRESİ",
                    pencereBaslik: "Hesap & Veresiye Ekstre Ayarları",
                    belgeAltKategori: "VERESİYE EKSTRESİ VE MUTABAKAT",
                    telefon: item.Phone ?? ""
                );
                ayarWindow.Owner = Window.GetWindow(this);
                ayarWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Ekstre önizleme penceresi açılırken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private System.Windows.Documents.FlowDocument VeresiyeEkstreBelgesiOlustur(DebtLedgerItemDto musteri, List<DebtLedgerItemDto> kayitlar, double printableWidth)
        {
            var doc = new System.Windows.Documents.FlowDocument
            {
                PageWidth = 793,
                PageHeight = 1122,
                ColumnWidth = 793,
                PagePadding = new Thickness(36, 32, 36, 32),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11,
                Background = Brushes.White,
                Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)) // Slate-800
            };

            string firmaAdi = NotificationService.GetGecerliFirmaAdi();
            string firmaTel = NotificationService.GetGecerliFirmaTelefon();
            var aktif = Class1.AktifKullanici;

            string sirketAdres = aktif?.SirketAdres ?? "";
            string vergiDairesi = aktif?.VergiDairesi ?? "";
            string vergiNo = aktif?.VergiNo ?? "";
            string email = aktif?.Email ?? "";

            // 1. ÜST ANTET & KURUMSAL BAŞLIK TABLOSU
            var headerTable = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 15) };
            headerTable.Columns.Add(new TableColumn { Width = new GridLength(450) });
            headerTable.Columns.Add(new TableColumn { Width = new GridLength(270) });

            var hGroup = new TableRowGroup();
            var hRow = new TableRow();

            // Sol: Firma Bilgileri
            var solPara = new Paragraph { Margin = new Thickness(0) };
            
            var brandPill = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 8, 4),
                Child = new TextBlock
                {
                    Text = firmaAdi.ToUpper(),
                    FontSize = 11,
                    FontWeight = FontWeights.Black,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026"))
                }
            };
            solPara.Inlines.Add(new InlineUIContainer(brandPill));
            solPara.Inlines.Add(new Run("VERESİYE EKSTRESİ VE MUTABAKAT") { FontSize = 10, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155")) });
            solPara.Inlines.Add(new LineBreak());
            solPara.Inlines.Add(new Run("HESAP & VERESİYE EKSTRESİ") { FontSize = 20, FontWeight = FontWeights.Black, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")) });
            solPara.Inlines.Add(new LineBreak());

            if (!string.IsNullOrWhiteSpace(firmaTel))
            {
                solPara.Inlines.Add(new Run("Tel: ") { FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)) });
                solPara.Inlines.Add(new Run(NotificationService.FormatDisplayPhone(firmaTel)) { Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)) });
                if (!string.IsNullOrWhiteSpace(email))
                {
                    solPara.Inlines.Add(new Run("  •  E-Posta: ") { FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)) });
                    solPara.Inlines.Add(new Run(email) { Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)) });
                }
                solPara.Inlines.Add(new LineBreak());
            }

            if (!string.IsNullOrWhiteSpace(sirketAdres))
            {
                solPara.Inlines.Add(new Run(sirketAdres) { FontSize = 9, Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)) });
                solPara.Inlines.Add(new LineBreak());
            }

            if (!string.IsNullOrWhiteSpace(vergiDairesi) || !string.IsNullOrWhiteSpace(vergiNo))
            {
                string vd = !string.IsNullOrWhiteSpace(vergiDairesi) ? $"V.D.: {vergiDairesi} " : "";
                string vn = !string.IsNullOrWhiteSpace(vergiNo) ? $"V.No: {vergiNo}" : "";
                solPara.Inlines.Add(new Run($"{vd}{vn}") { FontSize = 9, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) });
            }

            var solCell = new TableCell(solPara) { Padding = new Thickness(0, 0, 10, 0) };
            hRow.Cells.Add(solCell);

            // Sağ: Doküman Başlık Rozeti
            var sagPara = new Paragraph { Margin = new Thickness(0), TextAlignment = TextAlignment.Right };
            var rightBadge = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 8, 12, 8)
            };
            var rightStack = new StackPanel();
            rightStack.Children.Add(new TextBlock { Text = $"EKSTRE NO: EKS-{musteri.CustomerID:D5}", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")), HorizontalAlignment = HorizontalAlignment.Right });
            rightStack.Children.Add(new TextBlock { Text = $"TARİH: {DateTime.Now:dd.MM.yyyy HH:mm}", FontSize = 10, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) });
            rightBadge.Child = rightStack;
            sagPara.Inlines.Add(new InlineUIContainer(rightBadge));

            var sagCell = new TableCell(sagPara) { Padding = new Thickness(0) };
            hRow.Cells.Add(sagCell);

            hGroup.Rows.Add(hRow);
            headerTable.RowGroups.Add(hGroup);
            doc.Blocks.Add(headerTable);

            // Koyu Kurumsal Ayırıcı Çizgi
            var sepPara = new Paragraph(new InlineUIContainer(new Border
            {
                Height = 1.5,
                Width = 720,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"))
            }))
            {
                Margin = new Thickness(0, 0, 0, 14)
            };
            doc.Blocks.Add(sepPara);

            // 2. MÜŞTERİ BİLGİLERİ & FİNANSAL ÖZET BÖLÜMÜ (2 Kolon)
            decimal topBorc = 0, topOdenen = 0, topKalan = 0;
            foreach (var k in kayitlar)
            {
                topBorc += k.TotalAmount;
                topOdenen += k.PaidAmount;
                topKalan += k.RemainingBalance;
            }

            var cardTable = new Table { CellSpacing = 8, Margin = new Thickness(0, 0, 0, 16) };
            cardTable.Columns.Add(new TableColumn { Width = new GridLength(380) });
            cardTable.Columns.Add(new TableColumn { Width = new GridLength(330) });

            var cGroup = new TableRowGroup();
            var cRow = new TableRow();

            // Sol Kutu: Müşteri Kartı
            var mContainer = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var mStack = new StackPanel();
            mStack.Children.Add(new TextBlock
            {
                Text = "MÜŞTERİ / CARİ UNVANI",
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")),
                Margin = new Thickness(0, 0, 0, 4)
            });
            mStack.Children.Add(new TextBlock
            {
                Text = musteri.CustomerName ?? "Tanımsız Müşteri",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"))
            });
            mStack.Children.Add(new TextBlock
            {
                Text = "Telefon: " + (!string.IsNullOrWhiteSpace(musteri.Phone) ? NotificationService.FormatDisplayPhone(musteri.Phone) : "Girilmemiş"),
                FontSize = 10,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B")),
                Margin = new Thickness(0, 2, 0, 0)
            });
            mStack.Children.Add(new TextBlock
            {
                Text = $"Hesap Kodu: #{musteri.CustomerID}",
                FontSize = 9,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                Margin = new Thickness(0, 2, 0, 0)
            });
            mContainer.Child = mStack;
            cRow.Cells.Add(new TableCell(new BlockUIContainer(mContainer)));

            // Sağ Kutu: Finansal Özet Kartı (Amber Bakiye Kartı)
            var fContainer = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDE68A")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var fStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            fStack.Children.Add(new TextBlock
            {
                Text = "GÜNCEL HESAP BAKİYESİ",
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#92400E")),
                HorizontalAlignment = HorizontalAlignment.Right
            });
            fStack.Children.Add(new TextBlock
            {
                Text = $"{topKalan:N2} ₺",
                FontSize = 18,
                FontWeight = FontWeights.Black,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#78350F")),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 2, 0, 0)
            });
            fStack.Children.Add(new TextBlock
            {
                Text = topKalan > 0 ? "BORÇLU (Açık Veresiye)" : (topKalan < 0 ? "ALACAKLI" : "HESAP KAPALI"),
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309")),
                HorizontalAlignment = HorizontalAlignment.Right
            });

            fContainer.Child = fStack;
            cRow.Cells.Add(new TableCell(new BlockUIContainer(fContainer)));

            cGroup.Rows.Add(cRow);
            cardTable.RowGroups.Add(cGroup);
            doc.Blocks.Add(cardTable);

            // 3. İŞLEM HAREKETLERİ TABLOSU
            var tSectionTitle = new Paragraph(new Run("HESAP HAREKETLERİ VE DETAY LİSTESİ") { FontWeight = FontWeights.Bold, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(30, 41, 59)) })
            {
                Margin = new Thickness(0, 4, 0, 6)
            };
            doc.Blocks.Add(tSectionTitle);

            var table = new Table
            {
                CellSpacing = 0,
                BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 14)
            };

            table.Columns.Add(new TableColumn { Width = new GridLength(75) });  // Tarih
            table.Columns.Add(new TableColumn { Width = new GridLength(205) }); // Açıklama
            table.Columns.Add(new TableColumn { Width = new GridLength(80) });  // Vade
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });  // Toplam
            table.Columns.Add(new TableColumn { Width = new GridLength(85) });  // Ödenen
            table.Columns.Add(new TableColumn { Width = new GridLength(95) });  // Kalan
            table.Columns.Add(new TableColumn { Width = new GridLength(90) });  // Durum

            var tGroup = new TableRowGroup();

            // Başlık Satırı
            var headerRow = new TableRow
            {
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)) // Slate-900 Koyu Lacivert
            };

            string[] colTitles = { "Tarih", "İşlem Açıklaması", "Vade Tarihi", "Toplam (TL)", "Ödenen (TL)", "Kalan (TL)", "Durum" };
            TextAlignment[] colAligns = { TextAlignment.Center, TextAlignment.Left, TextAlignment.Center, TextAlignment.Right, TextAlignment.Right, TextAlignment.Right, TextAlignment.Center };

            for (int i = 0; i < colTitles.Length; i++)
            {
                var hCell = new TableCell(new Paragraph(new Run(colTitles[i])
                {
                    FontWeight = FontWeights.Bold,
                    FontSize = 9.5,
                    Foreground = Brushes.White
                })
                {
                    TextAlignment = colAligns[i],
                    Margin = new Thickness(0)
                })
                {
                    Padding = new Thickness(6, 8, 6, 8)
                };
                headerRow.Cells.Add(hCell);
            }
            tGroup.Rows.Add(headerRow);

            // Veri Satırları (Zebra Striping)
            int rowIdx = 0;
            DateTime bugun = DateTime.Today;

            foreach (var k in kayitlar)
            {
                var row = new TableRow
                {
                    Background = rowIdx % 2 == 0 ? Brushes.White : new SolidColorBrush(Color.FromRgb(248, 250, 252))
                };

                // Durum Metni ve Rengi
                string durumMetni;
                Brush durumRenk;
                bool isVadesiGecti = false;

                if (k.IsPaid || k.RemainingBalance <= 0)
                {
                    durumMetni = "ÖDENDİ";
                    durumRenk = new SolidColorBrush(Color.FromRgb(22, 163, 74)); // Yeşil
                }
                else if (k.DueDate.HasValue && k.DueDate.Value.Date < bugun)
                {
                    durumMetni = "VADESİ GEÇTİ";
                    durumRenk = new SolidColorBrush(Color.FromRgb(220, 38, 38)); // Kırmızı
                    isVadesiGecti = true;
                }
                else
                {
                    durumMetni = "AÇIK HESAP";
                    durumRenk = new SolidColorBrush(Color.FromRgb(37, 99, 235)); // Mavi
                }

                // 1. Tarih
                row.Cells.Add(CreateDataCell(k.TransactionDate.ToString("dd.MM.yyyy"), TextAlignment.Center, false, null));

                // 2. Açıklama
                string aciklama = !string.IsNullOrWhiteSpace(k.Description) 
                    ? k.Description.Trim() 
                    : (k.RefTag == "SERVIS" ? "Teknik Servis Onarım Bedeli" : "Veresiye Satış");
                row.Cells.Add(CreateDataCell(aciklama, TextAlignment.Left, false, null));

                // 3. Vade
                string vadeStr = k.DueDate.HasValue ? k.DueDate.Value.ToString("dd.MM.yyyy") : "-";
                row.Cells.Add(CreateDataCell(vadeStr, TextAlignment.Center, isVadesiGecti, isVadesiGecti ? Brushes.Red : null));

                // 4. Toplam
                row.Cells.Add(CreateDataCell(k.TotalAmount.ToString("N2") + " ₺", TextAlignment.Right, false, null));

                // 5. Ödenen
                row.Cells.Add(CreateDataCell(k.PaidAmount.ToString("N2") + " ₺", TextAlignment.Right, false, new SolidColorBrush(Color.FromRgb(22, 163, 74))));

                // 6. Kalan Borç
                Brush kalanBrush = k.RemainingBalance > 0 ? new SolidColorBrush(Color.FromRgb(185, 28, 28)) : new SolidColorBrush(Color.FromRgb(71, 85, 105));
                row.Cells.Add(CreateDataCell(k.RemainingBalance.ToString("N2") + " ₺", TextAlignment.Right, true, kalanBrush));

                // 7. Durum
                row.Cells.Add(CreateDataCell(durumMetni, TextAlignment.Center, true, durumRenk));

                tGroup.Rows.Add(row);
                rowIdx++;
            }

            table.RowGroups.Add(tGroup);
            doc.Blocks.Add(table);

            // 4. SAĞA YASLI DİP TOPLAM BLOK
            var totalTable = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 16) };
            totalTable.Columns.Add(new TableColumn { Width = new GridLength(440) });
            totalTable.Columns.Add(new TableColumn { Width = new GridLength(280) });

            var totalGroup = new TableRowGroup();
            var totalRow = new TableRow();

            // Sol: Banka / IBAN Bilgisi (Ayarlarda kayıtlıysa otomatik doldur)
            string gecerliIban = NotificationService.GetGecerliIban();
            if (!string.IsNullOrWhiteSpace(gecerliIban))
            {
                var ibanBox = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(12, 10, 12, 10),
                    Margin = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Top
                };
                var ibanStack = new StackPanel();
                ibanStack.Children.Add(new TextBlock
                {
                    Text = "BANKA & IBAN BİLGİLERİ",
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                    Margin = new Thickness(0, 0, 0, 4)
                });
                ibanStack.Children.Add(new TextBlock
                {
                    Text = gecerliIban,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                    TextWrapping = TextWrapping.Wrap
                });
                ibanStack.Children.Add(new TextBlock
                {
                    Text = $"Alıcı: {NotificationService.GetGecerliFirmaAdi()}",
                    FontSize = 10,
                    Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)),
                    Margin = new Thickness(0, 2, 0, 0)
                });
                ibanBox.Child = ibanStack;
                totalRow.Cells.Add(new TableCell(new BlockUIContainer(ibanBox)));
            }
            else
            {
                totalRow.Cells.Add(new TableCell(new Paragraph { Margin = new Thickness(0) }));
            }

            // Sağ Toplam Tablosu
            var sumContainer = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 10, 12, 10)
            };
            var sumStack = new StackPanel();

            sumStack.Children.Add(CreateSummaryLine("Toplam Kayıt Adedi:", $"{kayitlar.Count} Adet İşlem", false, Brushes.Black));
            sumStack.Children.Add(CreateSummaryLine("Genel Borç Toplamı:", $"{topBorc:N2} ₺", false, Brushes.Black));
            sumStack.Children.Add(CreateSummaryLine("Tahsil Edilen Tutar:", $"{topOdenen:N2} ₺", false, new SolidColorBrush(Color.FromRgb(22, 163, 74))));

            var divider = new Border { Height = 1, Background = new SolidColorBrush(Color.FromRgb(203, 213, 225)), Margin = new Thickness(0, 6, 0, 6) };
            sumStack.Children.Add(divider);

            sumStack.Children.Add(CreateSummaryLine("NET KALAN BORÇ:", $"{topKalan:N2} ₺", true, new SolidColorBrush(Color.FromRgb(185, 28, 28)), 13));

            sumContainer.Child = sumStack;
            totalRow.Cells.Add(new TableCell(new BlockUIContainer(sumContainer)));

            totalGroup.Rows.Add(totalRow);
            totalTable.RowGroups.Add(totalGroup);
            doc.Blocks.Add(totalTable);

            // 5. YASAL BİLGİLENDİRME & MUTABAKAT NOTU
            var legalPara = new Paragraph
            {
                Margin = new Thickness(0, 0, 0, 18),
                TextAlignment = TextAlignment.Center
            };
            legalPara.Inlines.Add(new Run("Bu hesap ekstresi sistem kayıtlarımıza istinaden bilgilendirme ve mutabakat amacıyla düzenlenmiştir. Bakiyede herhangi bir uyumsuzluk olduğunu düşünüyorsanız lütfen 7 iş günü içinde işletmemizle irtibata geçiniz.")
            {
                FontSize = 8.5,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontStyle = FontStyles.Italic
            });
            doc.Blocks.Add(legalPara);

            // 6. ÇİFTLİ İMZA VE KAŞE KUTULARI
            var signTable = new Table { CellSpacing = 16, Margin = new Thickness(0, 10, 0, 0) };
            signTable.Columns.Add(new TableColumn { Width = new GridLength(350) });
            signTable.Columns.Add(new TableColumn { Width = new GridLength(350) });

            var signGroup = new TableRowGroup();
            var signRow = new TableRow();

            signRow.Cells.Add(new TableCell(new BlockUIContainer(CreateSignatureBox("DÜZENLEYEN / FİRMA YETKİLİSİ", firmaAdi))));
            signRow.Cells.Add(new TableCell(new BlockUIContainer(CreateSignatureBox("TESLİM ALAN / CARİ HESAP SAHİBİ", musteri.CustomerName ?? ""))));

            signGroup.Rows.Add(signRow);
            signTable.RowGroups.Add(signGroup);
            doc.Blocks.Add(signTable);

            return doc;
        }

        private static TableCell CreateDataCell(string text, TextAlignment align, bool isBold, Brush color)
        {
            var p = new Paragraph(new Run(text)
            {
                FontWeight = isBold ? FontWeights.Bold : FontWeights.Normal,
                FontSize = 10,
                Foreground = color ?? new SolidColorBrush(Color.FromRgb(30, 41, 59))
            })
            {
                TextAlignment = align,
                Margin = new Thickness(0)
            };

            return new TableCell(p)
            {
                Padding = new Thickness(6, 6, 6, 6),
                BorderBrush = new SolidColorBrush(Color.FromRgb(241, 245, 249)),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };
        }

        private static Grid CreateSummaryLine(string title, string value, bool isBold, Brush valBrush, double fontSize = 10.5)
        {
            var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var t1 = new TextBlock
            {
                Text = title,
                FontSize = fontSize,
                FontWeight = isBold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105))
            };
            Grid.SetColumn(t1, 0);
            g.Children.Add(t1);

            var t2 = new TextBlock
            {
                Text = value,
                FontSize = fontSize,
                FontWeight = isBold ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = valBrush
            };
            Grid.SetColumn(t2, 1);
            g.Children.Add(t2);

            return g;
        }

        private static Border CreateSignatureBox(string title, string name)
        {
            var b = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 10, 12, 10),
                Height = 85
            };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)),
                TextAlignment = TextAlignment.Center
            });

            if (!string.IsNullOrWhiteSpace(name))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = name,
                    FontSize = 9,
                    Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }

            sp.Children.Add(new TextBlock
            {
                Text = "İmza / Kaşe",
                FontSize = 8.5,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontStyle = FontStyles.Italic,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 24, 0, 0)
            });

            b.Child = sp;
            return b;
        }

        private void dgVeresiye_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgVeresiye.SelectedItem is DebtLedgerItemDto item)
            {
                OdemeAlPenceresiAc(item);
            }
        }

        private void btnRowServisAc_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is DebtLedgerItemDto item)
            {
                ServisKaydiniAc(item);
            }
        }

        private void btnSeciliServisAc_Click(object sender, RoutedEventArgs e)
        {
            if (dgVeresiye.SelectedItem is DebtLedgerItemDto item)
            {
                ServisKaydiniAc(item);
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen servis kaydını açmak istediğiniz veresiye kaydını tablodan seçiniz!", "Seçim Yapılmadı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void ServisKaydiniAc(DebtLedgerItemDto item)
        {
            if (item == null) return;

            int kayitId = 0;

            // 1. RefTag veya Description içinden SRV- kontrolü
            string text = (item.RefTag ?? "") + " " + (item.Description ?? "");
            var m = Regex.Match(text, @"SRV-(\d+)", RegexOptions.IgnoreCase);
            if (!m.Success) m = Regex.Match(text, @"Ref:Servis#(\d+)", RegexOptions.IgnoreCase);
            if (!m.Success) m = Regex.Match(text, @"Servis\s*#?(\d+)", RegexOptions.IgnoreCase);
            if (!m.Success) m = Regex.Match(text, @"Servis\s*No:?\s*(\d+)", RegexOptions.IgnoreCase);
            if (!m.Success) m = Regex.Match(text, @"SRV\s*(\d+)", RegexOptions.IgnoreCase);

            if (m.Success && int.TryParse(m.Groups[1].Value, out int pId) && pId > 0)
            {
                kayitId = pId;
            }

            // 2. API üzerinden müşteri telefon ve ismiyle kayitlicihazlar'dan çöz
            if (kayitId <= 0)
            {
                try
                {
                    using (var client = ApiClientFactory.Create())
                    {
                        string url = $"{ApiConfig.Api}/Veresiye/servis-coz?phone={Uri.EscapeDataString((item.Phone ?? "").Trim())}&name={Uri.EscapeDataString((item.CustomerName ?? "").Trim())}";
                        var resp = await client.GetAsync(url);
                        if (resp.IsSuccessStatusCode)
                        {
                            dynamic obj = Newtonsoft.Json.JsonConvert.DeserializeObject(await resp.Content.ReadAsStringAsync());
                            if (obj?.kayitId != null) kayitId = (int)obj.kayitId;
                        }
                    }
                }
                catch { }
            }

            if (kayitId > 0)
            {
                Window3 mainWindow = Application.Current.Windows.OfType<Window3>().FirstOrDefault() ?? Window.GetWindow(this) as Window3;
                if (mainWindow != null)
                {
                    PageKayitOlustur detay = new PageKayitOlustur();
                    if (detay.DataContext is PageKayitOlusturViewModel vm)
                    {
                        vm.CarregarKayit(kayitId);
                    }
                    mainWindow.ShowOverlayPage(detay, isRoot: false);
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Servis #{kayitId} bulundu ancak ana pencere referansı alınamadı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"Bu veresiye kaydına ait bir servis kaydı bulunamadı.\n\nMüşteri: {item.CustomerName}\nTutar: {item.TotalAmount:N2} ₺\nAçıklama: {item.Description}\nReferans: {item.RefTag}",
                    "Servis Kaydı Bulunamadı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private async void OdemeAlPenceresiAc(DebtLedgerItemDto item)
        {
            if (item == null) return;

            if (item.IsPaid)
            {
                var cevap = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"Bu borç kaydı zaten tamamen ödenmiştir ({item.TotalAmount:N2} ₺).\n\nİlgili teknik servis kaydını açmak ister misiniz?",
                    "Borç Kapalı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (cevap == MessageBoxResult.Yes)
                {
                    ServisKaydiniAc(item);
                }
                return;
            }

            var win = new VeresiyeTahsilatWindow(item)
            {
                Owner = Window.GetWindow(this)
            };

            if (win.ShowDialog() == true)
            {
                await VerileriYukleAsync();
            }
        }
    }
}
