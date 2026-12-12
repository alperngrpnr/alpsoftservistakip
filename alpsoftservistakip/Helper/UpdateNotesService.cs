using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using alpsoftservistakip.Services;

namespace alpsoftservistakip.Helpers
{
    public class UpdateNoteItem
    {
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
    }

    public class ReleaseNotesPayload
    {
        public string Version { get; set; }
        public string Title { get; set; }
        public List<UpdateNoteItem> Notes { get; set; }
    }

    public static class UpdateNotesService
    {
        private const string REMOTE_NOTES_URL = "https://alpsoftservistakip.com/updates/release_notes.json";

        private static readonly Dictionary<string, ReleaseNotesPayload> BuiltInNotes =
            new Dictionary<string, ReleaseNotesPayload>(StringComparer.OrdinalIgnoreCase)
            {
                ["1.2.9"] = new ReleaseNotesPayload
                {
                    Version = "1.2.9",
                    Title = "Yeni Güncelleme ile Neler Değişti?",
                    Notes = new List<UpdateNoteItem>
                    {
                        new UpdateNoteItem
                        {
                            Icon = "✨",
                            Title = "Yepyeni Profesyonel Açılış Ekranı",
                            Description = "Dönen teknoloji halkaları, cam efektli rozetler ve canlı yüzde göstergeli yeni AlpSoft açılış ekranı eklendi."
                        },
                        new UpdateNoteItem
                        {
                            Icon = "⏳",
                            Title = "Tüm Ekranlara Modern 'Yükleniyor' Göstergesi Eklendi",
                            Description = "Giriş ekranı, Günlük Kasa, Cari Takip, Veresiye Defteri ve Kısmi Ödemeler sayfalarında veriler yüklenirken şık bir yükleme ekranı gösterilir."
                        },
                        new UpdateNoteItem
                        {
                            Icon = "⚡",
                            Title = "Genel Hız ve Performans İyileştirmesi",
                            Description = "Giriş yapma, Günlük Kasa, Cari Takip ve tüm API istekleri paylaşımlı bağlantı havuzu, GZip sıkıştırma ve optimize edilmiş SQL sorgularıyla çok daha hızlı hale getirildi."
                        },
                        new UpdateNoteItem
                        {
                            Icon = "✨",
                            Title = "Yepyeni Profesyonel Açılış Ekranı",
                            Description = "Dönen teknoloji halkaları, cam efektli rozetler ve canlı yüzde göstergeli yeni AlpSoft açılış ekranı eklendi."
                        },
                        new UpdateNoteItem
                        {
                            Icon = "⏳",
                            Title = "Yeni 'Kısmi Ödemeler' Takip ve Hatırlatma Sayfası",
                            Description = "Sol menüye eklenen Kısmi Ödemeler sayfası ile cari ve servis/satış kaynaklı kısmi ödemeleri, kalan borçları, geciken vadeleri görebilir ve tek tıkla WhatsApp'tan hatırlatma gönderebilirsiniz."
                        },
                        new UpdateNoteItem
                        {
                            Icon = "💳",
                            Title = "Kısmi Ödeme Düzeni ve Çift Tahsilat Koruması",
                            Description = "Cihaz kayıt ekranındaki ücret/ödeme bölümü ayrı bir blok olarak düzenlendi; kısmi ödemeli kayıt tekrar açılıp kaydedildiğinde kasaya çift tahsilat yazılması engellendi."
                        },
                        new UpdateNoteItem
                        {
                            Icon = "🔒",
                            Title = "Tam API Güvenliği ve Otomatik Güncelleme (Velopack)",
                            Description = "Tüm veritabanı işlemleri JWT korumalı sunucu API'sine taşındı; güncellemeler yönetici izni istemeden arka planda otomatik indirilir."
                        }
                    }
                }
            };

        public static string GetCurrentVersion()
        {
            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            return ver != null ? $"{ver.Major}.{ver.Minor}.{ver.Build}" : "1.2.2";
        }

        private static string GetStateFilePath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AlpSoft",
                "ServisTakip");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "last_shown_release_notes.txt");
        }

        public static async Task ShowIfNewVersionAsync(Window owner)
        {
            try
            {
                string currentVersion = GetCurrentVersion();
                string stateFile = GetStateFilePath();

                if (File.Exists(stateFile))
                {
                    string lastShown = (File.ReadAllText(stateFile) ?? "").Trim();
                    if (string.Equals(lastShown, currentVersion, StringComparison.OrdinalIgnoreCase))
                        return;
                }

                ReleaseNotesPayload payload = await TryFetchRemoteNotesAsync(currentVersion);
                if (payload == null || payload.Notes == null || payload.Notes.Count == 0)
                {
                    if (!BuiltInNotes.TryGetValue(currentVersion, out payload))
                    {
                        payload = BuiltInNotes.Values.First();
                    }
                }

                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    var win = new UpdateNotesWindow(currentVersion, payload.Title, payload.Notes);
                    if (owner != null && owner.IsLoaded)
                    {
                        win.Owner = owner;
                    }
                    win.ShowDialog();
                });

                File.WriteAllText(stateFile, currentVersion);
            }
            catch
            {
                // Güncelleme notu gösterimi uygulama açılışını hiçbir zaman engellememeli
            }
        }

        private static async Task<ReleaseNotesPayload> TryFetchRemoteNotesAsync(string currentVersion)
        {
            try
            {
                using (var client = ApiClientFactory.Create())
                {
                    client.Timeout = TimeSpan.FromSeconds(2.5);
                    client.DefaultRequestHeaders.Add("User-Agent", "AlpsoftUpdater");
                    string json = await client.GetStringAsync($"{REMOTE_NOTES_URL}?t={DateTime.Now.Ticks}");
                    var remote = JsonConvert.DeserializeObject<ReleaseNotesPayload>(json);
                    if (remote != null &&
                        string.Equals(remote.Version?.Trim(), currentVersion, StringComparison.OrdinalIgnoreCase) &&
                        remote.Notes != null && remote.Notes.Count > 0)
                    {
                        return remote;
                    }
                }
            }
            catch { }
            return null;
        }
    }
}
