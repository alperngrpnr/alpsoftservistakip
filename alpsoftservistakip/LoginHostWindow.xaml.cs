using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace alpsoftservistakip
{
    public partial class LoginHostWindow : Window
    {
        public bool IsTransitioningToMainWindow = false;

        public LoginHostWindow()
        {
            InitializeComponent();
            UpdateHostLangPills();
        }

        private void UpdateHostLangPills()
        {
            if (btnHostLangTr == null || btnHostLangEn == null || btnHostLangDe == null || btnHostLangSq == null || btnHostLangPl == null) return;
            string cur = Helpers.LocalizationService.CurrentLang;
            Action<Button, bool> style = (btn, active) =>
            {
                btn.Background = active ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD026")) : Brushes.Transparent;
                btn.Foreground = active ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#94A3B8"));
            };
            style(btnHostLangTr, cur == "tr");
            style(btnHostLangEn, cur == "en");
            style(btnHostLangDe, cur == "de");
            style(btnHostLangSq, cur == "sq");
            style(btnHostLangPl, cur == "pl");
        }

        private void BtnHostLang_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            string lang = btn?.Tag as string;
            if (!string.IsNullOrWhiteSpace(lang))
            {
                Helpers.LocalizationService.SetLanguage(lang);
                UpdateHostLangPills();
            }
        }

        private void Border_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            IsTransitioningToMainWindow = false;
            try { Close(); } catch { Environment.Exit(0); }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (!IsTransitioningToMainWindow)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try { Application.Current?.Shutdown(); } catch { }
                    Environment.Exit(0);
                }));
            }
        }
    }
}
