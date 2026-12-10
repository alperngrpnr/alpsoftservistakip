using alpsoftservistakip_Phone_.Services;
using Microsoft.Maui.Controls.Shapes;

namespace alpsoftservistakip_Phone_.Controls;

/// <summary>
/// Android sistem diyalogları yerine uygulamanın koyu saydam cam (Glassmorphism) temasına uygun
/// özel Alert, Confirm, Prompt ve ActionSheet/Picker modal yardımcısı.
/// </summary>
public static class GlassModal
{
    public static Task AlertAsync(Page host, string title, string message, string okText = "Tamam")
    {
        var tcs = new TaskCompletionSource<bool>();
        var btnOk = MakePrimaryButton(LocalizationService.T(okText));
        var modal = BuildShell(LocalizationService.T(title), LocalizationService.T(message), null, new[] { btnOk }, () => tcs.TrySetResult(true));
        btnOk.Clicked += async (_, _) => { await CloseAsync(host, modal); tcs.TrySetResult(true); };
        _ = OpenAsync(host, modal, onClosedOrFailed: () => tcs.TrySetResult(true));
        return tcs.Task;
    }

    public static Task<bool> ConfirmAsync(Page host, string title, string message, string accept = "Evet", string cancel = "İptal")
    {
        var tcs = new TaskCompletionSource<bool>();
        var btnCancel = MakeSecondaryButton(LocalizationService.T(cancel));
        var btnOk = MakePrimaryButton(LocalizationService.T(accept));
        var modal = BuildShell(LocalizationService.T(title), LocalizationService.T(message), null, new[] { btnCancel, btnOk }, () => tcs.TrySetResult(false));
        btnCancel.Clicked += async (_, _) => { await CloseAsync(host, modal); tcs.TrySetResult(false); };
        btnOk.Clicked += async (_, _) => { await CloseAsync(host, modal); tcs.TrySetResult(true); };
        _ = OpenAsync(host, modal, onClosedOrFailed: () => tcs.TrySetResult(false));
        return tcs.Task;
    }

