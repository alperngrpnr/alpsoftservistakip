using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using iTextSharp.text;
using iTextSharp.text.pdf;
using alpsoftservistakip.Models;

namespace alpsoftservistakip.Services
{
    public static class PdfExportService
    {
        public static string GetPdfOutputDir()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string dir = Path.Combine(docs, "AlpSoft", "Ekstreler");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return dir;
        }

        public static string MakeSafeFilename(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Belge";
            char[] invalids = Path.GetInvalidFileNameChars();
            string safe = new string(name.Select(c => invalids.Contains(c) ? '_' : c).ToArray());
            return safe.Trim().Replace(" ", "_");
        }

        /// <summary>
        /// Ekranda görüntülenen fiş veya ekstre görselini (bdrKagit) yüksek kaliteli,
        /// birebir aynı renk, font ve biçimlendirmeye sahip PDF belgesine dönüştürür.
        /// </summary>
        public static string GeneratePdfFromVisual(FrameworkElement visualElement, string documentName = "Cari_Ekstre")
        {
            if (visualElement == null)
                throw new ArgumentNullException(nameof(visualElement));

            double w = visualElement.ActualWidth > 0 ? visualElement.ActualWidth : visualElement.Width;
            double h = visualElement.ActualHeight > 0 ? visualElement.ActualHeight : visualElement.Height;
            if (w <= 0) w = 710;
            if (h <= 0) h = 900;

            // Retina 192 DPI ölçekleme (net ve keskin yazı kalitesi)
            double dpiScale = 2.0;
            int bmpW = (int)Math.Ceiling(w * dpiScale);
            int bmpH = (int)Math.Ceiling(h * dpiScale);

            RenderTargetBitmap rtb = new RenderTargetBitmap(bmpW, bmpH, 96 * dpiScale, 96 * dpiScale, PixelFormats.Pbgra32);
            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                VisualBrush vb = new VisualBrush(visualElement);
                dc.DrawRectangle(vb, null, new Rect(0, 0, w, h));
            }
            rtb.Render(dv);

            string safeName = MakeSafeFilename(documentName);
            string timeStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filePath = Path.Combine(GetPdfOutputDir(), $"{safeName}_{timeStamp}.pdf");

            // A4 oranında sayfalandırma kontrolü (Gerekirse çok sayfalı PDF)
            double maxPageHeight = w * 1.414; // A4 oranı
            if (h <= maxPageHeight * 1.1)
            {
                // Tek sayfa olarak PDF'e bas
                byte[] pngBytes;
                PngBitmapEncoder enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(rtb));
                using (MemoryStream ms = new MemoryStream())
                {
                    enc.Save(ms);
                    pngBytes = ms.ToArray();
                }

