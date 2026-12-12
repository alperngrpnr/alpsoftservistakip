using alpsoftservistakip_Phone_.Controls;
using Newtonsoft.Json;

#if ANDROID && !PLAY_STORE
[assembly: Android.App.UsesPermission(Android.Manifest.Permission.RequestInstallPackages)]
#endif

namespace alpsoftservistakip_Phone_.Services
{
    public class AndroidUpdateManifest
    {
        [JsonProperty("versionCode")]
        public int VersionCode { get; set; }

        [JsonProperty("versionName")]
        public string VersionName { get; set; } = string.Empty;

        [JsonProperty("apkUrl")]
        public string ApkUrl { get; set; } = string.Empty;

        [JsonProperty("notes")]
        public string Notes { get; set; } = string.Empty;

        [JsonProperty("forceUpdate")]
        public bool ForceUpdate { get; set; }

        [JsonProperty("playStoreVersionCode")]
        public int PlayStoreVersionCode { get; set; }

        [JsonProperty("playStoreVersionName")]
        public string PlayStoreVersionName { get; set; } = string.Empty;
    }

    public class AppUpdateService
    {
        private const string MANIFEST_URL = "https://alpsoftservistakip.com/updates/android-version.json";
        private readonly HttpClient _http;
#if !IOS
        private bool _checkedThisSession;
#endif

        public AppUpdateService(HttpClient http)
        {
            _http = http;
        }

        public static int CurrentVersionCode =>
            int.TryParse(AppInfo.Current.BuildString, out var v) ? v : 1;

        public static string CurrentVersionName => AppInfo.Current.VersionString;