    public static Task<string?> PromptAsync(
        Page host,
        string title,
        string message,
        string accept = "Tamam",
        string cancel = "İptal",
        string initialValue = "",
        Keyboard? keyboard = null)
    {
        var tcs = new TaskCompletionSource<string?>();
        var entry = new Entry
        {
            Text = initialValue,
            Keyboard = keyboard ?? Keyboard.Default,
            TextColor = Colors.White,
            PlaceholderColor = Color.FromArgb("#64748B"),
            FontSize = 15,
            BackgroundColor = Colors.Transparent
        };
        var inputBox = new Border
        {
            BackgroundColor = Color.FromArgb("#14FFFFFF"),
            Stroke = new SolidColorBrush(Color.FromArgb("#30FFFFFF")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(14, 6),
            MinimumHeightRequest = 46,
            Content = entry
        };

        var btnCancel = MakeSecondaryButton(LocalizationService.T(cancel));
        var btnOk = MakePrimaryButton(LocalizationService.T(accept));
        var modal = BuildShell(LocalizationService.T(title), LocalizationService.T(message), inputBox, new[] { btnCancel, btnOk }, () => tcs.TrySetResult(null), hasInputs: true);
        AttachIosKeyboardLift(modal, entry);
        btnCancel.Clicked += async (_, _) => { await CloseAsync(host, modal); tcs.TrySetResult(null); };
        btnOk.Clicked += async (_, _) => { await CloseAsync(host, modal); tcs.TrySetResult(entry.Text); };
        entry.Completed += async (_, _) => { await CloseAsync(host, modal); tcs.TrySetResult(entry.Text); };
        _ = OpenAsync(host, modal, () => entry.Focus());
        return tcs.Task;
    }

    public sealed class GlassFormField
    {
        public string Key { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string Placeholder { get; init; } = string.Empty;
        public string InitialValue { get; init; } = string.Empty;
        public Keyboard? Keyboard { get; init; }
        public bool IsRequired { get; init; }
        public bool IsPassword { get; init; }
        public IReadOnlyList<string>? Options { get; init; }
    }

    public static Task<Dictionary<string, string>?> FormAsync(
        Page host,
        string title,
        IReadOnlyList<GlassFormField> fields,
        string accept = "Kaydet",
        string cancel = "İptal",
        string? subtitle = null)
    {
        var tcs = new TaskCompletionSource<Dictionary<string, string>?>();
        var formStack = new VerticalStackLayout { Spacing = 10 };
        var valueGetters = new Dictionary<string, Func<string>>();
        var errorLabel = new Label
        {
            TextColor = Color.FromArgb("#FCA5A5"),
            FontSize = 12,
            IsVisible = false
        };

        Entry? firstEntry = null;
        var allEntries = new List<Entry>();

        foreach (var field in fields)
        {
            var translatedLabel = LocalizationService.T(field.Label);
            formStack.Children.Add(new Label
            {
                Text = field.IsRequired ? $"{translatedLabel} *" : translatedLabel,
                TextColor = Color.FromArgb("#CBD5E1"),
                FontSize = 12,
                FontAttributes = FontAttributes.Bold
            });

            if (field.Options != null && field.Options.Count > 0)
            {
                var selected = !string.IsNullOrWhiteSpace(field.InitialValue)
                    ? field.InitialValue
                    : field.Options[0];

                var wrap = new FlexLayout
                {
                    Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                    JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start
                };

                var chipBorders = new List<(Border border, Label lbl, string val)>();
                foreach (var opt in field.Options)
                {
                    bool isSel = string.Equals(opt, selected, StringComparison.OrdinalIgnoreCase);
                    var lbl = new Label
                    {
                        Text = LocalizationService.T(opt),
                        FontSize = 12,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = isSel ? Color.FromArgb("#0B0F17") : Colors.White
                    };
                    var chip = new Border
                    {
                        BackgroundColor = isSel ? Color.FromArgb("#FFD026") : Color.FromArgb("#14FFFFFF"),
                        Stroke = new SolidColorBrush(Color.FromArgb(isSel ? "#FFD026" : "#30FFFFFF")),
                        StrokeThickness = 1,
                        StrokeShape = new RoundRectangle { CornerRadius = 12 },
                        Padding = new Thickness(12, 7),
                        Margin = new Thickness(0, 0, 6, 6),
                        Content = lbl
                    };
                    var captured = opt;
                    chip.GestureRecognizers.Add(new TapGestureRecognizer
                    {
                        Command = new Command(() =>
                        {
                            selected = captured;
                            foreach (var (b, l, v) in chipBorders)
                            {
                                bool act = string.Equals(v, selected, StringComparison.OrdinalIgnoreCase);
                                b.BackgroundColor = act ? Color.FromArgb("#FFD026") : Color.FromArgb("#14FFFFFF");
                                b.Stroke = new SolidColorBrush(Color.FromArgb(act ? "#FFD026" : "#30FFFFFF"));
                                l.TextColor = act ? Color.FromArgb("#0B0F17") : Colors.White;
                            }
                        })
                    });
                    chipBorders.Add((chip, lbl, opt));
                    wrap.Children.Add(chip);
                }
                formStack.Children.Add(wrap);
                valueGetters[field.Key] = () => selected;
            }
            else
            {
                var entry = new Entry
                {
                    Text = field.InitialValue,
                    Placeholder = LocalizationService.T(string.IsNullOrWhiteSpace(field.Placeholder) ? field.Label : field.Placeholder),
                    Keyboard = field.Keyboard ?? Keyboard.Default,
                    IsPassword = field.IsPassword,
                    TextColor = Colors.White,
                    PlaceholderColor = Color.FromArgb("#64748B"),
                    FontSize = 14,
                    BackgroundColor = Colors.Transparent
                };
                firstEntry ??= entry;
                allEntries.Add(entry);
                formStack.Children.Add(new Border
                {
                    BackgroundColor = Color.FromArgb("#14FFFFFF"),
                    Stroke = new SolidColorBrush(Color.FromArgb("#30FFFFFF")),
                    StrokeThickness = 1,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    Padding = new Thickness(14, 4),
                    MinimumHeightRequest = 46,
                    Content = entry
                });
                valueGetters[field.Key] = () => entry.Text?.Trim() ?? string.Empty;
            }
        }

        formStack.Children.Add(errorLabel);

        var btnCancel = MakeSecondaryButton(LocalizationService.T(cancel));
        var btnOk = MakePrimaryButton(LocalizationService.T(accept));
        var modal = BuildShell(LocalizationService.T(title), LocalizationService.T(subtitle ?? string.Empty), formStack, new[] { btnCancel, btnOk }, () => tcs.TrySetResult(null), hasInputs: true);
        foreach (var ent in allEntries)
            AttachIosKeyboardLift(modal, ent);

        btnCancel.Clicked += async (_, _) => { await CloseAsync(host, modal); tcs.TrySetResult(null); };
        btnOk.Clicked += async (_, _) =>
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in fields)
            {
                var val = valueGetters[f.Key]();
                if (f.IsRequired && string.IsNullOrWhiteSpace(val))
                {
                    var lbl = LocalizationService.T(f.Label);
                    errorLabel.Text = LocalizationService.CurrentLang switch
                    {
                        "en" => $"Please fill in '{lbl}'.",
                        "de" => $"Bitte '{lbl}' ausfüllen.",
                        "sq" => $"Ju lutemi plotësoni '{lbl}'.",
                        "pl" => $"Proszę wypełnić pole '{lbl}'.",
                        _ => $"Lütfen '{lbl}' alanını doldurun."
                    };
                    errorLabel.IsVisible = true;
                    return;
                }
                result[f.Key] = val;
            }
            await CloseAsync(host, modal);
            tcs.TrySetResult(result);
        };

        _ = OpenAsync(host, modal, () => firstEntry?.Focus());
        return tcs.Task;
    }