                iTextSharp.text.Rectangle pageSize = new iTextSharp.text.Rectangle((float)w, (float)h);
                using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    using (Document doc = new Document(pageSize, 0, 0, 0, 0))
                    {
                        PdfWriter.GetInstance(doc, fs);
                        doc.Open();
                        var itextImg = iTextSharp.text.Image.GetInstance(pngBytes);
                        itextImg.ScaleToFit((float)w, (float)h);
                        itextImg.SetAbsolutePosition(0, 0);
                        doc.Add(itextImg);
                        doc.Close();
                    }
                }
            }
            else
            {
                // Çok sayfalı sayfalama
                int sliceH = (int)(maxPageHeight * dpiScale);
                using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    Document doc = null;
                    try
                    {
                        int currentY = 0;
                        while (currentY < bmpH)
                        {
                            int currentSliceH = Math.Min(sliceH, bmpH - currentY);
                            CroppedBitmap cb = new CroppedBitmap(rtb, new Int32Rect(0, currentY, bmpW, currentSliceH));

                            byte[] slicePng;
                            PngBitmapEncoder sliceEnc = new PngBitmapEncoder();
                            sliceEnc.Frames.Add(BitmapFrame.Create(cb));
                            using (MemoryStream ms = new MemoryStream())
                            {
                                sliceEnc.Save(ms);
                                slicePng = ms.ToArray();
                            }

                            float pageW = (float)w;
                            float pageH = (float)(currentSliceH / dpiScale);
                            iTextSharp.text.Rectangle pageSize = new iTextSharp.text.Rectangle(pageW, pageH);

                            if (doc == null)
                            {
                                doc = new Document(pageSize, 0, 0, 0, 0);
                                PdfWriter.GetInstance(doc, fs);
                                doc.Open();
                            }
                            else
                            {
                                doc.SetPageSize(pageSize);
                                doc.NewPage();
                            }

                            var sliceImg = iTextSharp.text.Image.GetInstance(slicePng);
                            sliceImg.ScaleToFit(pageW, pageH);
                            sliceImg.SetAbsolutePosition(0, 0);
                            doc.Add(sliceImg);

                            currentY += currentSliceH;
                        }
                    }
                    finally
                    {
                        if (doc != null && doc.IsOpen()) doc.Close();
                    }
                }
            }

            return filePath;
        }

        /// <summary>
        /// Cari hareketleri ve bakiye bilgilerini kullanarak doğrudan standart A4 kurumsal vektörel PDF ekstresi üretir.
        /// </summary>
        public static string GenerateCariEkstrePdf(
            string cariUnvan,
            decimal guncelBakiye,
            string durum,
            List<CariHareketDto> hareketler,
            string belgeBasligi = "CARİ HESAP EKSTRESİ",
            string sirketAdi = "",
            string sirketTelefon = "",
            string iban = "",
            string ozelNot = "",
            int cariId = 0)
        {
            if (string.IsNullOrWhiteSpace(sirketAdi)) sirketAdi = NotificationService.GetGecerliFirmaAdi();
            if (string.IsNullOrWhiteSpace(sirketTelefon)) sirketTelefon = NotificationService.GetGecerliFirmaTelefon();
            if (string.IsNullOrWhiteSpace(iban))
            {
                string kayitliIban = NotificationService.GetGecerliIban();
                if (!string.IsNullOrWhiteSpace(kayitliIban))
                {
                    iban = kayitliIban.IndexOf(sirketAdi, StringComparison.OrdinalIgnoreCase) >= 0
                        ? kayitliIban
                        : $"{kayitliIban} • {sirketAdi}";
                }
            }

            string safeName = MakeSafeFilename(cariUnvan);
            string timeStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filePath = Path.Combine(GetPdfOutputDir(), $"Cari_Ekstre_{safeName}_{timeStamp}.pdf");

            hareketler = hareketler ?? new List<CariHareketDto>();

            // Türkçe karakterleri kusursuz destekleyen sistem fontunu yükle
            BaseFont bf;
            try
            {
                string winFont = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                if (File.Exists(winFont))
                {
                    bf = BaseFont.CreateFont(winFont, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                }
                else
                {
                    bf = BaseFont.CreateFont(BaseFont.HELVETICA, "Cp1254", BaseFont.NOT_EMBEDDED);
                }
            }
            catch
            {
                bf = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
            }

            var fontBrand = new Font(bf, 13, Font.BOLD, new BaseColor(255, 208, 38)); // Sarı
            var fontTitle = new Font(bf, 18, Font.BOLD, new BaseColor(15, 23, 42)); // Koyu
            var fontHeaderInfo = new Font(bf, 9, Font.NORMAL, new BaseColor(100, 116, 139));
            var fontCardLabel = new Font(bf, 8, Font.BOLD, new BaseColor(100, 116, 139));
            var fontCardVal = new Font(bf, 13, Font.BOLD, new BaseColor(15, 23, 42));
            var fontCardBal = new Font(bf, 16, Font.BOLD, new BaseColor(120, 53, 15));
            var fontTh = new Font(bf, 9, Font.BOLD, BaseColor.WHITE);
            var fontTd = new Font(bf, 8.5f, Font.NORMAL, new BaseColor(30, 41, 59));
            var fontTdRed = new Font(bf, 8.5f, Font.BOLD, new BaseColor(220, 38, 38));
            var fontTdGreen = new Font(bf, 8.5f, Font.BOLD, new BaseColor(22, 163, 74));
            var fontTdBlue = new Font(bf, 8.5f, Font.BOLD, new BaseColor(2, 132, 199));
            var fontFooter = new Font(bf, 8, Font.ITALIC, new BaseColor(148, 163, 184));

            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (Document doc = new Document(PageSize.A4, 25, 25, 25, 25))
                {
                    PdfWriter.GetInstance(doc, fs);
                    doc.Open();

                    // 1. ÜST BAŞLIK TABLOSU
                    PdfPTable headTable = new PdfPTable(2);
                    headTable.WidthPercentage = 100;
                    headTable.SetWidths(new float[] { 65f, 35f });

                    // Sol: Şirket adı ve Belge Başlığı
                    PdfPCell leftCell = new PdfPCell();
                    leftCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
                    leftCell.PaddingBottom = 10;
                    leftCell.AddElement(new Paragraph(sirketAdi.ToUpper(), fontBrand));
                    leftCell.AddElement(new Paragraph(Helpers.LocalizationService.T(belgeBasligi).ToUpper(), fontTitle));
                    if (!string.IsNullOrWhiteSpace(sirketTelefon))
                    {
                        leftCell.AddElement(new Paragraph(Helpers.LocalizationService.T("İletişim:") + " " + sirketTelefon, fontHeaderInfo));
                    }
                    headTable.AddCell(leftCell);

                    // Sağ: Ekstre No ve Tarih
                    PdfPCell rightCell = new PdfPCell();
                    rightCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
                    rightCell.HorizontalAlignment = Element.ALIGN_RIGHT;
                    rightCell.PaddingBottom = 10;
                    string ekstreNo = cariId > 0 ? $"EKS-{cariId:D5}" : $"EKS-{DateTime.Now:yyyyMMdd}";
                    Paragraph pNo = new Paragraph($"{Helpers.LocalizationService.T("EKSTRE NO:")} {ekstreNo}", fontCardVal);
                    pNo.Alignment = Element.ALIGN_RIGHT;
                    rightCell.AddElement(pNo);
                    Paragraph pDate = new Paragraph($"{Helpers.LocalizationService.T("TARİH:")} {DateTime.Now:dd.MM.yyyy HH:mm}", fontHeaderInfo);
                    pDate.Alignment = Element.ALIGN_RIGHT;
                    rightCell.AddElement(pDate);
                    headTable.AddCell(rightCell);

                    doc.Add(headTable);

                    // Çizgi
                    PdfPTable lineTable = new PdfPTable(1);
                    lineTable.WidthPercentage = 100;
                    PdfPCell lineCell = new PdfPCell();
                    lineCell.BackgroundColor = new BaseColor(15, 23, 42);
                    lineCell.FixedHeight = 2f;
                    lineCell.Border = iTextSharp.text.Rectangle.NO_BORDER;
                    lineTable.AddCell(lineCell);
                    doc.Add(lineTable);

                    doc.Add(new Paragraph(" "));

                    // 2. MÜŞTERİ BİLGİ VE BAKİYE KARTLARI
                    PdfPTable cardTable = new PdfPTable(2);
                    cardTable.WidthPercentage = 100;
                    cardTable.SetWidths(new float[] { 55f, 45f });

                    // Müşteri Kartı
                    PdfPCell c1 = new PdfPCell();
                    c1.BackgroundColor = new BaseColor(248, 250, 252);
                    c1.BorderColor = new BaseColor(226, 232, 240);
                    c1.Padding = 8;
                    c1.AddElement(new Paragraph(Helpers.LocalizationService.T("MÜŞTERİ / CARİ UNVANI"), fontCardLabel));
                    c1.AddElement(new Paragraph(cariUnvan ?? Helpers.LocalizationService.T("Değerli Müşterimiz"), fontCardVal));
                    cardTable.AddCell(c1);

                    // Bakiye Kartı
                    PdfPCell c2 = new PdfPCell();
                    c2.BackgroundColor = new BaseColor(254, 243, 199);
                    c2.BorderColor = new BaseColor(253, 230, 138);
                    c2.Padding = 8;
                    Paragraph pBalLbl = new Paragraph(Helpers.LocalizationService.T("GÜNCEL HESAP BAKİYESİ"), fontCardLabel);
                    pBalLbl.Alignment = Element.ALIGN_RIGHT;
                    c2.AddElement(pBalLbl);
                    Paragraph pBalVal = new Paragraph(guncelBakiye.ToString("N2", new CultureInfo("tr-TR")) + " ₺", fontCardBal);
                    pBalVal.Alignment = Element.ALIGN_RIGHT;
                    c2.AddElement(pBalVal);
                    if (!string.IsNullOrWhiteSpace(durum))
                    {
                        Paragraph pDurum = new Paragraph(durum, fontHeaderInfo);
                        pDurum.Alignment = Element.ALIGN_RIGHT;
                        c2.AddElement(pDurum);
                    }
                    cardTable.AddCell(c2);

                    doc.Add(cardTable);
                    doc.Add(new Paragraph(" "));

                    // 3. HAREKETLER TABLOSU
                    PdfPTable dataTable = new PdfPTable(5);
                    dataTable.WidthPercentage = 100;
                    dataTable.SetWidths(new float[] { 14f, 18f, 38f, 15f, 15f });
                    dataTable.HeaderRows = 1;

                    void AddTh(string text, int align = Element.ALIGN_LEFT)
                    {
                        PdfPCell th = new PdfPCell(new Phrase(text, fontTh));
                        th.BackgroundColor = new BaseColor(15, 23, 42);
                        th.HorizontalAlignment = align;
                        th.PaddingTop = 6;
                        th.PaddingBottom = 6;
                        th.Border = iTextSharp.text.Rectangle.NO_BORDER;
                        dataTable.AddCell(th);
                    }

                    AddTh(Helpers.LocalizationService.T("TARİH"));
                    AddTh(Helpers.LocalizationService.T("İŞLEM TÜRÜ"));
                    AddTh(Helpers.LocalizationService.T("AÇIKLAMA"));
                    AddTh(Helpers.LocalizationService.T("İŞLEM YAPAN"));
                    AddTh(Helpers.LocalizationService.T("TUTAR"), Element.ALIGN_RIGHT);

                    decimal topBorc = 0;
                    decimal topTahsilat = 0;
                    int row = 0;

                    foreach (var h in hareketler.OrderBy(x => x.IslemTarihi))
                    {
                        bool isOdendi = (h.IslemTipi ?? "").IndexOf("Ödendi", StringComparison.OrdinalIgnoreCase) >= 0 || (h.IslemTipi ?? "").IndexOf("Odendi", StringComparison.OrdinalIgnoreCase) >= 0;
                        bool isTahsilat = (h.IslemTipi ?? "").IndexOf("Tahsilat", StringComparison.OrdinalIgnoreCase) >= 0;
                        bool isBorc = !isOdendi && !isTahsilat && (h.IslemTipi ?? "").IndexOf("Borç", StringComparison.OrdinalIgnoreCase) >= 0;

                        if (isBorc) topBorc += h.Tutar;
                        else if (isTahsilat) topTahsilat += h.Tutar;

                        BaseColor bg = (row % 2 == 1) ? new BaseColor(248, 250, 252) : BaseColor.WHITE;
                        Font tutarFont = isBorc ? fontTdRed : (isOdendi ? fontTdGreen : fontTdBlue);

                        void AddTd(string text, Font f, int align = Element.ALIGN_LEFT)
                        {
                            PdfPCell td = new PdfPCell(new Phrase(text ?? "-", f));
                            td.BackgroundColor = bg;
                            td.HorizontalAlignment = align;
                            td.PaddingTop = 4;
                            td.PaddingBottom = 4;
                            td.BorderColor = new BaseColor(241, 245, 249);
                            td.BorderWidthBottom = 1f;
                            dataTable.AddCell(td);
                        }

                        AddTd(h.IslemTarihi.ToString("dd.MM.yyyy"), fontTd);
                        AddTd(Helpers.LocalizationService.T(h.IslemTipi ?? "-"), tutarFont);
                        AddTd(h.Aciklama ?? "-", fontTd);
                        AddTd(h.IslemYapan ?? "-", fontHeaderInfo);
                        AddTd(h.Tutar.ToString("N2", new CultureInfo("tr-TR")) + " ₺", tutarFont, Element.ALIGN_RIGHT);

                        row++;
                    }

                    doc.Add(dataTable);
                    doc.Add(new Paragraph(" "));

                    // 4. TOPLAM ÖZETİ
                    PdfPTable sumTable = new PdfPTable(2);
                    sumTable.WidthPercentage = 100;
                    sumTable.SetWidths(new float[] { 60f, 40f });

                    PdfPCell sLeft = new PdfPCell();
                    sLeft.Border = iTextSharp.text.Rectangle.NO_BORDER;
                    if (!string.IsNullOrWhiteSpace(iban))
                    {
                        sLeft.AddElement(new Paragraph(Helpers.LocalizationService.T("Banka & IBAN:"), fontCardLabel));
                        sLeft.AddElement(new Paragraph(iban, fontTd));
                    }
                    if (!string.IsNullOrWhiteSpace(ozelNot))
                    {
                        sLeft.AddElement(new Paragraph(Helpers.LocalizationService.T("Not:"), fontCardLabel));
                        sLeft.AddElement(new Paragraph(ozelNot, fontHeaderInfo));
                    }
                    sumTable.AddCell(sLeft);

                    PdfPCell sRight = new PdfPCell();
                    sRight.Border = iTextSharp.text.Rectangle.NO_BORDER;
                    sRight.HorizontalAlignment = Element.ALIGN_RIGHT;
                    Paragraph pB = new Paragraph($"{Helpers.LocalizationService.T("Toplam Borç:")} {topBorc:N2} ₺", fontTdRed); pB.Alignment = Element.ALIGN_RIGHT; sRight.AddElement(pB);
                    Paragraph pT = new Paragraph($"{Helpers.LocalizationService.T("Toplam Tahsilat:")} {topTahsilat:N2} ₺", fontTdGreen); pT.Alignment = Element.ALIGN_RIGHT; sRight.AddElement(pT);
                    Paragraph pK = new Paragraph($"{Helpers.LocalizationService.T("Kalan Bakiye:")} {guncelBakiye:N2} ₺", fontCardBal); pK.Alignment = Element.ALIGN_RIGHT; sRight.AddElement(pK);
                    sumTable.AddCell(sRight);

                    doc.Add(sumTable);

                    doc.Add(new Paragraph(" "));
                    Paragraph pDisc = new Paragraph(Helpers.LocalizationService.T("Bu belge bilgi amaçlıdır, mali değeri yoktur.") + " • " + sirketAdi, fontFooter);
                    pDisc.Alignment = Element.ALIGN_CENTER;
                    doc.Add(pDisc);

                    doc.Close();
                }
            }

            return filePath;
        }

        /// <summary>
        /// PDF dosyasını panoya belge olarak kopyalar ve WhatsApp sohbetini açar.
        /// WhatsApp'a HİÇBİR METİN YAZMAZ (boş metin ile açar).
        /// Kullanıcı WhatsApp'ta doğrudan Ctrl + V basarak PDF belgesini gönderir.
        /// </summary>
        public static bool SendPdfViaWhatsApp(string rawPhone, string pdfFilePath, out string error)
        {
            error = string.Empty;
            try
            {
                if (!File.Exists(pdfFilePath))
                {
                    error = "Gönderilecek PDF dosyası bulunamadı: " + pdfFilePath;
                    return false;
                }

                // 1. PDF Dosyasını Windows Panosuna FileDropList olarak kopyala
                try
                {
                    var files = new System.Collections.Specialized.StringCollection { pdfFilePath };
                    Clipboard.SetFileDropList(files);
                }
                catch (Exception exClip)
                {
                    Debug.WriteLine("Pano kopyalama uyarısı: " + exClip.Message);
                }

                // 2. WhatsApp'ı kesinlikle HİÇBİR MESAJ YAZMADAN (empty message) aç
                bool opened = NotificationService.SendWhatsApp(rawPhone, "", out error);
                return opened;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static string GenerateGunSonuPdf(
            DateTime tarih,
            int gelenCihaz,
            int teslimEdilenCihaz,
            int onayBekleyenCihaz,
            decimal gunlukGelir,
            decimal nakitGelir,
            decimal kartGelir,
            decimal digerGelir,
            decimal parcaMaliyeti,
            decimal gunlukGider,
            decimal netKasaArtisi,
            decimal netKar,
            decimal toplamKasa,
            string sirketAdi = "",
            string sirketTelefon = "")
        {
            if (string.IsNullOrWhiteSpace(sirketAdi)) sirketAdi = NotificationService.GetGecerliFirmaAdi();
            if (string.IsNullOrWhiteSpace(sirketTelefon)) sirketTelefon = NotificationService.GetGecerliFirmaTelefon();

            string timeStamp = DateTime.Now.ToString("HHmmss");
            string filePath = Path.Combine(GetPdfOutputDir(), $"Gun_Sonu_Raporu_{tarih:yyyyMMdd}_{timeStamp}.pdf");

            BaseFont bf;
            try
            {
                string winFont = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                bf = File.Exists(winFont)
                    ? BaseFont.CreateFont(winFont, BaseFont.IDENTITY_H, BaseFont.EMBEDDED)
                    : BaseFont.CreateFont(BaseFont.HELVETICA, "Cp1254", BaseFont.NOT_EMBEDDED);
            }
            catch
            {
                bf = BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.NOT_EMBEDDED);
            }

            var trCulture = new CultureInfo("tr-TR");
            string Fmt(decimal val) => val.ToString("N2", trCulture) + " ₺";

            var fontBrand = new Font(bf, 12, Font.BOLD, new BaseColor(217, 119, 6));
            var fontTitle = new Font(bf, 19, Font.BOLD, new BaseColor(15, 23, 42));
            var fontSub = new Font(bf, 9.5f, Font.NORMAL, new BaseColor(100, 116, 139));
            var fontCardTitle = new Font(bf, 8, Font.BOLD, new BaseColor(100, 116, 139));
            var fontCardNum = new Font(bf, 16, Font.BOLD, new BaseColor(15, 23, 42));
            var fontSection = new Font(bf, 11, Font.BOLD, new BaseColor(15, 23, 42));
            var fontTh = new Font(bf, 9.5f, Font.BOLD, BaseColor.WHITE);
            var fontTd = new Font(bf, 10, Font.NORMAL, new BaseColor(30, 41, 59));
            var fontTdBold = new Font(bf, 10, Font.BOLD, new BaseColor(15, 23, 42));
            var fontGreen = new Font(bf, 10.5f, Font.BOLD, new BaseColor(22, 163, 74));
            var fontRed = new Font(bf, 10.5f, Font.BOLD, new BaseColor(220, 38, 38));
            var fontFooter = new Font(bf, 8.5f, Font.ITALIC, new BaseColor(148, 163, 184));

            using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (Document doc = new Document(PageSize.A4, 30, 30, 30, 30))
            {
                PdfWriter.GetInstance(doc, fs);
                doc.Open();

                // Üst Başlık
                PdfPTable headTable = new PdfPTable(2) { WidthPercentage = 100 };
                headTable.SetWidths(new float[] { 65f, 35f });

                PdfPCell leftCell = new PdfPCell { Border = iTextSharp.text.Rectangle.NO_BORDER, PaddingBottom = 10 };
                leftCell.AddElement(new Paragraph(sirketAdi.ToUpper(trCulture), fontBrand));
                leftCell.AddElement(new Paragraph("GÜN SONU PATRON ÖZET RAPORU", fontTitle));
                if (!string.IsNullOrWhiteSpace(sirketTelefon))
                    leftCell.AddElement(new Paragraph($"İletişim: {sirketTelefon}", fontSub));
                headTable.AddCell(leftCell);

                PdfPCell rightCell = new PdfPCell { Border = iTextSharp.text.Rectangle.NO_BORDER, PaddingBottom = 10, HorizontalAlignment = Element.ALIGN_RIGHT };
                var pCode = new Paragraph($"RAPOR NO: GSR-{tarih:yyyyMMdd}", fontTdBold) { Alignment = Element.ALIGN_RIGHT };
                var pDate = new Paragraph($"Rapor Tarihi: {tarih:dd.MM.yyyy}", fontSub) { Alignment = Element.ALIGN_RIGHT };
                var pTime = new Paragraph($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}", fontSub) { Alignment = Element.ALIGN_RIGHT };
                rightCell.AddElement(pCode);
                rightCell.AddElement(pDate);
                rightCell.AddElement(pTime);
                headTable.AddCell(rightCell);
                doc.Add(headTable);

                // Altın Çizgi Ayırıcı
                PdfPTable divider = new PdfPTable(1) { WidthPercentage = 100, SpacingAfter = 16 };
                divider.AddCell(new PdfPCell { Border = iTextSharp.text.Rectangle.NO_BORDER, BackgroundColor = new BaseColor(255, 208, 38), FixedHeight = 3 });
                doc.Add(divider);

                // 4 KPI Kutusu (Servis Operasyonları & Kasa)
                doc.Add(new Paragraph("SERVİS OPERASYON ÖZETİ", fontSection) { SpacingAfter = 8 });
                PdfPTable kpiTable = new PdfPTable(4) { WidthPercentage = 100, SpacingAfter = 18 };
                kpiTable.SetWidths(new float[] { 25f, 25f, 25f, 25f });

                void AddKpiCell(string label, string value, BaseColor bg, BaseColor valueColor)
                {
                    PdfPCell c = new PdfPCell
                    {
                        BackgroundColor = bg,
                        BorderColor = new BaseColor(226, 232, 240),
                        BorderWidth = 1,
                        Padding = 10
                    };
                    c.AddElement(new Paragraph(label, fontCardTitle) { SpacingAfter = 4 });
                    c.AddElement(new Paragraph(value, new Font(bf, 15, Font.BOLD, valueColor)));
                    kpiTable.AddCell(c);
                }

                AddKpiCell("KABUL EDİLEN CİHAZ", $"{gelenCihaz} Adet", new BaseColor(248, 250, 252), new BaseColor(2, 132, 199));
                AddKpiCell("TESLİM EDİLEN CİHAZ", $"{teslimEdilenCihaz} Adet", new BaseColor(240, 253, 244), new BaseColor(22, 163, 74));
                AddKpiCell("ONAY BEKLEYEN", $"{onayBekleyenCihaz} Cihaz", new BaseColor(255, 251, 235), new BaseColor(217, 119, 6));
                AddKpiCell("GENEL TOPLAM KASA", Fmt(toplamKasa), new BaseColor(239, 246, 255), new BaseColor(30, 58, 138));
                doc.Add(kpiTable);

                // Finansal Gelir / Gider Tablosu
                doc.Add(new Paragraph("GÜNLÜK FİNANSAL GELİR & GİDER DÖKÜMÜ", fontSection) { SpacingAfter = 8 });
                PdfPTable finTable = new PdfPTable(3) { WidthPercentage = 100, SpacingAfter = 20 };
                finTable.SetWidths(new float[] { 34f, 41f, 25f });

                void AddTh(string text, int align = Element.ALIGN_LEFT)
                {
                    PdfPCell th = new PdfPCell(new Phrase(text, fontTh))
                    {
                        BackgroundColor = new BaseColor(15, 23, 42),
                        BorderColor = new BaseColor(15, 23, 42),
                        Padding = 9,
                        HorizontalAlignment = align
                    };
                    finTable.AddCell(th);
                }

                AddTh("FİNANSAL KALEM");
                AddTh("AÇIKLAMA / KIRILIM");
                AddTh("TUTAR", Element.ALIGN_RIGHT);

                void AddFinRow(string title, string desc, string amountText, Font amountFont, BaseColor bg = null)
                {
                    BaseColor rowBg = bg ?? BaseColor.WHITE;
                    BaseColor borderClr = new BaseColor(226, 232, 240);

                    finTable.AddCell(new PdfPCell(new Phrase(title, bg != null ? fontTdBold : fontTd))
                    { BackgroundColor = rowBg, BorderColor = borderClr, Padding = 9 });
                    finTable.AddCell(new PdfPCell(new Phrase(desc, fontSub))
                    { BackgroundColor = rowBg, BorderColor = borderClr, Padding = 9 });
                    finTable.AddCell(new PdfPCell(new Phrase(amountText, amountFont))
                    { BackgroundColor = rowBg, BorderColor = borderClr, Padding = 9, HorizontalAlignment = Element.ALIGN_RIGHT });
                }

                AddFinRow("Nakit Gelirler", "Kasa peşin nakit tahsilat ve servis gelirleri", Fmt(nakitGelir), fontTdBold);
                AddFinRow("Kredi Kartı Gelirleri", "POS / kredi kartı ile yapılan ödemeler", Fmt(kartGelir), fontTdBold, new BaseColor(248, 250, 252));
                AddFinRow("Havale / EFT & Diğer", "Banka transferi ve diğer ödeme türleri", Fmt(digerGelir), fontTdBold);
                AddFinRow("GÜNLÜK TOPLAM CİRO (Giren Para)", "Gün içi tahsil edilen toplam gelir (kâr değildir)", Fmt(gunlukGelir), fontTdBold, new BaseColor(239, 246, 255));
                AddFinRow("Parça / Ürün Maliyeti", "Servis ve satışlarda kullanılan parça & malzeme maliyeti", "- " + Fmt(parcaMaliyeti), fontRed);
                AddFinRow("Günlük Dükkan Giderleri", "Kasa harcamaları ve işletme masrafları", "- " + Fmt(gunlukGider), fontRed, new BaseColor(248, 250, 252));
                AddFinRow("Günlük Net Kasa Artışı", "Giren Para - Dükkan Gideri (maliyet hariç nakit akışı)", Fmt(netKasaArtisi), fontTdBold);
                AddFinRow("GERÇEK NET KÂR", "Günlük Ciro - Parça/Ürün Maliyeti - Dükkan Gideri", Fmt(netKar),
                    netKar >= 0 ? fontGreen : fontRed, new BaseColor(240, 253, 244));

                doc.Add(finTable);

                // Alt Bilgi Kutusu
                PdfPTable noteBox = new PdfPTable(1) { WidthPercentage = 100, SpacingAfter = 14 };
                PdfPCell nc = new PdfPCell
                {
                    BackgroundColor = new BaseColor(248, 250, 252),
                    BorderColor = new BaseColor(226, 232, 240),
                    Padding = 12
                };
                nc.AddElement(new Paragraph("Yönetici Bilgilendirmesi", fontTdBold) { SpacingAfter = 4 });
                nc.AddElement(new Paragraph($"Bu rapor {sirketAdi} işletmesinin {tarih:dd.MM.yyyy} tarihli servis kabul, teslim ve kasa hareketlerinden otomatik oluşturulmuştur.", fontSub));
                noteBox.AddCell(nc);
                doc.Add(noteBox);

                Paragraph footer = new Paragraph("AlpSoft ERP & Servis Yönetimi • Otomatik Gün Sonu Raporu", fontFooter)
                { Alignment = Element.ALIGN_CENTER };
                doc.Add(footer);

                doc.Close();
            }

            return filePath;
        }

        public static void OpenPdf(string pdfFilePath)
        {
            try
            {
                if (File.Exists(pdfFilePath))
                {
                    Process.Start(new ProcessStartInfo(pdfFilePath) { UseShellExecute = true });
                }
            }
            catch { }
        }

        public static void OpenFolder(string pdfFilePath)
        {
            try
            {
                if (File.Exists(pdfFilePath))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{pdfFilePath}\"") { UseShellExecute = true });
                }
            }
            catch { }
        }
    }
}
