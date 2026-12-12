using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace alpsoftservistakip.Helpers
{
    public static class ExcelFileReaderHelper
    {
        /// <summary>
        /// .xlsx veya .csv dosyasını okuyup DataTable olarak döner.
        /// İlk satır başlıklar (kolon isimleri) olarak kabul edilir.
        /// </summary>
        public static DataTable ReadFileToDataTable(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Dosya bulunamadı: " + filePath);

            string ext = Path.GetExtension(filePath).ToLowerInvariant();

            if (ext == ".xlsx")
            {
                return ReadXlsxToDataTable(filePath);
            }
            else if (ext == ".csv" || ext == ".txt")
            {
                return ReadCsvToDataTable(filePath);
            }
            else
            {
                throw new NotSupportedException("Yalnızca .xlsx ve .csv dosyaları desteklenmektedir. Seçilen uzantı: " + ext);
            }
        }

        #region OpenXML XLSX Okuyucu (Saf .NET Framework - ZipArchive ile)

        private static DataTable ReadXlsxToDataTable(string xlsxPath)
        {
            DataTable table = new DataTable();

            using (FileStream fs = new FileStream(xlsxPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (ZipArchive archive = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                // 1. Shared Strings tablosunu oku
                List<string> sharedStrings = ReadSharedStrings(archive);

                // 2. İlk çalışma sayfasını (worksheet) bul
                ZipArchiveEntry sheetEntry = FindFirstSheetEntry(archive);
                if (sheetEntry == null)
                    throw new InvalidOperationException("Excel dosyasında okunabilecek bir çalışma sayfası (Sheet) bulunamadı.");

                using (Stream sheetStream = sheetEntry.Open())
                using (XmlReader reader = XmlReader.Create(sheetStream))
                {
                    List<List<string>> allRows = new List<List<string>>();
                    List<string> currentRow = null;
                    int maxCols = 0;

                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "row")
                        {
                            currentRow = new List<string>();
                        }
                        else if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName == "row")
                        {
                            if (currentRow != null)
                            {
                                // Satır tamamen boş mu kontrol et
                                bool hasAnyData = false;
                                for (int i = 0; i < currentRow.Count; i++)
                                {
                                    if (!string.IsNullOrWhiteSpace(currentRow[i]))
                                    {
                                        hasAnyData = true;
                                        break;
                                    }
                                }

                                if (hasAnyData)
                                {
                                    allRows.Add(currentRow);
                                    if (currentRow.Count > maxCols)
                                        maxCols = currentRow.Count;
                                }
                            }
                            currentRow = null;
                        }
                        else if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "c")
                        {
                            if (currentRow == null) currentRow = new List<string>();

                            string cellRef = reader.GetAttribute("r"); // örn: A1, B2, C10
                            string cellType = reader.GetAttribute("t"); // "s" = shared string, "str" = inline string, "b" = bool

                            int targetColIndex = -1;
                            if (!string.IsNullOrEmpty(cellRef))
                            {
                                targetColIndex = GetColumnIndexFromCellReference(cellRef);
                            }

                            // Hücreler arası boş sütunlar varsa arayı doldur
                            if (targetColIndex >= 0)
                            {
                                while (currentRow.Count < targetColIndex)
                                {
                                    currentRow.Add(string.Empty);
                                }
                            }

                            string cellValue = ReadCellValue(reader.ReadSubtree(), cellType, sharedStrings);
                            currentRow.Add(cellValue);
                        }
                    }

                    if (allRows.Count == 0)
                        return table;

                    // İlk satırı sütun başlıkları olarak ayarla
                    List<string> headerRow = allRows[0];
                    HashSet<string> usedColNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    for (int c = 0; c < maxCols; c++)
                    {
                        string colName = c < headerRow.Count ? headerRow[c]?.Trim() : "";
                        if (string.IsNullOrWhiteSpace(colName))
                            colName = "Sütun " + (c + 1);

                        // Aynı isimde birden fazla sütun olmaması için benzersiz yap
                        string uniqueName = colName;
                        int suffix = 2;
                        while (usedColNames.Contains(uniqueName))
                        {
                            uniqueName = $"{colName}_{suffix}";
                            suffix++;
                        }
                        usedColNames.Add(uniqueName);
                        table.Columns.Add(uniqueName, typeof(string));
                    }

                    // Veri satırlarını ekle
                    for (int r = 1; r < allRows.Count; r++)
                    {
                        List<string> rowData = allRows[r];
                        DataRow dr = table.NewRow();
                        for (int c = 0; c < maxCols; c++)
                        {
                            dr[c] = c < rowData.Count ? (rowData[c] ?? string.Empty) : string.Empty;
                        }
                        table.Rows.Add(dr);
                    }
                }
            }

            return table;
        }

        private static List<string> ReadSharedStrings(ZipArchive archive)
        {
            var list = new List<string>();
            var entry = archive.GetEntry("xl/sharedStrings.xml");
            if (entry == null) return list;

            using (Stream s = entry.Open())
            using (XmlReader reader = XmlReader.Create(s))
            {
                StringBuilder sb = new StringBuilder();
                bool inText = false;

                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "si")
                    {
                        sb.Clear();
                    }
                    else if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "t")
                    {
                        inText = true;
                    }
                    else if (reader.NodeType == XmlNodeType.Text && inText)
                    {
                        sb.Append(reader.Value);
                    }
                    else if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName == "t")
                    {
                        inText = false;
                    }
                    else if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName == "si")
                    {
                        list.Add(sb.ToString());
                    }
                }
            }

            return list;
        }

        private static ZipArchiveEntry FindFirstSheetEntry(ZipArchive archive)
        {
            // Genelde xl/worksheets/sheet1.xml dir
            var sheet = archive.GetEntry("xl/worksheets/sheet1.xml");
            if (sheet != null) return sheet;

            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase) &&
                    entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }
            return null;
        }

        private static string ReadCellValue(XmlReader cellReader, string cellType, List<string> sharedStrings)
        {
            string rawValue = string.Empty;
            bool isInlineStr = cellType == "inlineStr";
            StringBuilder inlineText = new StringBuilder();

            while (cellReader.Read())
            {
                if (cellReader.NodeType == XmlNodeType.Element && cellReader.LocalName == "v")
                {
                    rawValue = cellReader.ReadElementContentAsString();
                }
                else if (isInlineStr && cellReader.NodeType == XmlNodeType.Element && cellReader.LocalName == "t")
                {
                    inlineText.Append(cellReader.ReadElementContentAsString());
                }
            }

            if (isInlineStr)
                return inlineText.ToString().Trim();

            if (cellType == "s")
            {
                if (int.TryParse(rawValue, out int stringIndex) && stringIndex >= 0 && stringIndex < sharedStrings.Count)
                {
                    return sharedStrings[stringIndex]?.Trim() ?? "";
                }
                return string.Empty;
            }

            if (cellType == "b")
            {
                return rawValue == "1" ? "DOĞRU" : "YANLIŞ";
            }

            return rawValue.Trim();
        }

        private static int GetColumnIndexFromCellReference(string cellRef)
        {
            // Örn: "AB12" -> "AB" sütun harfleri -> 0 tabanlı indeks
            int colIndex = 0;
            int factor = 1;
            int letterCount = 0;

            for (int i = 0; i < cellRef.Length; i++)
            {
                if (char.IsLetter(cellRef[i]))
                    letterCount++;
                else
                    break;
            }

            for (int i = letterCount - 1; i >= 0; i--)
            {
                char c = char.ToUpperInvariant(cellRef[i]);
                colIndex += (c - 'A' + 1) * factor;
                factor *= 26;
            }

            return colIndex - 1; // 0-based
        }

        #endregion

        #region CSV Okuyucu

        private static DataTable ReadCsvToDataTable(string csvPath)
        {
            DataTable table = new DataTable();

            // Dosya kodlamasını (encoding) otomatik algıla (UTF-8 veya Windows-1254 Türkçe)
            Encoding encoding = DetectEncoding(csvPath);

            using (StreamReader sr = new StreamReader(csvPath, encoding))
            {
                string firstLine = sr.ReadLine();
                if (string.IsNullOrWhiteSpace(firstLine))
                    return table;

                char delimiter = DetectCsvDelimiter(firstLine);
                List<string> headers = ParseCsvLine(firstLine, delimiter);

                HashSet<string> usedColNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < headers.Count; i++)
                {
                    string h = headers[i]?.Trim();
                    if (string.IsNullOrWhiteSpace(h)) h = "Sütun " + (i + 1);

                    string uniqueName = h;
                    int suffix = 2;
                    while (usedColNames.Contains(uniqueName))
                    {
                        uniqueName = $"{h}_{suffix}";
                        suffix++;
                    }
                    usedColNames.Add(uniqueName);
                    table.Columns.Add(uniqueName, typeof(string));
                }

                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    List<string> rowValues = ParseCsvLine(line, delimiter);

                    DataRow dr = table.NewRow();
                    for (int c = 0; c < table.Columns.Count; c++)
                    {
                        dr[c] = c < rowValues.Count ? (rowValues[c] ?? string.Empty) : string.Empty;
                    }
                    table.Rows.Add(dr);
                }
            }

            return table;
        }

        private static char DetectCsvDelimiter(string sampleLine)
        {
            int semicolons = 0;
            int commas = 0;
            int tabs = 0;

            bool inQuotes = false;
            for (int i = 0; i < sampleLine.Length; i++)
            {
                char c = sampleLine[i];
                if (c == '"') inQuotes = !inQuotes;
                else if (!inQuotes)
                {
                    if (c == ';') semicolons++;
                    else if (c == ',') commas++;
                    else if (c == '\t') tabs++;
                }
            }

            if (semicolons >= commas && semicolons >= tabs && semicolons > 0) return ';';
            if (tabs > semicolons && tabs > commas) return '\t';
            return ',';
        }

        private static List<string> ParseCsvLine(string line, char delimiter)
        {
            List<string> fields = new List<string>();
            StringBuilder current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        // Çift tırnak kaçışı ("")
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == delimiter && !inQuotes)
                {
                    fields.Add(current.ToString().Trim());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            fields.Add(current.ToString().Trim());
            return fields;
        }

        private static Encoding DetectEncoding(string filePath)
        {
            byte[] buffer = new byte[4];
            using (FileStream file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                file.Read(buffer, 0, 4);
            }

            if (buffer[0] == 0xef && buffer[1] == 0xbb && buffer[2] == 0xbf) return Encoding.UTF8;
            if (buffer[0] == 0xff && buffer[1] == 0xfe) return Encoding.Unicode;
            if (buffer[0] == 0xfe && buffer[1] == 0xff) return Encoding.BigEndianUnicode;

            // Türkçe karakterlerin düzgün görünmesi için Windows-1254 dene
            try
            {
                return Encoding.GetEncoding("windows-1254");
            }
            catch
            {
                return Encoding.UTF8;
            }
        }

        #endregion

        /// <summary>
        /// Metin veya sayısal para/adet değerini decimal'e güvenle dönüştürür.
        /// "150,50 TL", "1.250,00", "150.50", "₺ 99,90" vb. formatları akıllıca parse eder.
        /// </summary>
        public static decimal ParsePrice(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return 0m;

            // Para birimi ve gereksiz karakterleri temizle
            string cleaned = input.Replace("₺", "").Replace("TL", "").Replace("$", "").Replace("€", "").Trim();

            // Sadece rakamlar, virgül, nokta ve eksi kalsın
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < cleaned.Length; i++)
            {
                char c = cleaned[i];
                if (char.IsDigit(c) || c == ',' || c == '.' || c == '-')
                    sb.Append(c);
            }

            string s = sb.ToString();
            if (string.IsNullOrEmpty(s)) return 0m;

            // Virgül ve nokta kontrolü:
            // Örnek: "1.250,50" -> nokta binlik, virgül ondalık
            // Örnek: "1,250.50" -> virgül binlik, nokta ondalık
            // Örnek: "150,50" -> virgül ondalık
            // Örnek: "150.50" -> nokta ondalık
            if (s.Contains(",") && s.Contains("."))
            {
                int commaIdx = s.LastIndexOf(',');
                int dotIdx = s.LastIndexOf('.');
                if (commaIdx > dotIdx)
                {
                    // "1.250,50" -> Türk formatı
                    s = s.Replace(".", "").Replace(",", ".");
                }
                else
                {
                    // "1,250.50" -> US formatı
                    s = s.Replace(",", "");
                }
            }
            else if (s.Contains(","))
            {
                s = s.Replace(",", ".");
            }

            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal result))
            {
                return Math.Round(result, 2);
            }

            return 0m;
        }

        /// <summary>
        /// Adet değerini parse eder (Tam sayı)
        /// </summary>
        public static int ParseQuantity(string input, int defaultQuantity = 1)
        {
            if (string.IsNullOrWhiteSpace(input)) return defaultQuantity;

            decimal val = ParsePrice(input);
            if (val <= 0) return defaultQuantity;

            return (int)Math.Floor(val);
        }
    }
}