    public static Task<string?> SheetAsync(
        Page host,
        string title,
        string cancel = "İptal",
        string? destruction = null,
        params string[] buttons)
    {
        var tcs = new TaskCompletionSource<string?>();
        var listStack = new VerticalStackLayout { Spacing = 8 };
        ContentPage? modalRef = null;

        foreach (var item in buttons.Where(b => !string.IsNullOrWhiteSpace(b)))
        {
            var btn = new Button
            {
                Text = LocalizationService.T(item),
                BackgroundColor = Color.FromArgb("#14FFFFFF"),
                BorderColor = new Color(1, 1, 1, 0.16f),
                BorderWidth = 1,
                TextColor = Colors.White,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 12,
                HeightRequest = 44
            };
            var captured = item;
            btn.Clicked += async (_, _) =>
            {
                if (modalRef != null) await CloseAsync(host, modalRef);
                tcs.TrySetResult(captured);
            };
            listStack.Children.Add(btn);
        }

        if (!string.IsNullOrWhiteSpace(destruction))
        {
            var btnDel = new Button
            {
                Text = LocalizationService.T(destruction),
                BackgroundColor = Color.FromArgb("#28EF4444"),
                BorderColor = Color.FromArgb("#66EF4444"),
                BorderWidth = 1,
                TextColor = Color.FromArgb("#FCA5A5"),
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 12,
                HeightRequest = 44
            };
            btnDel.Clicked += async (_, _) =>
            {
                if (modalRef != null) await CloseAsync(host, modalRef);
                tcs.TrySetResult(destruction);
            };
            listStack.Children.Add(btnDel);
        }

        var scroll = new ScrollView { MaximumHeightRequest = 340, Content = listStack };
        var btnCancel = MakeSecondaryButton(LocalizationService.T(cancel));
        modalRef = BuildShell(LocalizationService.T(title), string.Empty, scroll, new[] { btnCancel }, () => tcs.TrySetResult(cancel));
        btnCancel.Clicked += async (_, _) => { await CloseAsync(host, modalRef); tcs.TrySetResult(cancel); };
        _ = OpenAsync(host, modalRef);
        return tcs.Task;
    }

    private static void AttachIosKeyboardLift(ContentPage modal, Entry entry)
    {
#if IOS
        if (modal is not ModalHostPage mh) return;
        entry.Focused += (_, _) =>
        {
            if (mh.CardView != null)
                _ = mh.CardView.TranslateToAsync(0, -70, 180, Easing.CubicOut);
        };
        entry.Unfocused += (_, _) =>
        {
            if (mh.CardView != null)
                _ = mh.CardView.TranslateToAsync(0, 0, 160, Easing.CubicOut);
        };
#endif
    }

