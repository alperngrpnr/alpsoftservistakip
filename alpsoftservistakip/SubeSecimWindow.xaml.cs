using alpsoftservistakip.Models;
using alpsoftservistakip.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace alpsoftservistakip
{
    public partial class SubeSecimWindow : Window
    {
        public class BranchDisplayItem
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; }
            public string IconText { get; set; }
            public string DescriptionText { get; set; }
            public string BadgeText { get; set; }
            public string BadgeBackground { get; set; }
            public string BadgeForeground { get; set; }
        }

        public bool BranchSelected { get; private set; } = false;
        private bool _isLoginMode = false;

        public SubeSecimWindow(bool isLoginMode = false)
        {
            _isLoginMode = isLoginMode;
            InitializeComponent();
            Loaded += SubeSecimWindow_Loaded;
            lstSubeler.MouseDoubleClick += LstSubeler_MouseDoubleClick;
        }

        private async void SubeSecimWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadBranchesAsync();
        }

        private async System.Threading.Tasks.Task LoadBranchesAsync()
        {
            try
            {
                lblDurum.Text = "Şubeler yükleniyor...";
                var branches = await BranchService.GetBranchesAsync();

                var displayList = new List<BranchDisplayItem>();

                // 1. Tüm Şubeler seçeneği (Merkezi Görünüm)
                // Sadece uygulama içinden (Window3 header) çağrıldığında ve birden çok şube varsa görünür.
                // Giriş yaparken kullanıcı fiziksel bir şubede oturum açmak zorundadır (Tüm Şubeler bir şube değildir).
                if (!_isLoginMode && branches != null && branches.Count > 1)
                {
                    displayList.Add(new BranchDisplayItem
                    {
                        BranchId = 0,
                        BranchName = "Tüm Şubeler (Merkezi Görünüm)",
                        IconText = "🌐",
                        DescriptionText = "Tüm şubelerdeki servis kayıtları ve stokları ortak görüntüleyin",
                        BadgeText = "Merkezi",
                        BadgeBackground = "#1E293B",
                        BadgeForeground = "#94A3B8"
                    });
                }

                // 2. Mevcut Şubeler (Ana Merkez Şube en üstte)
                if (branches != null)
                {
                    var sortedBranches = branches.OrderByDescending(b => b.IsMerkez).ThenBy(b => b.BranchId).ToList();
                    foreach (var b in sortedBranches)
                    {
                        bool isMerkez = b.IsMerkez || b.BranchName.IndexOf("Merkez", StringComparison.OrdinalIgnoreCase) >= 0;
                        displayList.Add(new BranchDisplayItem
                        {
                            BranchId = b.BranchId,
                            BranchName = b.BranchName,
                            IconText = isMerkez ? "🏛️" : "🏢",
                            DescriptionText = isMerkez ? "Ana Merkez Şube" : $"{b.BranchName} birimi",
                            BadgeText = isMerkez ? "Ana Merkez" : "Şube",
                            BadgeBackground = isMerkez ? "#262112" : "#10281F",
                            BadgeForeground = isMerkez ? "#FFD026" : "#10B981"
                        });
                    }
                }

                lstSubeler.ItemsSource = displayList;

                // Varsayılan seçilecek şube
                BranchDisplayItem defaultItem = null;
                if (Class1.AktifSubeId > 0)
                {
                    defaultItem = displayList.FirstOrDefault(x => x.BranchId == Class1.AktifSubeId);
                }

                if (defaultItem == null)
                {
                    // Merkez şubeyi seç
                    defaultItem = displayList.FirstOrDefault(x => x.BadgeText == "Ana Merkez" && x.BranchId > 0);
                }

                if (defaultItem == null && displayList.Count > 0)
                {
                    defaultItem = displayList[0];
                }

                if (defaultItem != null)
                {
                    lstSubeler.SelectedItem = defaultItem;
                }

                lblDurum.Text = "";
            }
            catch (Exception ex)
            {
                lblDurum.Text = "Şubeler alınırken hata: " + ex.Message;
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void btnKapat_Click(object sender, RoutedEventArgs e)
        {
            BranchSelected = false;
            try { DialogResult = false; } catch { Close(); }
        }

        private void LstSubeler_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ConfirmSelection();
        }

        private void btnSec_Click(object sender, RoutedEventArgs e)
        {
            ConfirmSelection();
        }

        private void ConfirmSelection()
        {
            if (lstSubeler.SelectedItem is BranchDisplayItem item)
            {
                Class1.AktifSubeId = item.BranchId;
                Class1.AktifSubeAdi = item.BranchId == 0 ? "Tüm Şubeler" : item.BranchName;
                BranchSelected = true;
                try { DialogResult = true; } catch { Close(); }
            }
            else
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Lütfen bir şube seçin.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void txtYeniSube_Click(object sender, MouseButtonEventArgs e)
        {
            int currentCount = (lstSubeler.ItemsSource as List<BranchDisplayItem>)?.Count(x => x.BranchId > 0) ?? 0;
            int maxLimit = Class1.AktifKullanici.MaxBranches > 0 ? Class1.AktifKullanici.MaxBranches : 1;
            if (currentCount >= maxLimit)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage($"Şube limitinize ulaştınız. (Mevcut: {currentCount} / Limit: {maxLimit})\nDaha fazla şube eklemek için lütfen lisansınızı yükseltin.", "Şube Limiti Uyarısı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var win = new YeniSubeWindow();
            win.Owner = this;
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
    }
}
