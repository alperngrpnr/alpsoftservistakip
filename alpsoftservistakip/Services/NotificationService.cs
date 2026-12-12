using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using alpsoftservistakip.Helpers;
using alpsoftservistakip.Models;

namespace alpsoftservistakip.Services
{
    public enum NotificationTemplateType
    {
        Kabul,
        FiyatOnay,
        Tamamlandi,
        TeslimEdildi,
        Ozel
    }

    public class NotificationContext
    {
        public int KayitId { get; set; } = 0;
        public string MusteriAdi { get; set; } = "";
        public string Telefon { get; set; } = "";
        public string Cihaz { get; set; } = "";
        public string ServisNo { get; set; } = "";
        public string Ariza { get; set; } = "";
        public string YapilanIslem { get; set; } = "";
        public string Tutar { get; set; } = "";
        public string Durum { get; set; } = "";
        public string FirmaAdi { get; set; } = "";
        public string FirmaTelefon { get; set; } = "";
        public string TakipUrl { get; set; } = "";
        public string GoogleReviewUrl { get; set; } = "";
    }

    public static class NotificationService
    {
        public static string NormalizePhone(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

            string digits = new string(raw.Where(char.IsDigit).ToArray());
            while (digits.StartsWith("0")) digits = digits.Substring(1);
            if (digits.StartsWith("90")) return digits;
            if (digits.Length == 10) return "90" + digits;
            return digits;
        }

        public static string FormatDisplayPhone(string raw)
        {
            string digits = new string((raw ?? "").Where(char.IsDigit).ToArray());
            if (digits.StartsWith("90")) digits = digits.Substring(2);
            while (digits.StartsWith("0")) digits = digits.Substring(1);

            if (digits.Length == 10)
            {
                return $"0{digits.Substring(0, 3)} {digits.Substring(3, 3)} {digits.Substring(6, 2)} {digits.Substring(8, 2)}";
            }
            return raw;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private const int SW_RESTORE = 9;
        private const byte VK_RETURN = 0x0D;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        /// <summary>
        /// Bilgisayarda WhatsApp Masaüstü uygulamasının (Microsoft Store UWP/MSIX veya Win32) yüklü olup olmadığını denetler.
        /// </summary>
        public static bool IsWhatsAppDesktopInstalled()
        {
            try
            {
                var running = Process.GetProcessesByName("WhatsApp");
                if (running != null && running.Length > 0) return true;
            }
            catch { }

            try
            {
                using (var key = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey("whatsapp"))
                {
                    if (key != null) return true;
                }
            }
            catch { }

            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\whatsapp"))
                {
                    if (key != null) return true;
                }
            }
            catch { }

            try
            {
                using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Classes\whatsapp"))
                {
                    if (key != null) return true;
                }
            }
            catch { }

            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string packagesDir = System.IO.Path.Combine(localApp, "Packages");
                if (System.IO.Directory.Exists(packagesDir))
                {
                    var storeDirs = System.IO.Directory.GetDirectories(packagesDir, "*WhatsAppDesktop*");
                    if (storeDirs != null && storeDirs.Length > 0) return true;
                }

                if (System.IO.File.Exists(System.IO.Path.Combine(localApp, @"Microsoft\WindowsApps\WhatsApp.exe"))) return true;
                if (System.IO.File.Exists(System.IO.Path.Combine(localApp, @"WhatsApp\WhatsApp.exe"))) return true;
                if (System.IO.File.Exists(@"C:\Program Files\WhatsApp\WhatsApp.exe")) return true;
                if (System.IO.File.Exists(@"C:\Program Files (x86)\WhatsApp\WhatsApp.exe")) return true;
            }
            catch { }

            return false;
        }

        public class WhatsAppGatewayStatusDto
        {
            public bool GatewayConfigured { get; set; }
            public bool Connected { get; set; }
            public string State { get; set; } = "close";
            public string InstanceName { get; set; } = "";
            public string PhoneNumber { get; set; } = "";
            public string ProfileName { get; set; } = "";
            public string Message { get; set; } = "";
        }

        public class WhatsAppConnectQrDto
        {
            public bool Connected { get; set; }
            public string State { get; set; } = "close";
            public string InstanceName { get; set; } = "";
            public string QrBase64 { get; set; } = "";
            public string PairingCode { get; set; } = "";
            public string Message { get; set; } = "";
        }

        public class WhatsAppSendResult
        {
            public bool Success { get; set; }
            public bool SentViaServer { get; set; }
            public string ErrorMessage { get; set; } = "";
        }

        private static WhatsAppGatewayStatusDto _cachedWaStatus;
        private static DateTime _waStatusFetchedAtUtc = DateTime.MinValue;
        private static string _waStatusTokenSnapshot = "";

        public static void InvalidateWhatsAppStatusCache()
        {
            _cachedWaStatus = null;
            _waStatusFetchedAtUtc = DateTime.MinValue;
            _waStatusTokenSnapshot = "";
        }