    private static ContentPage BuildShell(string title, string message, View? body, IReadOnlyList<Button> actions, Action onBack, bool hasInputs = false)
    {
        var cardStack = new VerticalStackLayout { Spacing = hasInputs ? 12 : 14 };
        cardStack.Children.Add(new Label
        {
            Text = title,
            TextColor = Color.FromArgb("#FFD026"),
            FontSize = 17,
            FontAttributes = FontAttributes.Bold
        });

        if (!string.IsNullOrWhiteSpace(message))
        {
            cardStack.Children.Add(new Label
            {
                Text = message,
                TextColor = Color.FromArgb("#CBD5E1"),
                FontSize = 13
            });
        }

        if (body != null)
        {
            if (hasInputs && body is not ScrollView)
            {
                cardStack.Children.Add(new ScrollView
                {
                    MaximumHeightRequest = 300,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Default,
                    Content = body
                });
            }
            else
            {
                cardStack.Children.Add(body);
            }
        }

        if (actions.Count == 1)
        {
            cardStack.Children.Add(actions[0]);
        }
        else if (actions.Count > 1)
        {
            var grid = new Grid { ColumnSpacing = 10 };
            for (int i = 0; i < actions.Count; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                grid.Add(actions[i], i, 0);
            }
            cardStack.Children.Add(grid);
        }

        var card = new Border
        {
            BackgroundColor = Color.FromArgb("#F00E1629"),
            Stroke = new SolidColorBrush(Color.FromArgb("#36FFFFFF")),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            Padding = new Thickness(hasInputs ? 18 : 20),
            Margin = Thickness.Zero,
            MaximumWidthRequest = 400,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            Opacity = 0,
            Scale = 0.92,
            Content = cardStack
        };

        var container = new Grid
        {
            Padding = new Thickness(18, 56, 18, 36),
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            Children = { card }
        };

        var root = new Grid
        {
            BackgroundColor = Color.FromArgb("#B8040710"),
            Children = { container }
        };

        var page = new ModalHostPage(onBack)
        {
            BackgroundColor = Colors.Transparent,
            Content = root
        };
        page.CardView = card;
        return page;
    }

    private static async Task OpenAsync(Page host, ContentPage modal, Action? afterOpen = null, Action? onClosedOrFailed = null)
    {
        try
        {
            if (host == null || host.Window == null || host.Handler == null)
            {
                onClosedOrFailed?.Invoke();
                return;
            }

            await host.Navigation.PushModalAsync(modal, animated: false);
            if (modal is ModalHostPage mh && mh.CardView != null)
            {
                await Task.WhenAll(
                    mh.CardView.FadeToAsync(1, 180, Easing.CubicOut),
                    mh.CardView.ScaleToAsync(1.0, 200, Easing.SpringOut));
            }
            if (afterOpen != null)
            {
                await Task.Delay(80);
                afterOpen.Invoke();
            }
        }
        catch
        {
            onClosedOrFailed?.Invoke();
        }
    }

    private static async Task CloseAsync(Page host, ContentPage modal)
    {
        try
        {
            if (modal is ModalHostPage mh && mh.CardView != null)
            {
                await Task.WhenAll(
                    mh.CardView.FadeToAsync(0, 120, Easing.CubicIn),
                    mh.CardView.ScaleToAsync(0.94, 120, Easing.CubicIn));
            }
        }
        catch { }

        try
        {
            if (host?.Navigation != null && host.Navigation.ModalStack.Contains(modal))
                await host.Navigation.PopModalAsync(animated: false);
        }
        catch { }
    }

    private static Button MakePrimaryButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb("#FFD026"),
        TextColor = Color.FromArgb("#0B0F17"),
        FontAttributes = FontAttributes.Bold,
        FontSize = 13,
        CornerRadius = 12,
        HeightRequest = 44
    };

    private static Button MakeSecondaryButton(string text) => new()
    {
        Text = text,
        BackgroundColor = Color.FromArgb("#1CFFFFFF"),
        BorderColor = Color.FromArgb("#30FFFFFF"),
        BorderWidth = 1,
        TextColor = Colors.White,
        FontAttributes = FontAttributes.Bold,
        FontSize = 13,
        CornerRadius = 12,
        HeightRequest = 44
    };

    private class ModalHostPage : ContentPage
    {
        private readonly Action _onBack;
        public Border? CardView { get; set; }
        public ModalHostPage(Action onBack) { _onBack = onBack; }
        protected override bool OnBackButtonPressed()
        {
            _onBack();
            _ = Navigation.PopModalAsync(animated: false);
            return true;
        }
    }
}
