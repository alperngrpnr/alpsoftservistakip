using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace alpsoftservistakip.Helpers
{
    public sealed class LocalizationDisplayConverter : IValueConverter
    {
        public static readonly LocalizationDisplayConverter Instance = new LocalizationDisplayConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var s = value as string;
            return s != null ? LocalizationService.T(s) : value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value;
        }
    }

    public static class LocalizationService
    {
        private static string _currentLang = "tr";
        private static bool _hooksAttached = false;

        [ThreadStatic]
        private static bool _isApplying;

        public static string CurrentLang => _currentLang;
        public static event Action<string> LanguageChanged;

        private sealed class PatternRule
        {
            public Regex Regex;
            public string En;
            public string De;
            public string Sq;
            public string Pl;
        }

        private sealed class TranslationBundle
        {
            [JsonProperty("en")]
            public Dictionary<string, string> En { get; set; }
            [JsonProperty("de")]
            public Dictionary<string, string> De { get; set; }
            [JsonProperty("sq")]
            public Dictionary<string, string> Sq { get; set; }
            [JsonProperty("pl")]
            public Dictionary<string, string> Pl { get; set; }
            [JsonProperty("patterns")]
            public List<List<string>> Patterns { get; set; }
        }

        public static readonly DependencyProperty OriginalTextProperty =
            DependencyProperty.RegisterAttached("OriginalText", typeof(string), typeof(LocalizationService), new PropertyMetadata(null));

        public static readonly DependencyProperty LastTranslatedTextProperty =
            DependencyProperty.RegisterAttached("LastTranslatedText", typeof(string), typeof(LocalizationService), new PropertyMetadata(null));

        public static readonly DependencyProperty OriginalToolTipProperty =
            DependencyProperty.RegisterAttached("OriginalToolTip", typeof(string), typeof(LocalizationService), new PropertyMetadata(null));

        public static readonly DependencyProperty LastTranslatedToolTipProperty =
            DependencyProperty.RegisterAttached("LastTranslatedToolTip", typeof(string), typeof(LocalizationService), new PropertyMetadata(null));

        public static readonly DependencyProperty OriginalTagProperty =
            DependencyProperty.RegisterAttached("OriginalTag", typeof(string), typeof(LocalizationService), new PropertyMetadata(null));

        public static readonly DependencyProperty LastTranslatedTagProperty =
            DependencyProperty.RegisterAttached("LastTranslatedTag", typeof(string), typeof(LocalizationService), new PropertyMetadata(null));

        private static readonly DependencyProperty HasTextWatcherProperty =
            DependencyProperty.RegisterAttached("HasTextWatcher", typeof(bool), typeof(LocalizationService), new PropertyMetadata(false));

        private static readonly DependencyProperty ComboLocalizedProperty =
            DependencyProperty.RegisterAttached("ComboLocalized", typeof(bool), typeof(LocalizationService), new PropertyMetadata(false));

        private static readonly Dictionary<string, string> EnDict = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> DeDict = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> SqDict = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> PlDict = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> EnCiDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> DeCiDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> SqCiDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> PlCiDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<PatternRule> PatternRules = new List<PatternRule>();

        private static readonly DependencyPropertyDescriptor TextBlockTextDescriptor =
            DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));

        private static readonly DataTemplate ComboItemDisplayTemplate = CreateComboItemDisplayTemplate();

        static LocalizationService()
        {
            LoadEmbeddedTranslations();
        }

        private static DataTemplate CreateComboItemDisplayTemplate()
        {
            var factory = new FrameworkElementFactory(typeof(TextBlock));
            var binding = new Binding { Converter = LocalizationDisplayConverter.Instance };
            factory.SetBinding(TextBlock.TextProperty, binding);
            var dt = new DataTemplate(typeof(string)) { VisualTree = factory };
            dt.Seal();
            return dt;
        }

        private static void LoadEmbeddedTranslations()
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                string resName = asm.GetManifestResourceNames()
                    .FirstOrDefault(n => n.EndsWith("i18n_translations.json", StringComparison.OrdinalIgnoreCase));
                if (resName == null) return;

                using (var stream = asm.GetManifestResourceStream(resName))
                {
                    if (stream == null) return;
                    using (var reader = new StreamReader(stream))
                    {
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
                                if (p == null || p.Count < 3 || string.IsNullOrWhiteSpace(p[0])) continue;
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
                }
            }
            catch { }
        }

        public static string NormalizeLang(string lang)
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
            try
            {
                var p = PatronRaporSettings.Load();
                _currentLang = NormalizeLang(p?.AppLanguage);
            }
            catch
            {
                _currentLang = "tr";
            }

            if (!_hooksAttached)
            {
                _hooksAttached = true;
                var types = new[]
                {
                    typeof(Window),
                    typeof(Page),
                    typeof(UserControl),
                    typeof(TabItem),
                    typeof(GroupBox),
                    typeof(ContextMenu),
                    typeof(ToolTip),
                    typeof(DataGrid),
                    typeof(TextBlock),
                    typeof(Button),
                    typeof(CheckBox),
                    typeof(RadioButton),
                    typeof(Label),
                    typeof(ComboBox),
                    typeof(ComboBoxItem)
                };

                var handler = new RoutedEventHandler(OnElementLoaded);
                foreach (var t in types)
                {
                    EventManager.RegisterClassHandler(t, FrameworkElement.LoadedEvent, handler);
                }
            }
        }

        private static void OnElementLoaded(object sender, RoutedEventArgs e)
        {
            var dep = sender as DependencyObject;
            if (dep != null)
            {
                ApplyToTree(dep);
            }
        }

        public static void SetLanguage(string lang)
        {
            var normalized = NormalizeLang(lang);
            bool changed = _currentLang != normalized;
            _currentLang = normalized;

            try
            {
                var p = PatronRaporSettings.Load();
                p.AppLanguage = normalized;
                p.Save();
            }
            catch { }

            if (changed)
            {
                RefreshAllWindows();
                var handler = LanguageChanged;
                if (handler != null) handler(normalized);
            }
        }

        public static void RefreshAllWindows()
        {
            try
            {
                var app = Application.Current;
                if (app == null) return;
                app.Dispatcher.Invoke(() =>
                {
                    foreach (Window win in app.Windows.Cast<Window>().ToList())
                    {
                        ApplyToTree(win);
                    }
                });
            }
            catch { }
        }

        public static MessageBoxResult ShowMessage(string messageBoxText)
            => MessageBox.Show(T(messageBoxText));

        public static MessageBoxResult ShowMessage(string messageBoxText, string caption)
            => MessageBox.Show(T(messageBoxText), T(caption));

        public static MessageBoxResult ShowMessage(string messageBoxText, string caption, MessageBoxButton button)
            => MessageBox.Show(T(messageBoxText), T(caption), button);

        public static MessageBoxResult ShowMessage(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
            => MessageBox.Show(T(messageBoxText), T(caption), button, icon);

        public static MessageBoxResult ShowMessage(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult)
            => MessageBox.Show(T(messageBoxText), T(caption), button, icon, defaultResult);

        public static MessageBoxResult ShowMessage(Window owner, string messageBoxText)
            => MessageBox.Show(owner, T(messageBoxText));

        public static MessageBoxResult ShowMessage(Window owner, string messageBoxText, string caption)
            => MessageBox.Show(owner, T(messageBoxText), T(caption));

        public static MessageBoxResult ShowMessage(Window owner, string messageBoxText, string caption, MessageBoxButton button)
            => MessageBox.Show(owner, T(messageBoxText), T(caption), button);

        public static MessageBoxResult ShowMessage(Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
            => MessageBox.Show(owner, T(messageBoxText), T(caption), button, icon);

        public static string T(string turkishText)
        {
            if (string.IsNullOrWhiteSpace(turkishText))
                return turkishText ?? string.Empty;

            if (_currentLang == "tr")
                return turkishText;

            string trimmed = turkishText.Trim();
            string hit;
            if (TryLookupDirect(trimmed, _currentLang, out hit))
                return RestorePadding(turkishText, trimmed, hit);

            string leadSym, trailSym;
            string stripped = StripAffixes(trimmed, out leadSym, out trailSym);
            if (!string.IsNullOrEmpty(stripped) && stripped != trimmed)
            {
                string coreHit;
                if (TryLookupDirect(stripped, _currentLang, out coreHit))
                    return RestorePadding(turkishText, trimmed, leadSym + coreHit + trailSym);
            }

            if (trimmed.Contains("\n"))
            {
                var lines = trimmed.Split(new[] { '\n' }, StringSplitOptions.None);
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

        private static Dictionary<string, string> GetExactDict(string lang)
        {
            if (lang == "de") return DeDict;
            if (lang == "sq") return SqDict;
            if (lang == "pl") return PlDict;
            return EnDict;
        }

        private static Dictionary<string, string> GetCiDict(string lang)
        {
            if (lang == "de") return DeCiDict;
            if (lang == "sq") return SqCiDict;
            if (lang == "pl") return PlCiDict;
            return EnCiDict;
        }

        private static string GetPatternTemplate(PatternRule rule, string lang)
        {
            if (lang == "de") return rule.De;
            if (lang == "sq") return rule.Sq;
            if (lang == "pl") return rule.Pl;
            return rule.En;
        }

        private static bool TryLookupDirect(string key, string lang, out string value)
        {
            var exactDict = GetExactDict(lang);
            var ciDict = GetCiDict(lang);

            if (exactDict.TryGetValue(key, out value)) return true;
            if (ciDict.TryGetValue(key, out value)) return true;

            foreach (var rule in PatternRules)
            {
                var m = rule.Regex.Match(key);
                if (!m.Success) continue;

                var args = new object[m.Groups.Count - 1];
                for (int i = 1; i < m.Groups.Count; i++)
                    args[i - 1] = m.Groups[i].Value;

                var tpl = GetPatternTemplate(rule, lang);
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
                lead = text.Substring(0, start);
                text = text.Substring(start);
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
            string prefix = original.Substring(0, lead);
            string suffix = original.Substring(lead + trimmed.Length);
            return prefix + translated + suffix;
        }

        private static bool IsLanguagePill(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string t = text.Trim();
            return t == "TR" || t == "EN" || t == "DE" || t == "SQ" || t == "PL"
                || t == "Türkçe (TR)" || t == "English (EN)" || t == "Deutsch (DE)"
                || t == "Shqip (SQ)" || t == "Polski (PL)";
        }

        private static string SyncValue(DependencyObject obj, string currentValue, DependencyProperty origProp, DependencyProperty lastProp)
        {
            if (string.IsNullOrWhiteSpace(currentValue) || IsLanguagePill(currentValue))
                return currentValue;

            string orig = obj.GetValue(origProp) as string;
            string last = obj.GetValue(lastProp) as string;

            if (orig == null || (last != null && !string.Equals(currentValue, last, StringComparison.Ordinal)))
            {
                orig = currentValue;
                obj.SetValue(origProp, orig);
            }

            string translated = T(orig);
            obj.SetValue(lastProp, translated);
            return translated;
        }

        public static void ApplyToTree(DependencyObject root)
        {
            if (root == null) return;
            bool wasApplying = _isApplying;
            _isApplying = true;
            try
            {
                var visited = new HashSet<object>();
                Walk(root, visited);
            }
            finally
            {
                _isApplying = wasApplying;
            }
        }

        private static void AttachTextBlockWatcher(TextBlock tb)
        {
            if ((bool)tb.GetValue(HasTextWatcherProperty)) return;
            tb.SetValue(HasTextWatcherProperty, true);
            if (TextBlockTextDescriptor != null)
            {
                TextBlockTextDescriptor.AddValueChanged(tb, OnTextBlockTextChanged);
            }
        }

        private static void OnTextBlockTextChanged(object sender, EventArgs e)
        {
            if (_isApplying) return;
            var tb = sender as TextBlock;
            if (tb == null || string.IsNullOrWhiteSpace(tb.Text)) return;
            if (tb.Inlines != null && tb.Inlines.Count > 1) return;

            _isApplying = true;
            try
            {
                string tx = SyncValue(tb, tb.Text, OriginalTextProperty, LastTranslatedTextProperty);
                if (tx != tb.Text) tb.Text = tx;
            }
            finally
            {
                _isApplying = false;
            }
        }

        private static void LocalizeComboBox(ComboBox cmb)
        {
            if (cmb == null) return;
            bool applied = (bool)cmb.GetValue(ComboLocalizedProperty);
            var itemsSnapshot = cmb.Items.Cast<object>().ToList();
            if (!applied)
            {
                cmb.SetValue(ComboLocalizedProperty, true);
                if (cmb.ItemTemplate == null)
                {
                    // String öğeli ComboBox'larda metni görsel olarak çevir
                    bool hasStringItems = itemsSnapshot.Any(it => it is string);
                    if (hasStringItems)
                        cmb.ItemTemplate = ComboItemDisplayTemplate;
                }
            }
            else if (cmb.ItemTemplate == ComboItemDisplayTemplate)
            {
                cmb.ItemTemplate = null;
                cmb.ItemTemplate = ComboItemDisplayTemplate;
            }

            foreach (var it in itemsSnapshot)
            {
                var cbi = it as ComboBoxItem;
                if (cbi != null && cbi.Content is string s && !IsLanguagePill(s))
                {
                    // Content değerini KORU (API uyumluluğu), sadece ContentTemplate ile çevir
                    if (cbi.ContentTemplate == null || cbi.ContentTemplate == ComboItemDisplayTemplate)
                    {
                        cbi.ContentTemplate = null;
                        cbi.ContentTemplate = ComboItemDisplayTemplate;
                    }
                }
            }
        }

        private static bool LocalizeInlineList(List<Inline> inlines)
        {
            bool hadRun = false;
            foreach (var inl in inlines)
            {
                if (inl is Run r)
                {
                    hadRun = true;
                    if (!string.IsNullOrWhiteSpace(r.Text))
                    {
                        string tx = SyncValue(r, r.Text, OriginalTextProperty, LastTranslatedTextProperty);
                        if (tx != r.Text) r.Text = tx;
                    }
                }
                else if (inl is Span span && span.Inlines != null && span.Inlines.Count > 0)
                {
                    if (LocalizeInlineList(span.Inlines.ToList()))
                        hadRun = true;
                }
            }
            return hadRun;
        }

        private static void Walk(DependencyObject node, HashSet<object> visited)
        {
            if (node == null || !visited.Add(node)) return;

            if (node is Window win)
            {
                if (!string.IsNullOrWhiteSpace(win.Title))
                {
                    string tx = SyncValue(win, win.Title, OriginalTextProperty, LastTranslatedTextProperty);
                    if (tx != win.Title) win.Title = tx;
                }
            }
            else if (node is Page page)
            {
                if (!string.IsNullOrWhiteSpace(page.Title))
                {
                    string tx = SyncValue(page, page.Title, OriginalTextProperty, LastTranslatedTextProperty);
                    if (tx != page.Title) page.Title = tx;
                }
            }
            else if (node is TextBlock tb)
            {
                AttachTextBlockWatcher(tb);
                try
                {
                    var inlineSnapshot = tb.Inlines != null ? tb.Inlines.ToList() : null;
                    if (inlineSnapshot != null && inlineSnapshot.Count >= 1)
                    {
                        bool hadRun = LocalizeInlineList(inlineSnapshot);
                        if (!hadRun && !string.IsNullOrWhiteSpace(tb.Text))
                        {
                            string tx = SyncValue(tb, tb.Text, OriginalTextProperty, LastTranslatedTextProperty);
                            if (tx != tb.Text) tb.Text = tx;
                        }
                    }
                    else if (!string.IsNullOrWhiteSpace(tb.Text))
                    {
                        string tx = SyncValue(tb, tb.Text, OriginalTextProperty, LastTranslatedTextProperty);
                        if (tx != tb.Text) tb.Text = tx;
                    }
                }
                catch { }
            }
            else if (node is ComboBox cmb)
            {
                LocalizeComboBox(cmb);
            }
            else if (node is ComboBoxItem cbi)
            {
                if (cbi.Content is string s && !IsLanguagePill(s))
                {
                    if (cbi.ContentTemplate == null || cbi.ContentTemplate == ComboItemDisplayTemplate)
                    {
                        cbi.ContentTemplate = null;
                        cbi.ContentTemplate = ComboItemDisplayTemplate;
                    }
                }
            }
            else if (node is HeaderedContentControl hcc)
            {
                string hdr = hcc.Header as string;
                if (!string.IsNullOrWhiteSpace(hdr))
                {
                    string tx = SyncValue(hcc, hdr, OriginalTextProperty, LastTranslatedTextProperty);
                    if (tx != hdr) hcc.Header = tx;
                }
                else if (hcc.Header is DependencyObject depHdr)
                {
                    Walk(depHdr, visited);
                }
            }
            else if (node is HeaderedItemsControl hic)
            {
                string hdr = hic.Header as string;
                if (!string.IsNullOrWhiteSpace(hdr))
                {
                    string tx = SyncValue(hic, hdr, OriginalTextProperty, LastTranslatedTextProperty);
                    if (tx != hdr) hic.Header = tx;
                }
                else if (hic.Header is DependencyObject depHdr)
                {
                    Walk(depHdr, visited);
                }
            }
            else if (node is ContentControl cc)
            {
                string s = cc.Content as string;
                if (!string.IsNullOrWhiteSpace(s))
                {
                    string tx = SyncValue(cc, s, OriginalTextProperty, LastTranslatedTextProperty);
                    if (tx != s) cc.Content = tx;
                }
            }

            var fe = node as FrameworkElement;
            if (fe != null)
            {
                string tt = fe.ToolTip as string;
                if (!string.IsNullOrWhiteSpace(tt))
                {
                    string tx = SyncValue(fe, tt, OriginalToolTipProperty, LastTranslatedToolTipProperty);
                    if (tx != tt) fe.ToolTip = tx;
                }
                else if (fe.ToolTip is DependencyObject depTt)
                {
                    Walk(depTt, visited);
                }

                if (fe.ContextMenu != null)
                {
                    Walk(fe.ContextMenu, visited);
                }

                string tag = fe.Tag as string;
                if (!string.IsNullOrWhiteSpace(tag) && (fe is TextBox || fe is PasswordBox || fe is ComboBox))
                {
                    string tx = SyncValue(fe, tag, OriginalTagProperty, LastTranslatedTagProperty);
                    if (tx != tag) fe.Tag = tx;
                }
            }

            if (node is DataGrid dg)
            {
                foreach (var col in dg.Columns.ToList())
                {
                    string hdr = col.Header as string;
                    if (!string.IsNullOrWhiteSpace(hdr))
                    {
                        string tx = SyncValue(col, hdr, OriginalTextProperty, LastTranslatedTextProperty);
                        if (tx != hdr) col.Header = tx;
                    }
                    else if (col.Header is DependencyObject depColHdr)
                    {
                        Walk(depColHdr, visited);
                    }
                }
            }

            if (node is Frame frame && frame.Content is DependencyObject framePage)
            {
                Walk(framePage, visited);
            }

            if (!(node is TextBlock) && !(node is TextElement))
            {
                try
                {
                    var logicalChildren = LogicalTreeHelper.GetChildren(node).Cast<object>().ToList();
                    foreach (object child in logicalChildren)
                    {
                        var depChild = child as DependencyObject;
                        if (depChild != null)
                            Walk(depChild, visited);
                    }
                }
                catch { }
            }

            if (node is Visual || node is System.Windows.Media.Media3D.Visual3D)
            {
                try
                {
                    int count = VisualTreeHelper.GetChildrenCount(node);
                    var vChildren = new List<DependencyObject>(count);
                    for (int i = 0; i < count; i++)
                    {
                        var vChild = VisualTreeHelper.GetChild(node, i);
                        if (vChild != null) vChildren.Add(vChild);
                    }
                    foreach (var vChild in vChildren)
                        Walk(vChild, visited);
                }
                catch { }
            }
        }
    }
}