        public static async Task<WhatsAppGatewayStatusDto> GetWhatsAppStatusAsync(bool forceRefresh = false)
        {
            if (string.IsNullOrWhiteSpace(Class1.JwtToken))
            {
                return new WhatsAppGatewayStatusDto { GatewayConfigured = false, Connected = false, State = "unauthenticated" };
            }

            if (!forceRefresh &&
                _cachedWaStatus != null &&
                _waStatusTokenSnapshot == Class1.JwtToken &&
                (DateTime.UtcNow - _waStatusFetchedAtUtc).TotalSeconds < (_cachedWaStatus.Connected ? 45 : 20))
            {
                return _cachedWaStatus;
            }

            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    client.Timeout = TimeSpan.FromSeconds(10);

                    var res = await client.GetAsync("WhatsApp/status");
                    if (res.IsSuccessStatusCode)
                    {
                        string json = await res.Content.ReadAsStringAsync();
                        var dto = JsonConvert.DeserializeObject<WhatsAppGatewayStatusDto>(json) ?? new WhatsAppGatewayStatusDto();
                        _cachedWaStatus = dto;
                        _waStatusFetchedAtUtc = DateTime.UtcNow;
                        _waStatusTokenSnapshot = Class1.JwtToken;
                        return dto;
                    }
                }
            }
            catch { }

            return new WhatsAppGatewayStatusDto { GatewayConfigured = false, Connected = false, State = "error" };
        }

        public static async Task<WhatsAppConnectQrDto> ConnectWhatsAppQrAsync()
        {
            InvalidateWhatsAppStatusCache();
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    client.Timeout = TimeSpan.FromSeconds(25);

                    var res = await client.PostAsync("WhatsApp/connect", new StringContent("{}", Encoding.UTF8, "application/json"));
                    string json = await res.Content.ReadAsStringAsync();
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        var dto = JsonConvert.DeserializeObject<WhatsAppConnectQrDto>(json);
                        if (dto != null) return dto;
                    }
                    return new WhatsAppConnectQrDto { Message = $"Sunucu yanıtı ({(int)res.StatusCode})" };
                }
            }
            catch (Exception ex)
            {
                return new WhatsAppConnectQrDto { Message = ex.Message };
            }
        }

        public static async Task<(bool Success, string Message)> DisconnectWhatsAppAsync()
        {
            InvalidateWhatsAppStatusCache();
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    client.Timeout = TimeSpan.FromSeconds(15);

                    var res = await client.PostAsync("WhatsApp/disconnect", new StringContent("{}", Encoding.UTF8, "application/json"));
                    string body = await res.Content.ReadAsStringAsync();
                    if (res.IsSuccessStatusCode)
                    {
                        return (true, "WhatsApp bağlantısı kesildi.");
                    }
                    return (false, string.IsNullOrWhiteSpace(body) ? "Bağlantı kesilemedi." : body);
                }
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public static async Task<(bool Success, string Message)> SendWhatsAppTestAsync(string rawPhone)
        {
            string norm = NormalizePhone(rawPhone);
            if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
            {
                return (false, "Geçersiz telefon numarası.");
            }

            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                    client.Timeout = TimeSpan.FromSeconds(20);

                    string json = JsonConvert.SerializeObject(new { Phone = norm });
                    var res = await client.PostAsync("WhatsApp/test", new StringContent(json, Encoding.UTF8, "application/json"));
                    string body = await res.Content.ReadAsStringAsync();
                    if (res.IsSuccessStatusCode)
                    {
                        return (true, "Test mesajı sunucu WhatsApp köprüsü üzerinden gönderildi.");
                    }
                    try
                    {
                        var errObj = Newtonsoft.Json.Linq.JObject.Parse(body);
                        string msg = errObj["message"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(msg)) return (false, msg);
                    }
                    catch { }
                    return (false, string.IsNullOrWhiteSpace(body) ? "Test mesajı gönderilemedi." : body);
                }
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public static async Task<WhatsAppSendResult> SendWhatsAppSmartAsync(string rawPhone, string message)
        {
            string norm = NormalizePhone(rawPhone);
            if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
            {
                return new WhatsAppSendResult { Success = false, SentViaServer = false, ErrorMessage = "Geçersiz telefon numarası." };
            }

            var status = await GetWhatsAppStatusAsync();
            if (status != null && status.GatewayConfigured && status.Connected)
            {
                try
                {
                    using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.BaseAddress = new Uri(ApiConfig.Api + "/");
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        client.Timeout = TimeSpan.FromSeconds(20);

                        string json = JsonConvert.SerializeObject(new { Phone = norm, Message = message ?? "" });
                        var res = await client.PostAsync("WhatsApp/send", new StringContent(json, Encoding.UTF8, "application/json"));
                        if (res.IsSuccessStatusCode)
                        {
                            return new WhatsAppSendResult { Success = true, SentViaServer = true };
                        }

                        if ((int)res.StatusCode == 409)
                        {
                            // Oturum sunucuda kopmuş -> önbelleği temizle ve yerel WhatsApp'a düş
                            InvalidateWhatsAppStatusCache();
                        }
                        else
                        {
                            string body = await res.Content.ReadAsStringAsync();
                            string msg = body;
                            try
                            {
                                msg = Newtonsoft.Json.Linq.JObject.Parse(body)["message"]?.ToString() ?? body;
                            }
                            catch { }
                            return new WhatsAppSendResult { Success = false, SentViaServer = false, ErrorMessage = msg };
                        }
                    }
                }
                catch { }
            }

            bool ok = SendWhatsApp(rawPhone, message, out string localErr);
            return new WhatsAppSendResult { Success = ok, SentViaServer = false, ErrorMessage = localErr };
        }

        public static async Task<WhatsAppSendResult> SendWhatsAppMediaSmartAsync(string rawPhone, string filePath, string caption = "")
        {
            string norm = NormalizePhone(rawPhone);
            if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
            {
                return new WhatsAppSendResult { Success = false, SentViaServer = false, ErrorMessage = "Geçersiz telefon numarası." };
            }

            if (string.IsNullOrWhiteSpace(filePath) || !System.IO.File.Exists(filePath))
            {
                return new WhatsAppSendResult { Success = false, SentViaServer = false, ErrorMessage = "Gönderilecek dosya bulunamadı." };
            }

            var status = await GetWhatsAppStatusAsync();
            if (status != null && status.GatewayConfigured && status.Connected)
            {
                try
                {
                    byte[] fileBytes = System.IO.File.ReadAllBytes(filePath);
                    string b64 = Convert.ToBase64String(fileBytes);
                    string fileName = System.IO.Path.GetFileName(filePath);
                    string ext = System.IO.Path.GetExtension(fileName)?.ToLowerInvariant() ?? "";
                    string mime = ext == ".pdf" ? "application/pdf" :
                                  ext == ".png" ? "image/png" :
                                  (ext == ".jpg" || ext == ".jpeg") ? "image/jpeg" : "application/octet-stream";

                    using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                    {
                        client.BaseAddress = new Uri(ApiConfig.Api + "/");
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);
                        client.Timeout = TimeSpan.FromSeconds(30);

                        var payload = new
                        {
                            Phone = norm,
                            Caption = caption ?? "",
                            FileName = fileName,
                            MimeType = mime,
                            MediaBase64 = b64
                        };
                        string json = JsonConvert.SerializeObject(payload);
                        var res = await client.PostAsync("WhatsApp/send-media", new StringContent(json, Encoding.UTF8, "application/json"));
                        if (res.IsSuccessStatusCode)
                        {
                            return new WhatsAppSendResult { Success = true, SentViaServer = true };
                        }

                        if ((int)res.StatusCode == 409)
                        {
                            InvalidateWhatsAppStatusCache();
                        }
                        else
                        {
                            string body = await res.Content.ReadAsStringAsync();
                            string msg = body;
                            try
                            {
                                msg = Newtonsoft.Json.Linq.JObject.Parse(body)["message"]?.ToString() ?? body;
                            }
                            catch { }
                            return new WhatsAppSendResult { Success = false, SentViaServer = false, ErrorMessage = msg };
                        }
                    }
                }
                catch { }
            }

            bool ok = PdfExportService.SendPdfViaWhatsApp(rawPhone, filePath, out string localErr);
            return new WhatsAppSendResult { Success = ok, SentViaServer = false, ErrorMessage = localErr };
        }

        public static bool SendWhatsApp(string rawPhone, string message, out string error)
        {
            error = string.Empty;
            try
            {
                string norm = NormalizePhone(rawPhone);
                if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
                {
                    error = "Geçersiz telefon numarası.";
                    return false;
                }

                string encoded = Uri.EscapeDataString(message ?? "");
                string desktopUri = $"whatsapp://send?phone={norm}&text={encoded}";
                bool desktopInstalled = IsWhatsAppDesktopInstalled();

                // Öncelik her zaman doğrudan WhatsApp Masaüstü Uygulaması (whatsapp:// protokolü)
                // PC'de WhatsApp yüklüyse tarayıcıyı (internet sayfasını) KESİNLİKLE açmaz, direkt uygulamayı açar!
                try
                {
                    Process.Start(new ProcessStartInfo(desktopUri) { UseShellExecute = true });
                    return true;
                }
                catch (Exception exDesktop)
                {
                    if (desktopInstalled)
                    {
                        // Uygulama yüklü ama protokol tetiklenemediyse doğrudan WhatsApp.exe üzerinden çalıştırmayı dene
                        try
                        {
                            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                            string waExe = System.IO.Path.Combine(localApp, @"Microsoft\WindowsApps\WhatsApp.exe");
                            if (!System.IO.File.Exists(waExe))
                                waExe = System.IO.Path.Combine(localApp, @"WhatsApp\WhatsApp.exe");

                            if (System.IO.File.Exists(waExe))
                            {
                                Process.Start(new ProcessStartInfo(waExe, desktopUri) { UseShellExecute = true });
                                return true;
                            }
                        }
                        catch { }

                        error = "WhatsApp Masaüstü uygulaması açılamadı: " + exDesktop.Message;
                        return false;
                    }

                    // Yalnızca bilgisayarda WhatsApp Masaüstü uygulaması HİÇ YÜKLÜ DEĞİLSE Web'e yönlendir
                    try
                    {
                        string webUrl = $"https://web.whatsapp.com/send?phone={norm}&text={encoded}";
                        Process.Start(new ProcessStartInfo(webUrl) { UseShellExecute = true });
                        return true;
                    }
                    catch (Exception exWeb)
                    {
                        error = exWeb.Message;
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Toplu mesaj gönderiminde WhatsApp Masaüstü penceresini öne getirip otomatik Enter tuşuna basar.
        /// </summary>
        public static async Task TryFocusAndSendEnterToWhatsAppAsync(int waitMs = 2400)
        {
            try
            {
                await Task.Delay(waitMs);
                var procs = Process.GetProcessesByName("WhatsApp");
                IntPtr targetHwnd = IntPtr.Zero;
                if (procs != null)
                {
                    foreach (var p in procs)
                    {
                        try
                        {
                            if (p.MainWindowHandle != IntPtr.Zero)
                            {
                                targetHwnd = p.MainWindowHandle;
                                break;
                            }
                        }
                        catch { }
                    }
                }

                if (targetHwnd != IntPtr.Zero)
                {
                    ShowWindow(targetHwnd, SW_RESTORE);
                    SetForegroundWindow(targetHwnd);
                    await Task.Delay(350);
                }

                keybd_event(VK_RETURN, 0, 0, UIntPtr.Zero);
                await Task.Delay(60);
                keybd_event(VK_RETURN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            catch { }
        }

        public static async Task<(bool success, string message)> SendSmsAsync(string rawPhone, string message)
        {
            try
            {
                string norm = NormalizePhone(rawPhone);
                if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
                {
                    return (false, "Geçersiz telefon numarası.");
                }

                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var req = new SendSmsRequestDto
                    {
                        Phone = norm,
                        Message = message
                    };

                    string json = JsonConvert.SerializeObject(req);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var res = await client.PostAsync("Settings/send-sms", content);
                    string respBody = await res.Content.ReadAsStringAsync();

                    try
                    {
                        var resObj = JsonConvert.DeserializeObject<dynamic>(respBody);
                        string userMsg = resObj?.message?.ToString() ?? respBody;
                        bool success = res.IsSuccessStatusCode && (resObj?.success == null || (bool)resObj.success);
                        return (success, userMsg);
                    }
                    catch
                    {
                        return (res.IsSuccessStatusCode, respBody);
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, "Hata: " + ex.Message);
            }
        }

        public static async Task<SmsSettingsDto> GetSmsSettingsAsync()
        {
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var res = await client.GetAsync("Settings/sms");
                    if (res.IsSuccessStatusCode)
                    {
                        string json = await res.Content.ReadAsStringAsync();
                        return JsonConvert.DeserializeObject<SmsSettingsDto>(json) ?? new SmsSettingsDto();
                    }
                }
            }
            catch { }
            return new SmsSettingsDto();
        }

        public static async Task<bool> SaveSmsSettingsAsync(SmsSettingsDto dto)
        {
            try
            {
                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    string json = JsonConvert.SerializeObject(dto);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var res = await client.PutAsync("Settings/sms", content);
                    return res.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }

        public static string GetGecerliFirmaAdi()
        {
            try
            {
                // 1. Ayarlardan kaydedilmiş firma adı
                var settings = PatronRaporSettings.Load();
                if (!string.IsNullOrWhiteSpace(settings?.FirmaAdi))
                    return settings.FirmaAdi.Trim();

                // 2. Oturum açmış kullanıcının şirket adı
                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.SirketAdi))
                    return Class1.AktifKullanici.SirketAdi.Trim();

                // 3. Kullanıcı ad soyad
                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.AdSoyad))
                    return Class1.AktifKullanici.AdSoyad.Trim();
            }
            catch { }

            return "TEKNİK SERVİS";
        }

        public static string GetGecerliFirmaTelefon()
        {
            try
            {
                var settings = PatronRaporSettings.Load();
                if (!string.IsNullOrWhiteSpace(settings?.FirmaTelefon))
                    return settings.FirmaTelefon.Trim();

                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.SirketTelefon))
                    return Class1.AktifKullanici.SirketTelefon.Trim();

                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.Telefon))
                    return Class1.AktifKullanici.Telefon.Trim();
            }
            catch { }

            return string.Empty;
        }

        public static string GetGecerliFirmaAdres()
        {
            try
            {
                var settings = PatronRaporSettings.Load();
                if (!string.IsNullOrWhiteSpace(settings?.FirmaAdres))
                    return settings.FirmaAdres.Trim();

                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.SirketAdres))
                    return Class1.AktifKullanici.SirketAdres.Trim();
            }
            catch { }

            return string.Empty;
        }

        public static (string VergiDairesi, string VergiNo) GetGecerliVergiBilgisi()
        {
            string vd = "";
            string vn = "";
            try
            {
                var settings = PatronRaporSettings.Load();
                vd = settings?.VergiDairesi ?? "";
                vn = settings?.VergiNo ?? "";

                if (string.IsNullOrWhiteSpace(vd) && !string.IsNullOrWhiteSpace(Class1.AktifKullanici?.VergiDairesi))
                    vd = Class1.AktifKullanici.VergiDairesi;

                if (string.IsNullOrWhiteSpace(vn) && !string.IsNullOrWhiteSpace(Class1.AktifKullanici?.VergiNo))
                    vn = Class1.AktifKullanici.VergiNo;
            }
            catch { }

            return (vd.Trim(), vn.Trim());
        }

        public static string GetGecerliEmail()
        {
            try
            {
                var settings = PatronRaporSettings.Load();
                if (!string.IsNullOrWhiteSpace(settings?.FirmaEmail))
                    return settings.FirmaEmail.Trim();

                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.Email))
                    return Class1.AktifKullanici.Email.Trim();
            }
            catch { }

            return string.Empty;
        }

        public static string GetGecerliIban()
        {
            try
            {
                var settings = PatronRaporSettings.Load();
                if (!string.IsNullOrWhiteSpace(settings?.FirmaIban))
                    return settings.FirmaIban.Trim();

                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.Iban))
                    return Class1.AktifKullanici.Iban.Trim();
            }
            catch { }

            return string.Empty;
        }

        public static string GetGecerliGoogleYorumUrl()
        {
            try
            {
                var settings = PatronRaporSettings.Load();
                if (!string.IsNullOrWhiteSpace(settings?.GoogleYorumUrl))
                    return settings.GoogleYorumUrl.Trim();

                if (!string.IsNullOrWhiteSpace(Class1.AktifKullanici?.GoogleYorumUrl))
                    return Class1.AktifKullanici.GoogleYorumUrl.Trim();
            }
            catch { }

            return string.Empty;
        }

        public static string GenerateMessage(NotificationTemplateType type, NotificationContext ctx)
        {
            string firma = !string.IsNullOrWhiteSpace(ctx.FirmaAdi) ? ctx.FirmaAdi.Trim() : GetGecerliFirmaAdi();
            string telKullan = !string.IsNullOrWhiteSpace(ctx.FirmaTelefon) ? ctx.FirmaTelefon.Trim() : GetGecerliFirmaTelefon();
            string tel = !string.IsNullOrWhiteSpace(telKullan) ? $"\nİletişim: {telKullan}" : "";
            string musteri = !string.IsNullOrWhiteSpace(ctx.MusteriAdi) ? ctx.MusteriAdi.Trim() : "Değerli Müşterimiz";
            string cihaz = !string.IsNullOrWhiteSpace(ctx.Cihaz) ? ctx.Cihaz.Trim() : "cihazınız";
            string srvNo = !string.IsNullOrWhiteSpace(ctx.ServisNo) ? $"({ctx.ServisNo}) " : "";

            string takipLink = !string.IsNullOrWhiteSpace(ctx.TakipUrl)
                ? ctx.TakipUrl
                : (!string.IsNullOrWhiteSpace(ctx.ServisNo) ? ApiConfig.GetTakipUrl(ctx.ServisNo) : "");
            string takipBilgi = !string.IsNullOrWhiteSpace(takipLink) ? $"\n📱 Canlı Takip: {takipLink}" : "";

            string googleUrl = !string.IsNullOrWhiteSpace(ctx.GoogleReviewUrl) ? ctx.GoogleReviewUrl.Trim() : GetGecerliGoogleYorumUrl();
            string googleYorum = !string.IsNullOrWhiteSpace(googleUrl)
                ? $"\n\n⭐ Hizmetimizden memnun kaldıysanız Google'da bizi 5 yıldızla değerlendirerek destek olur musunuz? 👇\n{googleUrl}"
                : "";

            switch (type)
            {
                case NotificationTemplateType.Kabul:
                    return $"Sayın {musteri}, {cihaz} {srvNo}servisimize kabul edilmiştir. Cihazınız sırasıyla inceleme ve test sürecine alınacaktır.{takipBilgi}\n{firma}{tel}";

                case NotificationTemplateType.FiyatOnay:
                    string tutarStr = !string.IsNullOrWhiteSpace(ctx.Tutar) ? ctx.Tutar : "belirlenen tutar";
                    string arizaStr = !string.IsNullOrWhiteSpace(ctx.Ariza) ? $"Arıza: {ctx.Ariza}\n" : "";
                    string onayLink = !string.IsNullOrWhiteSpace(ctx.ServisNo)
                        ? ApiConfig.GetFiyatOnayUrl(ctx.ServisNo)
                        : (ctx.KayitId > 0 ? ApiConfig.GetFiyatOnayUrl(ctx.KayitId) : takipLink);
                    string onayBilgi = !string.IsNullOrWhiteSpace(onayLink) ? $"\n✅ Fiyat Onayı Verme Ekranı: {onayLink}" : takipBilgi;
                    return $"Sayın {musteri}, {cihaz} {srvNo}cihazınızın incelemesi tamamlanmıştır.\n{arizaStr}Tahmini Onarım Bedeli: {tutarStr}\nİşleme devam edilmesi için aşağıdaki bağlantıdan onayınızı rica ederiz.{onayBilgi}\n{firma}{tel}";

                case NotificationTemplateType.Tamamlandi:
                    string tutarBilgi = !string.IsNullOrWhiteSpace(ctx.Tutar) ? $"\nÖdenecek Tutar: {ctx.Tutar}" : "";
                    string islemBilgi = !string.IsNullOrWhiteSpace(ctx.YapilanIslem) ? $"\nYapılan İşlem: {ctx.YapilanIslem}" : "";
                    return $"Sayın {musteri}, {cihaz} {srvNo}cihazınızın tamir ve test işlemleri başarıyla tamamlanmıştır!{islemBilgi} Cihazınızı servisimizden teslim alabilirsiniz.{tutarBilgi}{takipBilgi}{googleYorum}\n{firma}{tel}";

                case NotificationTemplateType.TeslimEdildi:
                    return $"Sayın {musteri}, {cihaz} {srvNo}cihazınız tarafınıza teslim edilmiştir. {firma} olarak bizi tercih ettiğiniz için teşekkür eder, sağlıklı günler dileriz.{googleYorum}\n{firma}{tel}";

                case NotificationTemplateType.Ozel:
                default:
                    return $"Sayın {musteri}, {cihaz} cihazınız hakkında bilgilendirme: {takipBilgi}{googleYorum}\n\n{firma}{tel}";
            }
        }

        public static async Task<(bool success, string message)> SendGunSonuRaporuAsync(string rawPhone = null)
        {
            try
            {
                var settings = PatronRaporSettings.Load();
                string targetPhone = !string.IsNullOrWhiteSpace(rawPhone) ? rawPhone : settings.PatronTelefon;
                if (string.IsNullOrWhiteSpace(targetPhone))
                {
                    return (false, "Patron telefon numarası tanımlanmamış. Lütfen Ayarlar ekranından numara giriniz.");
                }

                using (var client = global::alpsoftservistakip.Services.ApiClientFactory.Create())
                {
                    client.BaseAddress = new Uri(ApiConfig.Api + "/");
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Class1.JwtToken);

                    var res = await client.GetAsync("Muhasebe/gun-sonu-patron-ozet");
                    if (!res.IsSuccessStatusCode)
                    {
                        return (false, "API'den gün sonu verileri alınamadı: " + res.StatusCode);
                    }

                    string json = await res.Content.ReadAsStringAsync();
                    dynamic data = JsonConvert.DeserializeObject(json);
                    if (data == null)
                    {
                        return (false, "Rapor verisi çözümlenemedi.");
                    }

                    return await SendGunSonuPdfFromApiDataAsync(targetPhone, data);
                }
            }
            catch (Exception ex)
            {
                return (false, "Hata: " + ex.Message);
            }
        }

        public static async Task<(bool success, string message)> SendGunSonuPdfFromApiDataAsync(string rawPhone, dynamic data)
        {
            if (data == null)
                return (false, "Rapor verisi boş.");

            DateTime tarih = DateTime.Today;
            try
            {
                if (data.tarih != null) tarih = Convert.ToDateTime(data.tarih);
            }
            catch { }

            int gelen = 0, teslim = 0, onay = 0;
            decimal ciro = 0, nakit = 0, kart = 0, diger = 0, parcaMaliyeti = 0, gider = 0, netKasaArtisi = 0, netKar = 0, toplamKasa = 0;
            try { gelen = data.gelenCihaz != null ? Convert.ToInt32(data.gelenCihaz) : 0; } catch { }
            try { teslim = data.teslimEdilenCihaz != null ? Convert.ToInt32(data.teslimEdilenCihaz) : 0; } catch { }
            try { onay = data.onayBekleyenCihaz != null ? Convert.ToInt32(data.onayBekleyenCihaz) : 0; } catch { }
            try { ciro = data.gunlukGelir != null ? Convert.ToDecimal(data.gunlukGelir) : 0m; } catch { }
            try { nakit = data.nakitGelir != null ? Convert.ToDecimal(data.nakitGelir) : 0m; } catch { }
            try { kart = data.kartGelir != null ? Convert.ToDecimal(data.kartGelir) : 0m; } catch { }
            try { diger = data.digerGelir != null ? Convert.ToDecimal(data.digerGelir) : 0m; } catch { }
            try { parcaMaliyeti = data.parcaMaliyeti != null ? Convert.ToDecimal(data.parcaMaliyeti) : 0m; } catch { }
            try { gider = data.gunlukGider != null ? Convert.ToDecimal(data.gunlukGider) : 0m; } catch { }
            try { netKasaArtisi = data.netKasaArtisi != null ? Convert.ToDecimal(data.netKasaArtisi) : (ciro - gider); } catch { netKasaArtisi = ciro - gider; }
            try { netKar = data.netKar != null ? Convert.ToDecimal(data.netKar) : (data.netKazanc != null ? Convert.ToDecimal(data.netKazanc) : (ciro - parcaMaliyeti - gider)); } catch { netKar = ciro - parcaMaliyeti - gider; }
            try { toplamKasa = data.toplamKasa != null ? Convert.ToDecimal(data.toplamKasa) : 0m; } catch { }

            string firma = GetGecerliFirmaAdi();
            string pdfPath = PdfExportService.GenerateGunSonuPdf(
                tarih, gelen, teslim, onay,
                ciro, nakit, kart, diger, parcaMaliyeti, gider, netKasaArtisi, netKar, toplamKasa,
                sirketAdi: firma,
                sirketTelefon: GetGecerliFirmaTelefon());

            string caption = $"📊 *{firma} - Gün Sonu Raporu ({tarih:dd.MM.yyyy})*\n" +
                             $"Giren Ciro: {ciro:N2} ₺ | Maliyet: {parcaMaliyeti:N2} ₺ | Gider: {gider:N2} ₺\n" +
                             $"Net Kasa Artışı: {netKasaArtisi:N2} ₺ | *Gerçek Net Kâr: {netKar:N2} ₺*\n" +
                             $"Kabul: {gelen} | Teslim: {teslim} Cihaz";

            var waRes = await SendWhatsAppMediaSmartAsync(rawPhone, pdfPath, caption);
            if (!waRes.Success)
            {
                return (false, "WhatsApp PDF gönderilemedi: " + waRes.ErrorMessage);
            }
            return (true, waRes.SentViaServer
                ? "Gün sonu raporu PDF olarak şirket WhatsApp köprüsü üzerinden gönderildi."
                : "Gün sonu raporu PDF olarak oluşturuldu ve panoya kopyalandı; WhatsApp'ta Ctrl+V ile gönderebilirsiniz.");
        }

        /// <summary>
        /// Vadesi gelen, geçen veya açık olan veresiye borcu için müşteriye WhatsApp üzerinden hatırlatma mesajı açar.
        public static bool SendVeresiyeHatirlatmaWhatsApp(string rawPhone, string customerName, decimal kalanBorc, DateTime? dueDate, out string error)
        {
            return SendVeresiyeHatirlatmaWhatsApp(rawPhone, customerName, kalanBorc, dueDate, null, out error);
        }

        private static string BuildVeresiyeHatirlatmaMesaji(string customerName, decimal kalanBorc, DateTime? dueDate, string aciklama)
        {
            string musteri = !string.IsNullOrWhiteSpace(customerName) ? customerName.Trim() : "Değerli Müşterimiz";
            string tutarStr = kalanBorc.ToString("N2", new System.Globalization.CultureInfo("tr-TR")) + " ₺";

            string firma = GetGecerliFirmaAdi();
            string gecerliTel = GetGecerliFirmaTelefon();
            string firmaTel = !string.IsNullOrWhiteSpace(gecerliTel) ? $"\nİletişim: {gecerliTel}" : "";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Sayın *{musteri}*,");
            sb.AppendLine();

            string aciklamaStr = !string.IsNullOrWhiteSpace(aciklama) ? $" ({aciklama.Trim()})" : "";

            if (dueDate.HasValue)
            {
                DateTime vade = dueDate.Value.Date;
                DateTime bugun = DateTime.Today;

                if (vade < bugun)
                {
                    int gecenGun = (int)(bugun - vade).TotalDays;
                    sb.AppendLine($"Sistemimizde kayıtlı olan{aciklamaStr} *{tutarStr}* tutarındaki veresiye borcunuzun son ödeme tarihi (*{vade:dd.MM.yyyy}*), üzerinden *{gecenGun} gün* geçmiştir.");
                    sb.AppendLine();
                    sb.AppendLine("Ödemenizi en kısa sürede gerçekleştirmenizi rica eder, anlayışınız için teşekkür ederiz.");
                }
                else if (vade == bugun)
                {
                    sb.AppendLine($"Sistemimizde kayıtlı olan{aciklamaStr} *{tutarStr}* tutarındaki veresiye borcunuzun son ödeme tarihi *BUGÜNDÜR* (*{vade:dd.MM.yyyy}*).");
                    sb.AppendLine();
                    sb.AppendLine("Ödemenizi gün içerisinde yapmanızı rica eder, iyi çalışmalar dileriz.");
                }
                else
                {
                    int kalanGun = (int)(vade - bugun).TotalDays;
                    sb.AppendLine($"Sistemimizde kayıtlı olan{aciklamaStr} *{tutarStr}* tutarındaki veresiye borcunuzun son ödeme tarihi *{vade:dd.MM.yyyy}*'dir (Kalan süre: *{kalanGun} gün*).");
                    sb.AppendLine();
                    sb.AppendLine("Hatırlatma amacıyla bilgilerinize sunar, hayırlı işler dileriz.");
                }
            }
            else
            {
                sb.AppendLine($"Sistemimizde kayıtlı olan{aciklamaStr} *{tutarStr}* tutarındaki açık veresiye borcunuzu hatırlatmak isteriz.");
                sb.AppendLine();
                sb.AppendLine("Bilgilerinize sunar, hayırlı ve bereketli işler dileriz.");
            }

            string gecerliIban = GetGecerliIban();
            if (!string.IsNullOrWhiteSpace(gecerliIban))
            {
                sb.AppendLine();
                sb.AppendLine($"🏦 *IBAN:* {gecerliIban}");
                sb.AppendLine($"👤 *Alıcı:* {firma}");
            }

            sb.AppendLine();
            sb.AppendLine($"*{firma}*{firmaTel}");
            return sb.ToString();
        }

        public static bool SendVeresiyeHatirlatmaWhatsApp(string rawPhone, string customerName, decimal kalanBorc, DateTime? dueDate, string aciklama, out string error)
        {
            error = string.Empty;
            try
            {
                string norm = NormalizePhone(rawPhone);
                if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
                {
                    error = "Müşteriye ait geçerli bir telefon numarası bulunamadı.";
                    return false;
                }

                string msg = BuildVeresiyeHatirlatmaMesaji(customerName, kalanBorc, dueDate, aciklama);
                return SendWhatsApp(norm, msg, out error);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static async Task<WhatsAppSendResult> SendVeresiyeHatirlatmaWhatsAppAsync(string rawPhone, string customerName, decimal kalanBorc, DateTime? dueDate, string aciklama)
        {
            string norm = NormalizePhone(rawPhone);
            if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
            {
                return new WhatsAppSendResult { Success = false, SentViaServer = false, ErrorMessage = "Müşteriye ait geçerli bir telefon numarası bulunamadı." };
            }

            string msg = BuildVeresiyeHatirlatmaMesaji(customerName, kalanBorc, dueDate, aciklama);
            return await SendWhatsAppSmartAsync(norm, msg);
        }

        /// <summary>
        /// <summary>
        /// Müşteri veya Bayiye WhatsApp üzerinden resmi PDF hesap ekstresi belgesini gönderir.
        /// WhatsApp'a metin yazmaz; PDF belgesini oluşturup panoya kopyalar ve WhatsApp'ı açar.
        /// </summary>
        public static bool SendHesapEkstresiWhatsApp(string rawPhone, string cariUnvan, decimal guncelBakiye, string hareketlerOzeti, bool isBayi, out string error, int cariId = 0)
        {
            error = string.Empty;
            try
            {
                string norm = NormalizePhone(rawPhone);
                if (string.IsNullOrWhiteSpace(norm) || norm.Length < 10)
                {
                    error = "Geçerli bir telefon numarası bulunamadı.";
                    return false;
                }

                string musteri = !string.IsNullOrWhiteSpace(cariUnvan) ? cariUnvan.Trim() : "Değerli Müşterimiz";
                string durumStr = guncelBakiye > 0 ? "BORÇLU (Açık Hesap)" : (guncelBakiye < 0 ? "ALACAKLI" : "HESAP KAPALI");

                // Resmi PDF Belgesi Üret
                string pdfPath = PdfExportService.GenerateCariEkstrePdf(
                    musteri,
                    guncelBakiye,
                    durumStr,
                    new List<CariHareketDto>(),
                    belgeBasligi: "CARİ HESAP EKSTRESİ",
                    cariId: cariId
                );

                // WhatsApp'ı metinsiz aç ve dosyayı panoya kopyala
                return PdfExportService.SendPdfViaWhatsApp(norm, pdfPath, out error);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
