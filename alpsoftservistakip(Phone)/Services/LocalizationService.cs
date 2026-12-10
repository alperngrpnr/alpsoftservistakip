using System.ComponentModel;
using System.Reflection;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace alpsoftservistakip_Phone_.Services;

public static class LocalizationService
{
    public const string PrefKey = "AppLanguage";

    public static readonly string[] SupportedLanguages = { "tr", "en", "de", "sq", "pl" };

    public static readonly string[] ServiceStatusKeys =
    {
        "Bekliyor",
        "İşlemde",
        "Fiyat Onayı Bekliyor",
        "Tamamlandı",
        "Teslim Edildi",
        "İptal"
    };

    public static readonly string[] PaymentTypeKeys =
    {
        "Nakit",
        "Kredi Kartı",
        "Havale / EFT",
        "Veresiye",
        "Kısmi Ödeme",
        "Cari"
    };

    private static string _currentLang = LoadSavedLanguage();
    public static string CurrentLang => _currentLang;

    public static event Action<string>? LanguageChanged;

    [ThreadStatic]
    private static bool _isApplying;

    private sealed class PatternRule
    {
        public Regex Regex { get; init; } = null!;
        public string En { get; init; } = string.Empty;
        public string De { get; init; } = string.Empty;
        public string Sq { get; init; } = string.Empty;
        public string Pl { get; init; } = string.Empty;
    }

    private sealed class TranslationBundle
    {
        [JsonProperty("en")]
        public Dictionary<string, string>? En { get; set; }
        [JsonProperty("de")]
        public Dictionary<string, string>? De { get; set; }
        [JsonProperty("sq")]
        public Dictionary<string, string>? Sq { get; set; }
        [JsonProperty("pl")]
        public Dictionary<string, string>? Pl { get; set; }
        [JsonProperty("patterns")]
        public List<List<string>>? Patterns { get; set; }
    }

    private static readonly Dictionary<string, string> EnDict = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> DeDict = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> SqDict = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> PlDict = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> EnCiDict = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> DeCiDict = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> SqCiDict = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> PlCiDict = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<PatternRule> PatternRules = new();

    private static readonly BindableProperty OriginalTextProperty = BindableProperty.CreateAttached(
        "OriginalText", typeof(string), typeof(LocalizationService), null);

    private static readonly BindableProperty LastTranslatedTextProperty = BindableProperty.CreateAttached(
        "LastTranslatedText", typeof(string), typeof(LocalizationService), null);

    private static readonly BindableProperty OriginalPlaceholderProperty = BindableProperty.CreateAttached(
        "OriginalPlaceholder", typeof(string), typeof(LocalizationService), null);

    private static readonly BindableProperty LastTranslatedPlaceholderProperty = BindableProperty.CreateAttached(
        "LastTranslatedPlaceholder", typeof(string), typeof(LocalizationService), null);

    private static readonly BindableProperty OriginalTitleProperty = BindableProperty.CreateAttached(
        "OriginalTitle", typeof(string), typeof(LocalizationService), null);

    private static readonly BindableProperty LastTranslatedTitleProperty = BindableProperty.CreateAttached(
        "LastTranslatedTitle", typeof(string), typeof(LocalizationService), null);

    private static readonly BindableProperty HasDescendantHookProperty = BindableProperty.CreateAttached(
        "HasDescendantHook", typeof(bool), typeof(LocalizationService), false);

    private static readonly BindableProperty HasTextHookProperty = BindableProperty.CreateAttached(
        "HasTextHook", typeof(bool), typeof(LocalizationService), false);

    static LocalizationService()
    {
        LoadEmbeddedTranslations();
    }