        public async Task CheckAndPromptAsync(Page page, bool silentIfLatest = true)
        {
#if IOS
            if (!silentIfLatest)
            {
                await GlassModal.AlertAsync(
                    page,
                    "App Store Güncellemeleri",
                    $"Mevcut sürüm: v{CurrentVersionName}\n\niOS sürümünde uygulama güncellemeleri App Store üzerinden otomatik olarak sunulur.",
                    "Tamam");
            }
            return;
#else
            if (silentIfLatest && _checkedThisSession)
                return;

            _checkedThisSession = true;

            try
            {
                var url = $"{MANIFEST_URL}?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
                var json = await _http.GetStringAsync(url);
                var manifest = JsonConvert.DeserializeObject<AndroidUpdateManifest>(json);

#if PLAY_STORE
                if (manifest == null)
                {
                    if (!silentIfLatest)
                        await GlassModal.AlertAsync(page, "Güncelleme", "Güncelleme bilgisi okunamadı.", "Tamam");
                    return;
                }

                int targetCode = manifest.PlayStoreVersionCode > 0 ? manifest.PlayStoreVersionCode : manifest.VersionCode;
                string targetName = !string.IsNullOrWhiteSpace(manifest.PlayStoreVersionName) ? manifest.PlayStoreVersionName : manifest.VersionName;
#else
                if (manifest == null || string.IsNullOrWhiteSpace(manifest.ApkUrl))
                {
                    if (!silentIfLatest)
                        await GlassModal.AlertAsync(page, "Güncelleme", "Güncelleme bilgisi okunamadı.", "Tamam");
                    return;
                }

                int targetCode = manifest.VersionCode;
                string targetName = manifest.VersionName;
#endif

                if (targetCode <= CurrentVersionCode)
                {
                    if (!silentIfLatest)
                    {
                        var upToDateMsg = LocalizationService.CurrentLang switch
                        {
                            "en" => $"You are already on the latest version (v{CurrentVersionName}).",
                            "de" => $"Sie verwenden bereits die neueste Version (v{CurrentVersionName}).",
                            "sq" => $"Ju tashmë po përdorni versionin më të fundit (v{CurrentVersionName}).",
                            "pl" => $"Korzystasz już z najnowszej wersji (v{CurrentVersionName}).",
                            _ => $"Zaten en güncel sürümü (v{CurrentVersionName}) kullanıyorsunuz."
                        };
                        await GlassModal.AlertAsync(page, "Güncelsiniz", upToDateMsg, "Tamam");
                    }
                    return;
                }

                string mesaj = LocalizationService.CurrentLang switch
                {
                    "en" => $"New version available: v{targetName}\nCurrent version: v{CurrentVersionName}",
                    "de" => $"Neue Version verfügbar: v{targetName}\nAktuelle Version: v{CurrentVersionName}",
                    "sq" => $"Version i ri i disponueshëm: v{targetName}\nVersioni aktual: v{CurrentVersionName}",
                    "pl" => $"Dostępna nowa wersja: v{targetName}\nAktualna wersja: v{CurrentVersionName}",
                    _ => $"Yeni sürüm hazır: v{targetName}\nMevcut sürüm: v{CurrentVersionName}"
                };
                if (!string.IsNullOrWhiteSpace(manifest.Notes))
                {
                    var notesLabel = LocalizationService.CurrentLang switch
                    {
                        "en" => "What's new:",
                        "de" => "Neuigkeiten:",
                        "sq" => "Çfarë ka të re:",
                        "pl" => "Co nowego:",
                        _ => "Yenilikler:"
                    };
                    mesaj += $"\n\n{notesLabel}\n{manifest.Notes}";
                }

#if PLAY_STORE
                bool guncelle = manifest.ForceUpdate
                    ? await GlassModal.ConfirmAsync(page, "Zorunlu Güncelleme", mesaj, "Play Store'da Güncelle", "Kapat")
                    : await GlassModal.ConfirmAsync(page, "Yeni Güncelleme Mevcut", mesaj, "Play Store'da Güncelle", "Daha Sonra");

                if (!guncelle) return;

                try
                {
                    await Launcher.Default.OpenAsync($"https://play.google.com/store/apps/details?id={AppInfo.Current.PackageName}");
                }
                catch { }
#else
                bool guncelle = manifest.ForceUpdate
                    ? await GlassModal.ConfirmAsync(page, "Zorunlu Güncelleme", mesaj, "Şimdi Güncelle", "Kapat")
                    : await GlassModal.ConfirmAsync(page, "Yeni Güncelleme Mevcut", mesaj, "Şimdi Güncelle", "Daha Sonra");

                if (!guncelle) return;

                await DownloadAndInstallAsync(page, manifest.ApkUrl);
#endif
            }
            catch (Exception ex)
            {
                if (!silentIfLatest)
                    await GlassModal.AlertAsync(page, "Güncelleme Hatası", ex.Message, "Tamam");
            }
#endif
        }

#if !PLAY_STORE && !IOS
        private async Task DownloadAndInstallAsync(Page page, string apkUrl)
        {
#if ANDROID
            try
            {
                var activity = Platform.CurrentActivity;
                if (activity != null && Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.O)
                {
                    if (!activity.PackageManager!.CanRequestPackageInstalls())
                    {
                        await GlassModal.AlertAsync(page, 
                            "Kurulum İzni Gerekli",
                            "Uygulamayı otomatik güncelleyebilmek için açılan ekrandan 'Bu kaynaktan izin ver' seçeneğini aktif edin, ardından tekrar 'Güncellemeleri Denetle' butonuna dokunun.",
                            "Ayarlara Git");

                        var intent = new Android.Content.Intent(
                            Android.Provider.Settings.ActionManageUnknownAppSources,
                            Android.Net.Uri.Parse($"package:{activity.PackageName}"));
                        intent.AddFlags(Android.Content.ActivityFlags.NewTask);
                        activity.StartActivity(intent);
                        return;
                    }
                }

                string destPath = Path.Combine(FileSystem.CacheDirectory, "alpsoft_update.apk");
                if (File.Exists(destPath)) File.Delete(destPath);

                var progressBar = new ProgressBar
                {
                    Progress = 0,
                    ProgressColor = Color.FromArgb("#FFD026"),
                    BackgroundColor = Color.FromArgb("#28FFFFFF"),
                    HeightRequest = 8
                };
                var lblDurum = new Label
                {
                    Text = "Bağlantı kuruluyor...",
                    TextColor = Color.FromArgb("#CBD5E1"),
                    FontSize = 13,
                    HorizontalOptions = LayoutOptions.Center
                };
                var lblYuzde = new Label
                {
                    Text = "%0",
                    TextColor = Color.FromArgb("#FFD026"),
                    FontSize = 20,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalOptions = LayoutOptions.Center
                };

                var card = new Border
                {
                    BackgroundColor = Color.FromArgb("#EB0E1629"),
                    Stroke = new SolidColorBrush(Color.FromArgb("#36FFFFFF")),
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 22 },
                    Padding = new Thickness(22),
                    MaximumWidthRequest = 360,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Center,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 12,
                        Children =
                        {
                            new Label
                            {
                                Text = "Güncelleme Yükleniyor",
                                TextColor = Color.FromArgb("#FFD026"),
                                FontSize = 17,
                                FontAttributes = FontAttributes.Bold,
                                HorizontalOptions = LayoutOptions.Center
                            },
                            lblYuzde,
                            progressBar,
                            lblDurum,
                            new Label
                            {
                                Text = "Lütfen indirme tamamlanana kadar uygulamayı kapatmayın.",
                                TextColor = Color.FromArgb("#64748B"),
                                FontSize = 11,
                                HorizontalTextAlignment = TextAlignment.Center
                            }
                        }
                    }
                };

