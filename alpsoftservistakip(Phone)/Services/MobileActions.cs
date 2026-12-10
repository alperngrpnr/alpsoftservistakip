using System.Net.Http.Headers;
using System.Text;
using alpsoftservistakip_Phone_.Controls;
using alpsoftservistakip_Phone_.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace alpsoftservistakip_Phone_.Services
{
    /// <summary>
    /// Mobil uygulama genelinde WhatsApp, telefon arama, SMS, pano ve API yardımcıları.
    /// </summary>
    public static class MobileActions
    {
        private static readonly HttpClient _waHttp = new() { Timeout = TimeSpan.FromSeconds(15) };
        private static ApiService.WhatsAppGatewayStatusDto? _cachedWaStatus;
        private static DateTime _waStatusFetchedAtUtc = DateTime.MinValue;
        private static string _waTokenSnapshot = string.Empty;

        public static void InvalidateWhatsAppCache()
        {
            _cachedWaStatus = null;
            _waStatusFetchedAtUtc = DateTime.MinValue;
            _waTokenSnapshot = string.Empty;
        }

        private static async Task<ApiService.WhatsAppGatewayStatusDto?> GetCachedWaStatusAsync()
        {
            if (string.IsNullOrWhiteSpace(AppSession.Token)) return null;

            if (_cachedWaStatus != null &&
                _waTokenSnapshot == AppSession.Token &&
                (DateTime.UtcNow - _waStatusFetchedAtUtc).TotalSeconds < (_cachedWaStatus.Connected ? 45 : 20))
            {
                return _cachedWaStatus;
            }

            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, $"{ApiService.BASE_URL}/WhatsApp/status");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AppSession.Token);
                if (AppSession.ActiveBranchId > 0)
                    req.Headers.TryAddWithoutValidation("X-Branch-Id", AppSession.ActiveBranchId.ToString());

                var res = await _waHttp.SendAsync(req);
                if (res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync();
                    var dto = JsonConvert.DeserializeObject<ApiService.WhatsAppGatewayStatusDto>(body);
                    if (dto != null)
                    {
                        _cachedWaStatus = dto;
                        _waStatusFetchedAtUtc = DateTime.UtcNow;
                        _waTokenSnapshot = AppSession.Token;
                        return dto;
                    }
                }
            }
            catch { }

            return null;
        }

        public static string FormatPhoneForWa(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return string.Empty;
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.StartsWith("0") && digits.Length == 11)
                digits = "9" + digits;
            else if (digits.Length == 10 && digits.StartsWith("5"))
                digits = "90" + digits;
            return digits;
        }

        public static async Task OpenWhatsAppAsync(string? phone, string message)
        {
            var waPhone = FormatPhoneForWa(phone);
            if (string.IsNullOrWhiteSpace(waPhone))
            {
                if (Shell.Current?.CurrentPage != null)
                    await GlassModal.AlertAsync(Shell.Current.CurrentPage, "Uyarı", "Geçerli bir telefon numarası bulunamadı.");
                return;
            }

            var status = await GetCachedWaStatusAsync();
            if (status != null && status.GatewayConfigured && status.Connected && !string.IsNullOrWhiteSpace(AppSession.Token))
            {
                try
                {
                    var json = JsonConvert.SerializeObject(new { Phone = waPhone, Message = message ?? string.Empty });
                    using var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiService.BASE_URL}/WhatsApp/send")
                    {
                        Content = new StringContent(json, Encoding.UTF8, "application/json")
                    };
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AppSession.Token);
                    if (AppSession.ActiveBranchId > 0)
                        req.Headers.TryAddWithoutValidation("X-Branch-Id", AppSession.ActiveBranchId.ToString());

                    var res = await _waHttp.SendAsync(req);
                    if (res.IsSuccessStatusCode)
                    {
                        if (Shell.Current?.CurrentPage != null)
                            await GlassModal.AlertAsync(Shell.Current.CurrentPage, "WhatsApp Gönderildi", "Mesaj şirket WhatsApp hattınız üzerinden arka planda gönderildi.");
                        return;
                    }

                    if ((int)res.StatusCode == 409)
                    {
                        InvalidateWhatsAppCache();
                    }
                    else
                    {
                        var errBody = await res.Content.ReadAsStringAsync();
                        string msg = errBody;
                        try
                        {
                            msg = JObject.Parse(errBody)["message"]?.ToString() ?? errBody;
                        }
                        catch { }

                        if (Shell.Current?.CurrentPage != null)
                            await GlassModal.AlertAsync(Shell.Current.CurrentPage, "WhatsApp Hatası", string.IsNullOrWhiteSpace(msg) ? "Mesaj gönderilemedi." : msg);
                        return;
                    }
                }
                catch { }
            }

            var url = $"https://wa.me/{waPhone}?text={Uri.EscapeDataString(message ?? string.Empty)}";
            await Launcher.Default.OpenAsync(url);
        }

        public static async Task CallPhoneAsync(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                if (Shell.Current?.CurrentPage != null)
                    await GlassModal.AlertAsync(Shell.Current.CurrentPage, "Uyarı", "Telefon numarası bulunamadı.");
                return;
            }
            var digits = new string(phone.Where(c => char.IsDigit(c) || c == '+').ToArray());
            if (PhoneDialer.Default.IsSupported)
                PhoneDialer.Default.Open(digits);
            else
                await Launcher.Default.OpenAsync($"tel:{digits}");
        }

        public static async Task CopyTextAsync(string text, string label = "Metin")
        {
            await Clipboard.Default.SetTextAsync(text);
            if (Shell.Current?.CurrentPage != null)
                await GlassModal.AlertAsync(Shell.Current.CurrentPage, "Kopyalandı", $"{label} panoya kopyalandı.");
        }
    }
}