    private static void LoadEmbeddedTranslations()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            var resName = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("i18n_translations.json", StringComparison.OrdinalIgnoreCase));
            if (resName == null) return;

            using var stream = asm.GetManifestResourceStream(resName);
            if (stream == null) return;
            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();
            var bundle = JsonConvert.DeserializeObject<TranslationBundle>(json);
            if (bundle == null) return;

            if (bundle.En != null)
            {
                foreach (var kv in bundle.En)
                {
                    EnDict[kv.Key] = kv.Value;
                    EnCiDict[kv.Key] = kv.Value;
                }
            }

            if (bundle.De != null)
            {
                foreach (var kv in bundle.De)
                {
                    DeDict[kv.Key] = kv.Value;
                    DeCiDict[kv.Key] = kv.Value;
                }
            }

            if (bundle.Sq != null)
            {
                foreach (var kv in bundle.Sq)
                {
                    SqDict[kv.Key] = kv.Value;
                    SqCiDict[kv.Key] = kv.Value;
                }
            }

            if (bundle.Pl != null)
            {
                foreach (var kv in bundle.Pl)
                {
                    PlDict[kv.Key] = kv.Value;
                    PlCiDict[kv.Key] = kv.Value;
                }
            }

            if (bundle.Patterns != null)
            {
                foreach (var p in bundle.Patterns)
                {
                    if (p.Count < 3 || string.IsNullOrWhiteSpace(p[0])) continue;
                    try
                    {
                        PatternRules.Add(new PatternRule
                        {
                            Regex = new Regex(p[0], RegexOptions.Compiled | RegexOptions.Singleline),
                            En = p[1],
                            De = p[2],
                            Sq = p.Count > 3 && !string.IsNullOrWhiteSpace(p[3]) ? p[3] : p[1],
                            Pl = p.Count > 4 && !string.IsNullOrWhiteSpace(p[4]) ? p[4] : p[1]
                        });
                    }
                    catch { }
                }
            }
        }
        catch { }
    }

    private static string LoadSavedLanguage()
    {
        try
        {
            return NormalizeLang(Preferences.Get(PrefKey, "tr"));
        }
        catch
        {
            return "tr";
        }
    }

    public static string NormalizeLang(string? lang)
    {
        if (string.IsNullOrWhiteSpace(lang)) return "tr";
        lang = lang.Trim().ToLowerInvariant();
        if (lang.StartsWith("en")) return "en";
        if (lang.StartsWith("de")) return "de";
        if (lang.StartsWith("sq") || lang.StartsWith("al")) return "sq";
        if (lang.StartsWith("pl")) return "pl";
        return "tr";
    }

    public static void Initialize()
    {
        _currentLang = LoadSavedLanguage();
    }

    public static void SetLanguage(string? lang)
    {
        var normalized = NormalizeLang(lang);
        bool changed = _currentLang != normalized;
        _currentLang = normalized;
        try { Preferences.Set(PrefKey, normalized); } catch { }

        if (changed)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                RefreshOpenPages();
                LanguageChanged?.Invoke(normalized);
            });
        }
    }

    public static void Attach(Application app)
    {
        app.PageAppearing += (_, page) =>
        {
            if (page != null)
                LocalizePage(page);
        };
    }

    public static void RefreshOpenPages()
    {
        try
        {
            var app = Application.Current;
            if (app == null) return;

            foreach (var win in app.Windows)
            {
                if (win.Page == null) continue;
                LocalizePage(win.Page);

                if (win.Page is Shell shell)
                {
                    if (shell.CurrentPage != null)
                        LocalizePage(shell.CurrentPage);
                    foreach (var mp in shell.Navigation.ModalStack)
                        LocalizePage(mp);
                }
                else if (win.Page is NavigationPage nav)
                {
                    foreach (var p in nav.Navigation.NavigationStack)
                        LocalizePage(p);
                    foreach (var mp in nav.Navigation.ModalStack)
                        LocalizePage(mp);
                }
            }
        }
        catch { }
    }

    public static void LocalizePage(Page? page)
    {
        if (page == null) return;

        if (!(bool)page.GetValue(HasDescendantHookProperty))
        {
            page.SetValue(HasDescendantHookProperty, true);
            page.DescendantAdded += (_, args) =>
            {
                if (args.Element is Element el)
                    LocalizeElement(el);
            };
        }

        _isApplying = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(page.Title))
            {
                var newTitle = SyncProperty(page, page.Title, OriginalTitleProperty, LastTranslatedTitleProperty);
                if (newTitle != page.Title)
                    page.Title = newTitle;
            }

            if (page is ContentPage cp && cp.Content != null)
                LocalizeElement(cp.Content);
            else if (page is TabbedPage tp)
                foreach (var child in tp.Children) LocalizePage(child);
            else if (page is FlyoutPage fp)
            {
                LocalizePage(fp.Flyout);
                LocalizePage(fp.Detail);
            }
            else if (page is Shell sh)
            {
                foreach (var item in sh.Items)
                {
                    if (!string.IsNullOrWhiteSpace(item.Title))
                    {
                        var t = SyncProperty(item, item.Title, OriginalTitleProperty, LastTranslatedTitleProperty);
                        if (t != item.Title) item.Title = t;
                    }
                }
                if (sh.CurrentPage != null) LocalizePage(sh.CurrentPage);
            }
        }
        finally
        {
            _isApplying = false;
        }
    }

    public static void LocalizeElement(Element? element)
    {
        if (element == null) return;

        bool wasApplying = _isApplying;
        _isApplying = true;
        try
        {
            switch (element)
            {
                case Label lbl:
                    AttachTextWatcher(lbl);
                    if (!string.IsNullOrWhiteSpace(lbl.Text))
                    {
                        var tx = SyncProperty(lbl, lbl.Text, OriginalTextProperty, LastTranslatedTextProperty);
                        if (tx != lbl.Text) lbl.Text = tx;
                    }
                    if (lbl.FormattedText != null)
                    {
                        foreach (var span in lbl.FormattedText.Spans)
                        {
                            if (!string.IsNullOrWhiteSpace(span.Text))
                            {
                                var tx = SyncProperty(span, span.Text, OriginalTextProperty, LastTranslatedTextProperty);
                                if (tx != span.Text) span.Text = tx;
                            }
                        }
                    }
                    break;

                case Button btn:
                    AttachTextWatcher(btn);
                    if (!string.IsNullOrWhiteSpace(btn.Text) && !IsLanguagePillButton(btn))
                    {
                        var tx = SyncProperty(btn, btn.Text, OriginalTextProperty, LastTranslatedTextProperty);
                        if (tx != btn.Text) btn.Text = tx;
                    }
                    break;

                case Entry entry:
                    if (!string.IsNullOrWhiteSpace(entry.Placeholder))
                    {
                        var tx = SyncProperty(entry, entry.Placeholder, OriginalPlaceholderProperty, LastTranslatedPlaceholderProperty);
                        if (tx != entry.Placeholder) entry.Placeholder = tx;
                    }
                    break;

                case Editor editor:
                    if (!string.IsNullOrWhiteSpace(editor.Placeholder))
                    {
                        var tx = SyncProperty(editor, editor.Placeholder, OriginalPlaceholderProperty, LastTranslatedPlaceholderProperty);
                        if (tx != editor.Placeholder) editor.Placeholder = tx;
                    }
                    break;

                case SearchBar sb:
                    if (!string.IsNullOrWhiteSpace(sb.Placeholder))
                    {
                        var tx = SyncProperty(sb, sb.Placeholder, OriginalPlaceholderProperty, LastTranslatedPlaceholderProperty);
                        if (tx != sb.Placeholder) sb.Placeholder = tx;
                    }
                    break;

                case Picker picker:
                    if (!string.IsNullOrWhiteSpace(picker.Title))
                    {
                        var tx = SyncProperty(picker, picker.Title, OriginalTitleProperty, LastTranslatedTitleProperty);
                        if (tx != picker.Title) picker.Title = tx;
                    }
                    break;
            }

            if (element is IVisualTreeElement vte)
            {
                foreach (var child in vte.GetVisualChildren())
                {
                    if (child is Element childEl)
                        LocalizeElement(childEl);
                }
            }
            else if (element is ContentView cv && cv.Content != null)
            {
                LocalizeElement(cv.Content);
            }
            else if (element is Border border && border.Content != null)
            {
                LocalizeElement(border.Content);
            }
            else if (element is ScrollView sv && sv.Content != null)
            {
                LocalizeElement(sv.Content);
            }
            else if (element is Layout layout)
            {
                foreach (var child in layout.Children)
                {
                    if (child is Element el) LocalizeElement(el);
                }
            }
        }
        finally
        {
            _isApplying = wasApplying;
        }
    }

    private static void AttachTextWatcher(BindableObject bo)
    {
        if ((bool)bo.GetValue(HasTextHookProperty)) return;
        bo.SetValue(HasTextHookProperty, true);
        bo.PropertyChanged += OnControlPropertyChanged;
    }

    private static void OnControlPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isApplying) return;

        if (sender is Label lbl && e.PropertyName == nameof(Label.Text))
        {
            if (string.IsNullOrWhiteSpace(lbl.Text)) return;
            _isApplying = true;
            try
            {
                var tx = SyncProperty(lbl, lbl.Text, OriginalTextProperty, LastTranslatedTextProperty);
                if (tx != lbl.Text) lbl.Text = tx;
            }
            finally { _isApplying = false; }
        }
        else if (sender is Button btn && e.PropertyName == nameof(Button.Text))
        {
            if (string.IsNullOrWhiteSpace(btn.Text) || IsLanguagePillButton(btn)) return;
            _isApplying = true;
            try
            {
                var tx = SyncProperty(btn, btn.Text, OriginalTextProperty, LastTranslatedTextProperty);
                if (tx != btn.Text) btn.Text = tx;
            }
            finally { _isApplying = false; }
        }
    }

    private static bool IsLanguagePillButton(Button btn)
    {
        var t = btn.Text?.Trim();
        return t is "TR" or "EN" or "DE" or "SQ" or "PL"
            or "🇹🇷 TR" or "🇬🇧 EN" or "🇩🇪 DE" or "🇦🇱 SQ" or "🇵🇱 PL"
            or "🇹🇷 Türkçe" or "🇬🇧 English" or "🇩🇪 Deutsch" or "🇦🇱 Shqip" or "🇵🇱 Polski";
    }

    private static string SyncProperty(
        BindableObject obj,
        string currentValue,
        BindableProperty origProp,
        BindableProperty lastProp)
    {
        var orig = obj.GetValue(origProp) as string;
        var last = obj.GetValue(lastProp) as string;

        if (orig == null || (last != null && !string.Equals(currentValue, last, StringComparison.Ordinal)))
        {
            orig = currentValue;
            obj.SetValue(origProp, orig);
        }

        var translated = T(orig);
        obj.SetValue(lastProp, translated);
        return translated;
    }

    public static string T(string? turkishText)
    {
        if (string.IsNullOrWhiteSpace(turkishText))
            return turkishText ?? string.Empty;

        if (_currentLang == "tr")
            return turkishText;

        var trimmed = turkishText.Trim();
        if (TryLookupDirect(trimmed, _currentLang, out var hit))
            return RestorePadding(turkishText, trimmed, hit);

        // Başındaki emoji/sembol ve sonundaki :, *, ... eklerini koruyarak çekirdeği çevir
        var stripped = StripAffixes(trimmed, out var leadSym, out var trailSym);
        if (!string.IsNullOrEmpty(stripped) && stripped != trimmed)
        {
            if (TryLookupDirect(stripped, _currentLang, out var coreHit))
                return RestorePadding(turkishText, trimmed, leadSym + coreHit + trailSym);
        }

        // Çok satırlı metinleri satır satır dene
        if (trimmed.Contains('\n'))
        {
            var lines = trimmed.Split('\n');
            bool anyChanged = false;
            for (int i = 0; i < lines.Length; i++)
            {
                var lineT = T(lines[i]);
                if (!string.Equals(lineT, lines[i], StringComparison.Ordinal))
                    anyChanged = true;
                lines[i] = lineT;
            }
            if (anyChanged)
                return RestorePadding(turkishText, trimmed, string.Join("\n", lines));
        }

        return turkishText;
    }

    private static bool TryLookupDirect(string key, string lang, out string value)
    {
        var exactDict = lang switch
        {
            "en" => EnDict,
            "de" => DeDict,
            "sq" => SqDict,
            "pl" => PlDict,
            _ => EnDict
        };
        var ciDict = lang switch
        {
            "en" => EnCiDict,
            "de" => DeCiDict,
            "sq" => SqCiDict,
            "pl" => PlCiDict,
            _ => EnCiDict
        };

        if (exactDict.TryGetValue(key, out value!)) return true;
        if (ciDict.TryGetValue(key, out value!)) return true;

        foreach (var rule in PatternRules)
        {
            var m = rule.Regex.Match(key);
            if (!m.Success) continue;

            var args = new object[m.Groups.Count - 1];
            for (int i = 1; i < m.Groups.Count; i++)
                args[i - 1] = m.Groups[i].Value;

            var tpl = lang switch
            {
                "en" => rule.En,
                "de" => rule.De,
                "sq" => rule.Sq,
                "pl" => rule.Pl,
                _ => rule.En
            };
            try
            {
                value = string.Format(tpl, args);
                return true;
            }
            catch { }
        }

        value = string.Empty;
        return false;
    }

    private static string StripAffixes(string text, out string lead, out string trail)
    {
        lead = string.Empty;
        trail = string.Empty;

        int start = 0;
        while (start < text.Length && !char.IsLetterOrDigit(text[start]))
            start++;

        if (start > 0 && start < text.Length)
        {
            lead = text[..start];
            text = text[start..];
        }

        var mTrail = Regex.Match(text, @"^(.+?)(\s*\*+|\s*:|\.\.\.|\s*→|\s*▾|\s*›)$");
        if (mTrail.Success)
        {
            text = mTrail.Groups[1].Value.Trim();
            trail = mTrail.Groups[2].Value;
        }

        return text;
    }

    private static string RestorePadding(string original, string trimmed, string translated)
    {
        if (original.Length == trimmed.Length) return translated;
        int lead = original.IndexOf(trimmed, StringComparison.Ordinal);
        if (lead < 0) return translated;
        string prefix = original[..lead];
        string suffix = original[(lead + trimmed.Length)..];
        return prefix + translated + suffix;
    }
}
