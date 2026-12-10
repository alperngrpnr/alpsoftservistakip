using alpsoftservistakip_Phone_.Models;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Text;

namespace alpsoftservistakip_Phone_.Services
{
    /// <summary>
    /// AlpSoft backend API ile tüm iletişimi yöneten servis.
    /// JWT Bearer token otomatik olarak her isteğe eklenir.
    /// </summary>
    public class ApiService
    {
        private readonly HttpClient _http;

        // Production & Masaüstü ile birebir aynı HTTPS API
        public const string BASE_URL = "https://alpsoftservistakip.com/api";
        public const string WEB_URL = "https://alpsoftservistakip.com";

        public ApiService(HttpClient httpClient)
        {
            _http = httpClient;
            _http.Timeout = TimeSpan.FromSeconds(30);
        }

        // ── Auth ──────────────────────────────────────────────────────────

        /// <summary>
        /// Kullanıcı adı/email+şifre ile giriş yapar, JWT token döner.
        /// </summary>
        public async Task<(bool success, LoginResponse? data, string error)> LoginAsync(string email, string password, bool forceLogin = false)
        {
            try
            {
                var body = new LoginRequest
                {
                    Email = email.Trim(),
                    Username = email.Trim(),
                    Password = password,
                    ForceLogin = forceLogin,
                    DeviceType = "Mobile"
                };

                var json = JsonConvert.SerializeObject(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _http.PostAsync($"{BASE_URL}/Auth/login", content);

                if (response.IsSuccessStatusCode)
                {
                    var responseJson = await response.Content.ReadAsStringAsync();
                    var loginResponse = JsonConvert.DeserializeObject<LoginResponse>(responseJson);
                    return (true, loginResponse, string.Empty);
                }
                else
                {
                    var errText = await response.Content.ReadAsStringAsync();
                    return (false, null, string.IsNullOrEmpty(errText)
                        ? $"Giriş başarısız ({(int)response.StatusCode})"
                        : errText.Trim('"'));
                }
            }
            catch (HttpRequestException)
            {
                return (false, null, "Sunucuya ulaşılamıyor. İnternet bağlantınızı kontrol edin.");
            }
            catch (TaskCanceledException)
            {
                return (false, null, "İstek zaman aşımına uğradı. Lütfen tekrar deneyin.");
            }
            catch (Exception ex)
            {
                return (false, null, $"Beklenmeyen hata: {ex.Message}");
            }
        }

        /// <summary>
        /// Token'ın hâlâ geçerli olup olmadığını kontrol eder.
        /// </summary>
        public async Task<bool> SessionCheckAsync(string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token)) return false;
                using var req = CreateRequest(HttpMethod.Get, $"{BASE_URL}/Auth/session-check", token, includeBranch: false);
                var response = await _http.SendAsync(req);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task LogoutServerAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(AppSession.Token)) return;
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2.5));
                using var req = CreateRequest(HttpMethod.Post, $"{BASE_URL}/Auth/cikis-yap", AppSession.Token, includeBranch: false);
                await _http.SendAsync(req, cts.Token);
            }
            catch { }
        }

        // ── Kayıtlı Cihazlar ─────────────────────────────────────────────

        /// <summary>
        /// Şirkete ait tüm servis kayıtlarını getirir.
        /// </summary>
        public async Task<(bool success, List<KayitliCihazDto>? data, string error)> GetServisListesiAsync()
        {
            return await GetAsync<List<KayitliCihazDto>>("kayitlicihazlar");
        }

        /// <summary>
        /// Tek bir servis kaydının detayını getirir.
        /// </summary>
        public async Task<(bool success, KayitliCihazDto? data, string error)> GetServisDetayAsync(int id)
        {
            return await GetAsync<KayitliCihazDto>($"kayitlicihazlar/{id}");
        }

        /// <summary>
        /// Yeni servis kaydı oluşturur ve dönen ID ile birlikte sonucu verir.
        /// </summary>
        public async Task<(bool success, int createdId, string error)> CreateServisWithIdAsync(CreateKayitliCihazDto dto)
        {
            if (!dto.BranchId.HasValue && dto.BranchID.HasValue)
                dto.BranchId = dto.BranchID;
            if (!dto.BranchId.HasValue && AppSession.ActiveBranchId > 0)
            {
                dto.BranchId = AppSession.ActiveBranchId;
                dto.BranchID = AppSession.ActiveBranchId;
            }

            var (ok, raw, err) = await PostAsync<CreateKayitliCihazDto, string>("kayitlicihazlar", dto);
            if (!ok) return (false, 0, err);

            int createdId = 0;
            try
            {
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    var obj = Newtonsoft.Json.Linq.JObject.Parse(raw);
                    var tok = obj["ID"] ?? obj["id"] ?? obj["Id"];
                    if (tok != null) createdId = tok.ToObject<int>();
                }
            }
            catch { }

            return (true, createdId, string.Empty);
        }

        /// <summary>
        /// Yeni servis kaydı oluşturur.
        /// </summary>
        public async Task<(bool success, string error)> CreateServisAsync(CreateKayitliCihazDto dto)
        {
            var (ok, _, err) = await CreateServisWithIdAsync(dto);
            return (ok, err);
        }

        /// <summary>
        /// Mevcut servis kaydını tam günceller (PUT /kayitlicihazlar/{id}).
        /// </summary>
        public async Task<(bool success, string error)> UpdateServisAsync(int id, CreateKayitliCihazDto dto)
        {
            return await PutAsync($"kayitlicihazlar/{id}", dto);
        }

        /// <summary>
        /// Servis durumunu ve ek bilgiyi mevcut kaydı koruyarak günceller.
        /// </summary>
        public async Task<(bool success, string error)> UpdateServisDurumuAsync(int id, string yeniDurum, string ekBilgi = "", string? yapilanIslem = null, string? fiyatBilgisi = null)
        {
            var (ok, existing, err) = await GetServisDetayAsync(id);
            if (!ok || existing == null)
                return (false, string.IsNullOrEmpty(err) ? "Kayıt bulunamadı." : err);

            var dto = new CreateKayitliCihazDto
            {
                BayiAdi = existing.BayiAdi,
                IsimSoyisim = existing.IsimSoyisim,
                CepTelefonu = existing.CepTelefonu,
                Adres = existing.Adres,
                EPosta = existing.EPosta,
                ServisTeknisyen = existing.ServisTeknisyen,
                ServisDurumu = yeniDurum,
                CihazTuru = existing.CihazTuru,
                Marka = existing.Marka,
                Model = existing.Model,
                IMEI = existing.IMEI,
                EkBilgiler = string.IsNullOrWhiteSpace(ekBilgi) ? existing.EkBilgiler : ekBilgi,
                Ariza = existing.Ariza,
                YapilanIslem = yapilanIslem ?? existing.YapilanIslem,
                FiyatBilgisi = fiyatBilgisi ?? existing.FiyatBilgisi,
                Yeni = existing.Yeni,
                Eski = existing.Eski,
                TamirGormus = existing.TamirGormus,
                Garantili = existing.Garantili,
                Garantisiz = existing.Garantisiz,
                ServisGarantili = existing.ServisGarantili,
                YedeklemeYapilsin = existing.YedeklemeYapilsin,
                KayitTarihi = existing.KayitTarihi,
                TeslimTarihi = yeniDurum == "Teslim Edildi" ? (existing.TeslimTarihi ?? DateTime.Now) : existing.TeslimTarihi,
                OdemeTuru = string.IsNullOrWhiteSpace(existing.OdemeTuru) ? "Nakit" : existing.OdemeTuru,
                SonOdemeTarihi = existing.SonOdemeTarihi,
                BranchID = existing.BranchID,
                OdenenTutar = existing.OdenenTutar,
                PesinOdemeYontemi = existing.PesinOdemeYontemi
            };

            return await UpdateServisAsync(id, dto);
        }

        // ── Dashboard ─────────────────────────────────────────────────────

        /// <summary>
        /// Dashboard için özet istatistikleri hesaplar (kayıtlı cihazlar üzerinden).
        /// </summary>
        public async Task<DashboardOzetDto> GetDashboardOzetAsync()
        {
            var (success, liste, _) = await GetServisListesiAsync();

            if (!success || liste == null)
                return new DashboardOzetDto();

            return new DashboardOzetDto
            {
                BekleyenServisler = liste.Count(x => x.ServisDurumu == "Bekliyor"),
                IslemdekiServisler = liste.Count(x => x.ServisDurumu == "İşlemde"),
                BugunTamamlanan = liste.Count(x =>
                    x.ServisDurumu == "Tamamlandı" &&
                    x.KayitTarihi.Date == DateTime.Today),
                ToplamKayit = liste.Count
            };
        }

        // ── Şube Yönetimi ─────────────────────────────────────────────────

        public async Task<(bool success, List<BranchDto> data, string error)> GetBranchesAsync()
        {
            var (ok, data, err) = await GetAsync<List<BranchDto>>("Branch");
            return (ok, data ?? new List<BranchDto>(), err);
        }

        public async Task<(bool success, string error)> CreateBranchAsync(string branchName)
        {
            var (ok, _, err) = await PostAsync<CreateBranchDto, object>("Branch", new CreateBranchDto { BranchName = branchName });
            return (ok, err);
        }

        // ── Generic HTTP Yardımcıları ─────────────────────────────────────

        public async Task<(bool success, T? data, string error)> GetAsync<T>(string endpoint)
        {
            try
            {
                using var req = CreateRequest(HttpMethod.Get, $"{BASE_URL}/{endpoint.TrimStart('/')}");
                var response = await _http.SendAsync(req);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    if (typeof(T) == typeof(string))
                        return (true, (T)(object)body, string.Empty);

                    var parsed = JsonConvert.DeserializeObject<T>(body);
                    return (true, parsed, string.Empty);
                }

                return (false, default, ExtractError(body, response.StatusCode));
            }
            catch (HttpRequestException)
            {
                return (false, default, "Sunucuya ulaşılamıyor. İnternet bağlantınızı kontrol edin.");
            }
            catch (TaskCanceledException)
            {
                return (false, default, "İstek zaman aşımına uğradı.");
            }
            catch (Exception ex)
            {
                return (false, default, ex.Message);
            }
        }

        public async Task<(bool success, TRes? data, string error)> PostAsync<TReq, TRes>(string endpoint, TReq? payload)
        {
            try
            {
                HttpContent? content = payload == null
                    ? null
                    : new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

                using var req = CreateRequest(HttpMethod.Post, $"{BASE_URL}/{endpoint.TrimStart('/')}", content: content);
                var response = await _http.SendAsync(req);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    if (typeof(TRes) == typeof(object) || string.IsNullOrWhiteSpace(body))
                        return (true, default, string.Empty);

                    if (typeof(TRes) == typeof(string))
                        return (true, (TRes)(object)body, string.Empty);

                    var parsed = JsonConvert.DeserializeObject<TRes>(body);
                    return (true, parsed, string.Empty);
                }

                return (false, default, ExtractError(body, response.StatusCode));
            }
            catch (HttpRequestException)
            {
                return (false, default, "Sunucuya ulaşılamıyor. İnternet bağlantınızı kontrol edin.");
            }
            catch (TaskCanceledException)
            {
                return (false, default, "İstek zaman aşımına uğradı.");
            }
            catch (Exception ex)
            {
                return (false, default, ex.Message);
            }
        }

        public async Task<(bool success, string error)> PutAsync<TReq>(string endpoint, TReq? payload)
        {
            try
            {
                HttpContent? content = payload == null
                    ? null
                    : new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

                using var req = CreateRequest(HttpMethod.Put, $"{BASE_URL}/{endpoint.TrimStart('/')}", content: content);
                var response = await _http.SendAsync(req);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    return (true, string.Empty);

                return (false, ExtractError(body, response.StatusCode));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool success, string error)> DeleteAsync(string endpoint)
        {
            try
            {
                using var req = CreateRequest(HttpMethod.Delete, $"{BASE_URL}/{endpoint.TrimStart('/')}");
                var response = await _http.SendAsync(req);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    return (true, string.Empty);

                return (false, ExtractError(body, response.StatusCode));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        // ── WhatsApp Gateway (Multi-Tenant QR) ────────────────────────────

        public class WhatsAppGatewayStatusDto
        {
            public bool GatewayConfigured { get; set; }
            public bool Connected { get; set; }
            public string State { get; set; } = "close";
            public string InstanceName { get; set; } = string.Empty;
            public string PhoneNumber { get; set; } = string.Empty;
            public string ProfileName { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
        }

        public class WhatsAppConnectQrDto
        {
            public bool Connected { get; set; }
            public string State { get; set; } = "close";
            public string InstanceName { get; set; } = string.Empty;
            public string QrBase64 { get; set; } = string.Empty;
            public string PairingCode { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
        }

        public Task<(bool success, WhatsAppGatewayStatusDto? data, string error)> GetWhatsAppStatusAsync()
            => GetAsync<WhatsAppGatewayStatusDto>("WhatsApp/status");

        public Task<(bool success, WhatsAppConnectQrDto? data, string error)> ConnectWhatsAppQrAsync()
            => PostAsync<object, WhatsAppConnectQrDto>("WhatsApp/connect", new { });

        public Task<(bool success, object? data, string error)> DisconnectWhatsAppAsync()
            => PostAsync<object, object>("WhatsApp/disconnect", new { });

        public Task<(bool success, object? data, string error)> SendWhatsAppTestAsync(string phone)
            => PostAsync<object, object>("WhatsApp/test", new { Phone = phone });

        // ── Helpers ──────────────────────────────────────────────────────

        private static HttpRequestMessage CreateRequest(
            HttpMethod method,
            string url,
            string? overrideToken = null,
            bool includeBranch = true,
            HttpContent? content = null)
        {
            var req = new HttpRequestMessage(method, url) { Content = content };
            var token = overrideToken ?? AppSession.Token;
            if (!string.IsNullOrWhiteSpace(token))
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            if (includeBranch && AppSession.ActiveBranchId > 0)
                req.Headers.TryAddWithoutValidation("X-Branch-Id", AppSession.ActiveBranchId.ToString());

            return req;
        }

        private static string ExtractError(string body, System.Net.HttpStatusCode statusCode)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                if (statusCode == System.Net.HttpStatusCode.Unauthorized)
                    return "Oturum süresi dolmuş veya başka bir cihazda sonlandırılmış (401). Lütfen çıkış yapıp tekrar giriş yapın.";
                return $"İşlem başarısız ({(int)statusCode})";
            }

            var trimmed = body.Trim().Trim('"');
            if (string.Equals(trimmed, "SESSION_EXPIRED", StringComparison.OrdinalIgnoreCase))
                return "Oturumunuz başka bir cihazda açıldığı için sonlandırıldı (401). Lütfen çıkış yapıp tekrar giriş yapın.";
            return trimmed;
        }
    }
}