                var progressModal = new ContentPage
                {
                    BackgroundColor = Color.FromArgb("#B0040710"),
                    Content = new Grid
                    {
                        Padding = new Thickness(24),
                        Children = { card }
                    }
                };

                await page.Navigation.PushModalAsync(progressModal, animated: false);
                try
                {
                    using var response = await _http.GetAsync(apkUrl, HttpCompletionOption.ResponseHeadersRead);
                    response.EnsureSuccessStatusCode();

                    long totalBytes = response.Content.Headers.ContentLength ?? 0;
                    await using var stream = await response.Content.ReadAsStreamAsync();
                    await using var fs = File.Create(destPath);

                    var buffer = new byte[65536];
                    long totalRead = 0;
                    int read;
                    var lastUi = DateTime.UtcNow;

                    while ((read = await stream.ReadAsync(buffer)) > 0)
                    {
                        await fs.WriteAsync(buffer.AsMemory(0, read));
                        totalRead += read;

                        if ((DateTime.UtcNow - lastUi).TotalMilliseconds >= 100 || (totalBytes > 0 && totalRead >= totalBytes))
                        {
                            lastUi = DateTime.UtcNow;
                            double mbRead = totalRead / 1048576.0;
                            if (totalBytes > 0)
                            {
                                double pct = Math.Clamp((double)totalRead / totalBytes, 0, 1);
                                double mbTotal = totalBytes / 1048576.0;
                                MainThread.BeginInvokeOnMainThread(() =>
                                {
                                    progressBar.Progress = pct;
                                    lblYuzde.Text = $"%{(int)(pct * 100)}";
                                    lblDurum.Text = $"{mbRead:0.0} MB / {mbTotal:0.0} MB indirildi";
                                });
                            }
                            else
                            {
                                MainThread.BeginInvokeOnMainThread(() =>
                                {
                                    lblDurum.Text = $"{mbRead:0.0} MB indirildi...";
                                });
                            }
                        }
                    }

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        progressBar.Progress = 1;
                        lblYuzde.Text = "%100";
                        lblDurum.Text = "Kurulum başlatılıyor...";
                    });
                    await Task.Delay(250);
                }
                finally
                {
                    try { await page.Navigation.PopModalAsync(animated: false); } catch { }
                }

                bool acildi = await Launcher.Default.OpenAsync(new OpenFileRequest
                {
                    Title = "AlpSoft Güncelleme",
                    File = new ReadOnlyFile(destPath, "application/vnd.android.package-archive")
                });

                if (!acildi)
                    await Launcher.Default.OpenAsync(apkUrl);
            }
            catch
            {
                // Herhangi bir FileProvider / izin kısıtında doğrudan tarayıcı indirmesine geç
                await Launcher.Default.OpenAsync(apkUrl);
            }
#else
            await Launcher.Default.OpenAsync(apkUrl);
#endif
        }
#endif
    }
}
