using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using alpsoftservistakip;

namespace alpsoftservistakip.Helpers
{
    public static class SessionHelper
    {
        public static bool IsKickedOut = false;

        public static async Task<bool> CheckSession(HttpResponseMessage response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                string errorContent = await response.Content.ReadAsStringAsync();
                if (errorContent.Contains("SESSION_EXPIRED"))
                {
                    IsKickedOut = true;

                    global::alpsoftservistakip.Helpers.LocalizationService.ShowMessage(
                        "Oturumunuz başka bir cihazda açıldığı için bu cihazdaki oturum sonlandırıldı.\n\nLütfen tekrar giriş yapın.",
                        "Oturum Sonlandı",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        var navWin = new LoginHostWindow();
                        navWin.Show();

                        foreach (System.Windows.Window window in Application.Current.Windows)
                        {
                            if (window != navWin)
                            {
                                try { window.Close(); } catch { }
                            }
                        }
                    });

                    return true;
                }
            }
            return false;
        }
    }
}
