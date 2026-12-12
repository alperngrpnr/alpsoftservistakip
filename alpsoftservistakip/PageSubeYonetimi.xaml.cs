using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace alpsoftservistakip
{
    public partial class PageSubeYonetimi : Page
    {
        public class BranchListItem
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; }
            public bool IsMerkez { get; set; }
            public string IconText { get; set; }
            public string SubtitleText { get; set; }
            public string BadgeText { get; set; }
            public string BadgeBackground { get; set; }
            public string BadgeForeground { get; set; }
            public int ActiveServiceCount { get; set; }
            public int TotalStockCount { get; set; }
            public decimal TotalStockValue { get; set; }
            public int TransferCount { get; set; }
        }

        public class ServiceRecordDisplayItem
        {
            public int ID { get; set; }
            public DateTime KayitTarihi { get; set; }
            public string IsimSoyisim { get; set; }
            public string CepTelefonu { get; set; }
            public string CihazTuru { get; set; }
            public string Marka { get; set; }
            public string Model { get; set; }
            public string CihazOzet => $"{CihazTuru} {Marka} {Model}".Trim();
            public string Ariza { get; set; }
            public string ServisDurumu { get; set; }
            public string FiyatBilgisi { get; set; }

            public string DurumBg
            {
                get
                {
                    if (string.IsNullOrEmpty(ServisDurumu)) return "#1E2638";
                    if (ServisDurumu.IndexOf("Hazır", StringComparison.OrdinalIgnoreCase) >= 0) return "#0F291E";
                    if (ServisDurumu.IndexOf("Teslim", StringComparison.OrdinalIgnoreCase) >= 0) return "#14243B";
                    if (ServisDurumu.IndexOf("İptal", StringComparison.OrdinalIgnoreCase) >= 0 || ServisDurumu.IndexOf("İade", StringComparison.OrdinalIgnoreCase) >= 0) return "#2D1518";
                    return "#2B2110";
                }
            }

            public string DurumFg
            {
                get
                {
                    if (string.IsNullOrEmpty(ServisDurumu)) return "#94A3B8";
                    if (ServisDurumu.IndexOf("Hazır", StringComparison.OrdinalIgnoreCase) >= 0) return "#10B981";
                    if (ServisDurumu.IndexOf("Teslim", StringComparison.OrdinalIgnoreCase) >= 0) return "#38BDF8";
                    if (ServisDurumu.IndexOf("İptal", StringComparison.OrdinalIgnoreCase) >= 0 || ServisDurumu.IndexOf("İade", StringComparison.OrdinalIgnoreCase) >= 0) return "#EF4444";
                    return "#F59E0B";
                }
            }
        }

        private int _currentTab = 1; // 1: Servisler, 2: Stoklar, 3: Transferler
        private List<ServiceRecordDisplayItem> _allServisler = new List<ServiceRecordDisplayItem>();
        private List<BranchStockDto> _allStoklar = new List<BranchStockDto>();
        private List<StockTransferLogDto> _allTransferler = new List<StockTransferLogDto>();

        public PageSubeYonetimi()
        {
            InitializeComponent();
            Loaded += PageSubeYonetimi_Loaded;
        }

        private async void PageSubeYonetimi_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateTabVisuals();
            await LoadBranchesAsync();
        }

        private async Task LoadBranchesAsync()
        {
            try
            {
                var summaries = await BranchService.GetBranchSummariesAsync();
                var list = new List<BranchListItem>();

                foreach (var s in summaries)
                {
                    bool isMerkez = s.IsMerkez;
                    list.Add(new BranchListItem
                    {
                        BranchId = s.BranchId,
                        BranchName = s.BranchName,
                        IsMerkez = isMerkez,
                        IconText = isMerkez ? "🏛️" : "🏢",
                        SubtitleText = $"{s.ActiveServiceCount} Servis • {s.TotalStockCount} Stok",
                        BadgeText = isMerkez ? "Merkez Şube" : "Şube",
                        BadgeBackground = isMerkez ? "#262112" : "#10281F",
                        BadgeForeground = isMerkez ? "#FFD026" : "#10B981",
                        ActiveServiceCount = s.ActiveServiceCount,
                        TotalStockCount = s.TotalStockCount,
                        TotalStockValue = s.TotalStockValue,
                        TransferCount = s.TransferCount
                    });
                }

                lstSubeler.ItemsSource = list;

                // Daha önce seçili şubeyi seç veya ilkini seç
                var selected = list.FirstOrDefault(x => x.BranchId == Class1.AktifSubeId);
                if (selected != null)
                    lstSubeler.SelectedItem = selected;
                else if (list.Count > 0)
                    lstSubeler.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şubeler yüklenirken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private BranchListItem GetSelectedBranch()
        {
            return lstSubeler.SelectedItem as BranchListItem;
        }

        private async void lstSubeler_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var branch = GetSelectedBranch();
            if (branch == null) return;

            // KPI Güncelle
            txtKpiSubeAdi.Text = branch.BranchName;
            txtKpiSubeDurum.Text = branch.IsMerkez ? "Merkez Şube" : (branch.BranchId == Class1.AktifSubeId ? "Şu Anki Aktif Oturum" : "Kayıtlı Şube");
            txtKpiServisSayisi.Text = $"{branch.ActiveServiceCount} Adet";
            txtKpiStokAdet.Text = $"{branch.TotalStockCount} Adet";
            txtKpiStokDeger.Text = $"{branch.TotalStockValue:N2} ₺";
            txtKpiTransferSayisi.Text = $"{branch.TransferCount} İşlem";

            txtSeciliSubeBaslik.Text = branch.BranchName;

            // Merkez Şube butonu durumunu güncelle
            if (branch.IsMerkez)
            {
                btnMerkezYap.IsEnabled = false;
                btnMerkezYap.Content = "⭐ Zaten Merkez Şube";
                btnMerkezYap.Opacity = 0.6;
            }
            else
            {
                btnMerkezYap.IsEnabled = true;
                btnMerkezYap.Content = "⭐ Merkez Şube Olarak Ayarla";
                btnMerkezYap.Opacity = 1.0;
            }

            await LoadTabDataAsync();
        }

        private async Task LoadTabDataAsync()
        {
            var branch = GetSelectedBranch();
            if (branch == null) return;

            try
            {
                if (_currentTab == 1)
                {
                    txtArama.Text = "";
                    txtArama.Tag = "Servis kayıtlarında ara (Müşteri, Cihaz, Arıza)...";
                    await LoadServislerAsync(branch.BranchId);
                }
                else if (_currentTab == 2)
                {
                    txtArama.Text = "";
                    txtArama.Tag = "Stoklarda ara (Ürün adı, barkod, kategori)...";
                    await LoadStoklarAsync(branch.BranchId);
                }
                else if (_currentTab == 3)
                {
                    txtArama.Text = "";
                    txtArama.Tag = "Transfer kayıtlarında ara...";
                    await LoadTransferlerAsync(branch.BranchId);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Veri yüklenirken hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadServislerAsync(int branchId)
        {
            using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                var response = await client.GetAsync($"{ApiConfig.Api}/KayitliCihazlar?branchId={branchId}");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    var list = JsonConvert.DeserializeObject<List<KayitliCihazDto>>(json) ?? new List<KayitliCihazDto>();

                    _allServisler = list.Select(k => new ServiceRecordDisplayItem
                    {
                        ID = k.ID,
                        KayitTarihi = k.KayitTarihi,
                        IsimSoyisim = k.IsimSoyisim,
                        CepTelefonu = k.CepTelefonu,
                        CihazTuru = k.CihazTuru,
                        Marka = k.Marka,
                        Model = k.Model,
                        Ariza = k.Ariza,
                        ServisDurumu = k.ServisDurumu,
                        FiyatBilgisi = k.FiyatBilgisi
                    }).ToList();

                    gridServisler.ItemsSource = _allServisler;
                }
            }
        }

        private async Task LoadStoklarAsync(int branchId)
        {
            using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                var response = await client.GetAsync($"{ApiConfig.Api}/Branch/stocks?branchId={branchId}");
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync();
                    _allStoklar = JsonConvert.DeserializeObject<List<BranchStockDto>>(json) ?? new List<BranchStockDto>();
                    gridStoklar.ItemsSource = _allStoklar;
                }
            }
        }

        private async Task LoadTransferlerAsync(int branchId)
        {
            var logs = await BranchService.GetTransferLogsAsync(100);
            _allTransferler = logs.Where(x => x.SourceBranchId == branchId || x.TargetBranchId == branchId).ToList();
            gridTransferler.ItemsSource = _allTransferler;

            // Bu şubeye gelen ve yolda olan transferleri kontrol et
            var yoldakiler = _allTransferler.Where(x => x.TargetBranchId == branchId && x.IsYolda).ToList();
            if (pnlYoldaTransferAlert != null)
            {
                if (yoldakiler.Count > 0)
                {
                    pnlYoldaTransferAlert.Visibility = Visibility.Visible;
                    txtYoldaTransferAlert.Text = yoldakiler.Count == 1
                        ? "Bu şubeye doğru yola çıkmış 1 adet ürün transferi var!"
                        : $"Bu şubeye doğru yola çıkmış {yoldakiler.Count} adet ürün transferi var!";
                }
                else
                {
                    pnlYoldaTransferAlert.Visibility = Visibility.Collapsed;
                }
            }
        }

        public async void SekmeDegistir(string sekmeAdi)
        {
            if (string.Equals(sekmeAdi, "transferler", StringComparison.OrdinalIgnoreCase))
                _currentTab = 3;
            else if (string.Equals(sekmeAdi, "stoklar", StringComparison.OrdinalIgnoreCase))
                _currentTab = 2;
            else
                _currentTab = 1;

            UpdateTabVisuals();
            await LoadTabDataAsync();
        }

        private void btnAlertTransferGit_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 3;
            UpdateTabVisuals();
            _ = LoadTabDataAsync();
        }

        private async void btnTeslimAl_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int transferId)
            {
                var transfer = _allTransferler.FirstOrDefault(x => x.TransferId == transferId);
                string urunBilgi = transfer != null ? $"{transfer.UrunAdi} ({transfer.Quantity} adet)" : "Bu ürünü";

                var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                    $"{urunBilgi} teslim alındı olarak onaylanacak ve şube stoğuna eklenecektir.\n\nOnaylıyor musunuz?",
                    "Transfer Teslim Alma Onayı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes) return;

                var (success, msg) = await BranchService.ReceiveTransferAsync(transferId);
                if (success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadTabDataAsync();
                    await LoadBranchesAsync();
                    (Application.Current.MainWindow as Window3)?.GuncelleAktifSubeBaslik();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ================= TAB YÖNETİMİ =================
        private void UpdateTabVisuals()
        {
            var activeBg = (Brush)new BrushConverter().ConvertFrom("#252D3D");
            var inactiveBg = (Brush)new BrushConverter().ConvertFrom("#151923");
            var goldColor = (Brush)new BrushConverter().ConvertFrom("#FFD026");
            var normalColor = (Brush)new BrushConverter().ConvertFrom("#94A3B8");

            tabServisler.Background = _currentTab == 1 ? activeBg : inactiveBg;
            tabServisler.Foreground = _currentTab == 1 ? goldColor : normalColor;

            tabStoklar.Background = _currentTab == 2 ? activeBg : inactiveBg;
            tabStoklar.Foreground = _currentTab == 2 ? goldColor : normalColor;

            tabTransferler.Background = _currentTab == 3 ? activeBg : inactiveBg;
            tabTransferler.Foreground = _currentTab == 3 ? goldColor : normalColor;

            gridServisler.Visibility = _currentTab == 1 ? Visibility.Visible : Visibility.Collapsed;
            gridStoklar.Visibility = _currentTab == 2 ? Visibility.Visible : Visibility.Collapsed;
            gridTransferler.Visibility = _currentTab == 3 ? Visibility.Visible : Visibility.Collapsed;

            btnStokTransferiAc.Visibility = _currentTab == 2 ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void tabServisler_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 1;
            UpdateTabVisuals();
            await LoadTabDataAsync();
        }

        private async void tabStoklar_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 2;
            UpdateTabVisuals();
            await LoadTabDataAsync();
        }

        private async void tabTransferler_Click(object sender, RoutedEventArgs e)
        {
            _currentTab = 3;
            UpdateTabVisuals();
            await LoadTabDataAsync();
        }

        // ================= ARAMA =================
        private void txtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            string q = txtArama.Text.Trim().ToLowerInvariant();

            if (_currentTab == 1)
            {
                if (string.IsNullOrEmpty(q))
                    gridServisler.ItemsSource = _allServisler;
                else
                    gridServisler.ItemsSource = _allServisler.Where(x =>
                        TurkishStringHelper.Contains(x.IsimSoyisim, q) ||
                        TurkishStringHelper.Contains(x.CepTelefonu, q) ||
                        TurkishStringHelper.Contains(x.CihazOzet, q) ||
                        TurkishStringHelper.Contains(x.Ariza, q) ||
                        TurkishStringHelper.Contains(x.ServisDurumu, q)).ToList();
            }
            else if (_currentTab == 2)
            {
                if (string.IsNullOrEmpty(q))
                    gridStoklar.ItemsSource = _allStoklar;
                else
                    gridStoklar.ItemsSource = _allStoklar.Where(x =>
                        TurkishStringHelper.Contains(x.ProductName, q) ||
                        TurkishStringHelper.Contains(x.Barcode, q) ||
                        TurkishStringHelper.Contains(x.CategoryName, q)).ToList();
            }
            else if (_currentTab == 3)
            {
                if (string.IsNullOrEmpty(q))
                    gridTransferler.ItemsSource = _allTransferler;
                else
                    gridTransferler.ItemsSource = _allTransferler.Where(x =>
                        TurkishStringHelper.Contains(x.UrunAdi, q) ||
                        TurkishStringHelper.Contains(x.Barkod, q) ||
                        TurkishStringHelper.Contains(x.SourceBranchName, q) ||
                        TurkishStringHelper.Contains(x.TargetBranchName, q)).ToList();
            }
        }

        // ================= EYLEMLER =================
        private async void btnYenile_Click(object sender, RoutedEventArgs e)
        {
            await LoadBranchesAsync();
        }

        private async void btnYeniSube_Click(object sender, RoutedEventArgs e)
        {
            var currentBranches = lstSubeler.ItemsSource as List<BranchListItem>;
            int currentCount = currentBranches?.Count ?? 0;
            int maxLimit = Class1.AktifKullanici.MaxBranches > 0 ? Class1.AktifKullanici.MaxBranches : 1;

            if (currentCount >= maxLimit)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Şube limitinize ulaştınız. (Mevcut: {currentCount} / Limit: {maxLimit})\nDaha fazla şube eklemek için lütfen lisansınızı yükseltin.", "Şube Limiti Uyarısı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var win = new YeniSubeWindow();
            if (win.ShowDialog() == true && !string.IsNullOrWhiteSpace(win.SubeAdi))
            {
                string subeAdi = win.SubeAdi.Trim();
                var (success, msg) = await BranchService.CreateBranchAsync(subeAdi);
                if (success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{subeAdi}' şubesi başarıyla eklendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadBranchesAsync();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void btnAktifYap_Click(object sender, RoutedEventArgs e)
        {
            var branch = GetSelectedBranch();
            if (branch == null) return;

            Class1.AktifSubeId = branch.BranchId;
            Class1.AktifSubeAdi = branch.BranchName;

            txtKpiSubeDurum.Text = "Şu Anki Aktif Oturum";

            // Ana penceredeki başlığı da güncelle
            try
            {
                var mainWin = Application.Current.MainWindow as Window3;
                if (mainWin != null)
                {
                    mainWin.GuncelleAktifSubeBaslik();
                }
            }
            catch { }

            global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Oturum başarıyla '{branch.BranchName}' şubesine geçirildi.\nŞimdi yapılan tüm kayıtlar ve görüntülenecek servisler bu şube üzerinden çalışacak.",
                "Aktif Şube Değiştirildi", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void btnDuzenle_Click(object sender, RoutedEventArgs e)
        {
            var branch = GetSelectedBranch();
            if (branch == null) return;

            var dlg = new YeniSubeWindow(baslik: "✏ Şube Adını Düzenle", varsayilanAd: branch.BranchName);
            if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.SubeAdi) && dlg.SubeAdi != branch.BranchName)
            {
                string yeniAd = dlg.SubeAdi.Trim();
                var (success, msg) = await BranchService.UpdateBranchAsync(branch.BranchId, yeniAd);
                if (success)
                {
                    if (Class1.AktifSubeId == branch.BranchId)
                    {
                        Class1.AktifSubeAdi = yeniAd;
                        try
                        {
                            (Application.Current.MainWindow as Window3)?.GuncelleAktifSubeBaslik();
                        }
                        catch { }
                    }
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şube başarıyla güncellendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadBranchesAsync();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private async void btnSil_Click(object sender, RoutedEventArgs e)
        {
            var branch = GetSelectedBranch();
            if (branch == null) return;

            var r = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{branch.BranchName}' şubesini silmek istediğinize emin misiniz?\n(Şube silindiğinde arşive kaldırılır)", "Şube Sil", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (r == MessageBoxResult.Yes)
            {
                var (success, msg) = await BranchService.DeleteBranchAsync(branch.BranchId);
                if (success)
                {
                    if (Class1.AktifSubeId == branch.BranchId)
                    {
                        Class1.AktifSubeId = 0;
                        Class1.AktifSubeAdi = "Tüm Şubeler";
                        try
                        {
                            (Application.Current.MainWindow as Window3)?.GuncelleAktifSubeBaslik();
                        }
                        catch { }
                    }
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şube silindi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadBranchesAsync();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private async void btnStokTransferiAc_Click(object sender, RoutedEventArgs e)
        {
            var branch = GetSelectedBranch();
            var win = new StokTransferWindow(initialBranchId: branch != null ? branch.BranchId : (int?)null);
            if (win.ShowDialog() == true)
            {
                await LoadBranchesAsync();
            }
        }

        private async void btnSubesizAktarAc_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                btnSubesizAktarAc.IsEnabled = false;
                var counts = await BranchService.GetUnassignedCountsAsync();
                txtSubesizServisSayisi.Text = $"{counts.ServiceCount} Adet";
                txtSubesizToptanciSayisi.Text = $"{counts.ToptanciCount} Adet";
                txtSubesizStokSayisi.Text = $"{counts.StockProductCount} Ürün";

                var branches = await BranchService.GetBranchesAsync();
                cmbSubesizHedefSube.ItemsSource = branches;
                if (branches != null && branches.Count > 0)
                {
                    var selected = lstSubeler.SelectedItem as BranchListItem;
                    if (selected != null && branches.Any(b => b.BranchId == selected.BranchId))
                    {
                        cmbSubesizHedefSube.SelectedValue = selected.BranchId;
                    }
                    else
                    {
                        cmbSubesizHedefSube.SelectedIndex = 0;
                    }
                }

                pnlSubesizAktarPopup.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Şubesiz kayıt bilgileri alınamadı: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                btnSubesizAktarAc.IsEnabled = true;
            }
        }

        private void btnSubesizAktarIptal_Click(object sender, RoutedEventArgs e)
        {
            pnlSubesizAktarPopup.Visibility = Visibility.Collapsed;
        }

        private async void btnSubesizAktarOnayla_Click(object sender, RoutedEventArgs e)
        {
            if (cmbSubesizHedefSube.SelectedValue == null)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen kayıtların aktarılacağı hedef şubeyi seçiniz.", "Şube Seçilmedi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int targetBranchId = Convert.ToInt32(cmbSubesizHedefSube.SelectedValue);
            var targetBranch = cmbSubesizHedefSube.SelectedItem as BranchDto;
            string branchName = targetBranch != null ? targetBranch.BranchName : $"Şube #{targetBranchId}";

            bool transferServices = chkAktarServisler.IsChecked == true;
            bool transferWholesalers = chkAktarToptancilar.IsChecked == true;
            bool transferStocks = chkAktarStoklar.IsChecked == true;

            if (!transferServices && !transferWholesalers && !transferStocks)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen aktarılacak en az bir veri türü seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"Şubesiz eski kayıtlar '{branchName}' şubesine kalıcı olarak aktarılacaktır.\nOnaylıyor musunuz?",
                "Aktarım Onayı",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                btnSubesizAktarOnayla.IsEnabled = false;
                var req = new AssignUnassignedRequestDto
                {
                    TargetBranchId = targetBranchId,
                    AssignServices = transferServices,
                    AssignToptancilar = transferWholesalers,
                    AssignStocks = transferStocks
                };

                var (success, msg) = await BranchService.AssignUnassignedRecordsAsync(req);
                if (success)
                {
                    pnlSubesizAktarPopup.Visibility = Visibility.Collapsed;
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "İşlem Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadBranchesAsync();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Aktarım Hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Aktarım sırasında hata: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnSubesizAktarOnayla.IsEnabled = true;
            }
        }

        private async void btnMerkezYap_Click(object sender, RoutedEventArgs e)
        {
            var branch = GetSelectedBranch();
            if (branch == null) return;

            if (branch.IsMerkez)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Bu şube zaten merkez şube olarak ayarlı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var r = global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                $"'{branch.BranchName}' şubesini MERKEZ ŞUBE olarak belirlemek istediğinize emin misiniz?",
                "Merkez Şube Değiştir",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (r == MessageBoxResult.Yes)
            {
                var (success, msg) = await BranchService.SetMerkezBranchAsync(branch.BranchId);
                if (success)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"'{branch.BranchName}' artık merkez şube olarak ayarlandı.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadBranchesAsync();
                }
                else
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(msg, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }
    }
}
