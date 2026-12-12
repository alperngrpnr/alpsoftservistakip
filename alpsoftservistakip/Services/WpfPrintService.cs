using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace alpsoftservistakip.Services
{
    public static class WpfPrintService
    {
        /// <summary>
        /// FlowDocument türündeki kurumsal ekstre ve belgeleri yüksek kaliteli A4 kağıt simülasyonu, 
        /// zoom desteği ve kilitlenme korumasıyla canlı önizleme penceresinde açar.
        /// </summary>
        public static void ShowFlowDocumentPreview(FlowDocument flowDoc, string documentName, string previewTitle = "BASKI VE YAZDIRMA ÖNİZLEMESİ")
        {
            if (flowDoc == null) return;

            // Aktif ana pencereyi güvenle bul
            Window activeWin = null;
            try
            {
                activeWin = Application.Current?.Windows?.OfType<Window>()?.FirstOrDefault(w => w.IsActive && w.IsVisible) 
                            ?? Application.Current?.MainWindow;
            }
            catch { }

            Window previewWindow = new Window
            {
                Title = previewTitle,
                Width = 1020,
                Height = 880,
                MinWidth = 800,
                MinHeight = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)), // Modern Koyu Slate (Tailwind 900)
                ShowInTaskbar = true
            };

            if (activeWin != null && activeWin != previewWindow)
            {
                try { previewWindow.Owner = activeWin; } catch { }
            }

            // Kapatıldığında ana pencerenin odağını garanti altına al (Kilitlenme/Freeze önleyici)
            previewWindow.Closed += (s, e) =>
            {
                try
                {
                    if (activeWin != null)
                    {
                        activeWin.IsEnabled = true;
                        activeWin.Activate();
                        activeWin.Focus();
                    }
                }
                catch { }
            };

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // TOP COMMAND TOOLBAR
            Border topBar = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#151923")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#252D3D")),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(24, 12, 24, 12)
            };

            Grid headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Başlık & Bilgi
            StackPanel titlePanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titlePanel.Children.Add(new TextBlock
            {
                Text = previewTitle,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC"))
            });
            titlePanel.Children.Add(new TextBlock
            {
                Text = "Belgeyi kontrol edebilir, fare tekerleğiyle kaydırabilir ve doğrudan yazıcıdan çıktı alabilirsiniz.",
                FontSize = 11,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(titlePanel, 0);
            headerGrid.Children.Add(titlePanel);

            // Aksiyon Butonları
            StackPanel actionPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            Button btnKapat = new Button
            {
                Content = "Kapat (Esc)",
                Height = 36,
                Padding = new Thickness(16, 0, 16, 0),
                Margin = new Thickness(0, 0, 10, 0),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#181D29")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#252D3D")),
                BorderThickness = new Thickness(1),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnKapat.Click += (s, ev) => previewWindow.Close();
            actionPanel.Children.Add(btnKapat);

            Button btnYazdir = new Button
            {
                Content = "🖨  Yazdır / Çıktı Al",
                Height = 36,
                Padding = new Thickness(22, 0, 22, 0),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026")), // Kurumsal Sarı/Altın
                BorderThickness = new Thickness(0),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#121418")),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            actionPanel.Children.Add(btnYazdir);

            Grid.SetColumn(actionPanel, 1);
            headerGrid.Children.Add(actionPanel);
            topBar.Child = headerGrid;

            Grid.SetRow(topBar, 0);
            mainGrid.Children.Add(topBar);

            // FlowDocumentScrollViewer: Tam A4 sayfa akışı, zoom ve mouse scroll desteği
            FlowDocumentScrollViewer scrollViewer = new FlowDocumentScrollViewer
            {
                Document = flowDoc,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                Foreground = Brushes.Black,
                IsSelectionEnabled = true
            };

            Grid.SetRow(scrollViewer, 1);
            mainGrid.Children.Add(scrollViewer);

            previewWindow.Content = mainGrid;

            // Esc ile hızlı kapatma
            previewWindow.PreviewKeyDown += (s, ev) =>
            {
                if (ev.Key == System.Windows.Input.Key.Escape)
                {
                    previewWindow.Close();
                }
            };

            // Yazdır Aksiyonu
            btnYazdir.Click += (s, ev) =>
            {
                try
                {
                    PrintDialog printDialog = new PrintDialog();
                    if (printDialog.ShowDialog() == true)
                    {
                        IDocumentPaginatorSource dps = flowDoc;
                        dps.DocumentPaginator.PageSize = new Size(printDialog.PrintableAreaWidth, printDialog.PrintableAreaHeight);
                        printDialog.PrintDocument(dps.DocumentPaginator, documentName);
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma işlemi başarıyla yazıcıya gönderildi.", "Yazdırıldı", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma sırasında bir sorun oluştu: " + ex.Message, "Yazdırma Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            try
            {
                previewWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Önizleme penceresi açılırken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// FrameworkElement türündeki özel fiş veya etiket tasarımlarını kağıt görünümünde açar.
        /// </summary>
        public static void ShowPrintPreview(FrameworkElement printContent, string documentName, string previewTitle = "FİŞ ÖNİZLEMESİ")
        {
            if (printContent == null) return;

            Window activeWin = null;
            try
            {
                activeWin = Application.Current?.Windows?.OfType<Window>()?.FirstOrDefault(w => w.IsActive && w.IsVisible) 
                            ?? Application.Current?.MainWindow;
            }
            catch { }

            Window previewWindow = new Window
            {
                Title = previewTitle,
                Width = 960,
                Height = 840,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                ShowInTaskbar = true
            };

            if (activeWin != null && activeWin != previewWindow)
            {
                try { previewWindow.Owner = activeWin; } catch { }
            }

            previewWindow.Closed += (s, e) =>
            {
                try
                {
                    if (activeWin != null)
                    {
                        activeWin.IsEnabled = true;
                        activeWin.Activate();
                        activeWin.Focus();
                    }
                }
                catch { }
            };

            Grid mainGrid = new Grid();
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // TOP TOOLBAR
            Border topBar = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#151923")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#252D3D")),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(24, 12, 24, 12)
            };

            Grid headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titlePanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titlePanel.Children.Add(new TextBlock
            {
                Text = previewTitle,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC"))
            });
            titlePanel.Children.Add(new TextBlock
            {
                Text = "Yazdırma düzenini kontrol edebilir ve bağlı yazıcıdan çıktı alabilirsiniz.",
                FontSize = 11,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(titlePanel, 0);
            headerGrid.Children.Add(titlePanel);

            StackPanel actionPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            Button btnKapat = new Button
            {
                Content = "Kapat (Esc)",
                Height = 36,
                Padding = new Thickness(16, 0, 16, 0),
                Margin = new Thickness(0, 0, 10, 0),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#181D29")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#252D3D")),
                BorderThickness = new Thickness(1),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8")),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnKapat.Click += (s, ev) => previewWindow.Close();
            actionPanel.Children.Add(btnKapat);

            Button btnYazdir = new Button
            {
                Content = "🖨  Yazdır / Çıktı Al",
                Height = 36,
                Padding = new Thickness(22, 0, 22, 0),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026")),
                BorderThickness = new Thickness(0),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#121418")),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            actionPanel.Children.Add(btnYazdir);

            Grid.SetColumn(actionPanel, 1);
            headerGrid.Children.Add(actionPanel);
            topBar.Child = headerGrid;

            Grid.SetRow(topBar, 0);
            mainGrid.Children.Add(topBar);

            FrameworkElement elementToShow = PrepareContent(printContent);

            Border paperSheet = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(15),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(30),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    Opacity = 0.35,
                    BlurRadius = 15,
                    ShadowDepth = 5
                },
                Child = elementToShow
            };

            ScrollViewer scrollViewer = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                Content = paperSheet
            };

            Grid.SetRow(scrollViewer, 1);
            mainGrid.Children.Add(scrollViewer);

            previewWindow.Content = mainGrid;

            previewWindow.PreviewKeyDown += (s, ev) =>
            {
                if (ev.Key == System.Windows.Input.Key.Escape)
                {
                    previewWindow.Close();
                }
            };

            btnYazdir.Click += (s, ev) =>
            {
                try
                {
                    PrintDialog printDialog = new PrintDialog();
                    if (printDialog.ShowDialog() == true)
                    {
                        printDialog.PrintVisual(elementToShow, documentName);
                        global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma işlemi başarıyla gönderildi.", "Yazdırıldı", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Yazdırma sırasında hata oluştu: " + ex.Message, "Yazdırma Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            try
            {
                previewWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage("Önizleme açılırken hata oluştu: " + ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static FrameworkElement PrepareContent(FrameworkElement source)
        {
            if (source == null) return null;

            if (source.Parent != null)
            {
                if (source.Parent is Panel p) p.Children.Remove(source);
                else if (source.Parent is ContentControl cc) cc.Content = null;
                else if (source.Parent is Decorator d) d.Child = null;
            }

            return source;
        }
    }
}
