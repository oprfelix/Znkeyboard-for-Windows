using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using Wpf.Ui.Controls;
using Button = Wpf.Ui.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;
using TextBox = System.Windows.Controls.TextBox;

namespace ZnKeyboard;

/// <summary>
/// The Fluent card near the pointer: working, then the result (Enter replaces, Esc closes, Ctrl+C
/// copies) or an error. Translations to read (text selected while reading, or a screenshot, whose
/// recognised text shows above) copy on Enter instead, and have a pin. It never takes focus: the
/// app with the selection keeps it, so the selection is still there to be replaced. Its keys come
/// from a keyboard hook while it is shown; a click anywhere else closes it, unless it is pinned.
/// </summary>
public sealed class ReviewWindow : Window
{
    private readonly SymbolIcon icon = new() { FontSize = 18, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock title = new() { FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox language = new() { Margin = new Thickness(8, 0, 0, 0), MinWidth = 140, VerticalAlignment = VerticalAlignment.Center };
    /// <summary>How a translation to send sounds; hidden for translations to read, which stay faithful.</summary>
    private readonly ComboBox style = new() { Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = L.TranslateStyleTitle };
    private readonly Button close;
    private bool updatingLanguage;
    // Near the bottom of the screen the card opens above the pointer and grows upward from this edge.
    private bool growsUp;
    private double bottomEdge;
    private Rect workArea;

    /// <summary>Where the selection ends on screen (device pixels), when the app reports it; used once, by the next appearance.</summary>
    public Rect? Anchor { get; set; }
    private readonly StackPanel body = new();
    private readonly StackPanel leftButtons = new() { Orientation = Orientation.Horizontal };
    private readonly StackPanel rightButtons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly Border card;
    private RewriteMode mode = RewriteMode.Translate(Languages.ByCode("EN"), TranslateStyle.Auto);
    private string? result;
    private string? original;
    private readonly Button pin;
    /// <summary>A translation to read is showing, which the pin can keep open.</summary>
    private bool pinnable;
    /// <summary>Pinned and clicked away from: the keyboard is the other app's again.</summary>
    private bool keysReleased;
    private Native.HookProc? keyboardProc, mouseProc; // Kept alive while the hooks use them.
    private IntPtr keyboardHook, mouseHook;

    public Action<string> OnReplace { get; set; } = _ => { };
    public Action OnOpenSettings { get; set; } = () => { };
    /// <summary>The user picked another target language in the header; translate again.</summary>
    public Action<TranslateLanguage> OnLanguageChange { get; set; } = _ => { };
    /// <summary>The user picked another style in the header; translate again.</summary>
    public Action<TranslateStyle> OnStyleChange { get; set; } = _ => { };
    /// <summary>The card went away, however it was closed: its request is then no longer wanted.</summary>
    public Action OnDismissed { get; set; } = () => { };
    /// <summary>Run the same text again (↻, or Try Again after an error).</summary>
    public Action OnRetry { get; set; } = () => { };

    /// <summary>Clicks elsewhere leave it open: a translation to read, with the pin on (remembered).</summary>
    public bool StaysOpen => pinnable && Settings.Current.PinTranslationCard;

    public ReviewWindow()
    {
        // The card grows as the result arrives: keep its anchored edge, and keep it on screen.
        SizeChanged += (_, _) => { if (IsVisible) KeepOnScreen(); };
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        // Room for the longest language and style names side by side in the header.
        Width = 540;
        SizeToContent = SizeToContent.Height;
        FontFamily = new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI, Segoe UI");
        FontSize = 14;

        close = new Button
        {
            Icon = new SymbolIcon(SymbolRegular.Dismiss16),
            Appearance = ControlAppearance.Transparent,
            Padding = new Thickness(6),
            VerticalAlignment = VerticalAlignment.Center,
        };
        close.Click += (_, _) => Close(clearResult: true);
        pin = new Button
        {
            Icon = new SymbolIcon(SymbolRegular.Pin16),
            Appearance = ControlAppearance.Transparent,
            Padding = new Thickness(6),
            Margin = new Thickness(0, 0, 2, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        pin.Click += (_, _) =>
        {
            Settings.Current.PinTranslationCard = !Settings.Current.PinTranslationCard;
            Settings.Current.Save();
            UpdatePin();
        };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 12), LastChildFill = false };
        DockPanel.SetDock(close, Dock.Right);
        DockPanel.SetDock(pin, Dock.Right);
        header.Children.Add(close);
        header.Children.Add(pin);
        header.Children.Add(icon);
        header.Children.Add(title);
        header.Children.Add(language);
        header.Children.Add(style);

        var footer = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        footer.Children.Add(leftButtons);
        footer.Children.Add(rightButtons);

        card = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18, 14, 14, 16),
            Margin = new Thickness(16, 12, 16, 24),
            Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Direction = 270, Opacity = 0.22 },
            RenderTransformOrigin = new Point(0.5, 0),
            RenderTransform = new ScaleTransform(1, 1),
            Child = new StackPanel { Children = { header, body, footer } },
        };
        card.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "SurfaceStrokeColorFlyoutBrush");
        card.SetResourceReference(TextElement.ForegroundProperty, "TextFillColorPrimaryBrush");
        icon.SetResourceReference(ForegroundProperty, "AccentTextFillColorPrimaryBrush");
        Content = card;

        language.SelectionChanged += (_, _) =>
        {
            if (!updatingLanguage && language.SelectedIndex >= 0) OnLanguageChange(Languages.All[language.SelectedIndex]);
        };
        style.SelectionChanged += (_, _) =>
        {
            if (!updatingLanguage && style.SelectedIndex >= 0) OnStyleChange(TranslateStyles.All[style.SelectedIndex]);
        };
        card.MouseLeftButtonDown += (_, e) =>
        {
            if (e.OriginalSource is not (Border or StackPanel or DockPanel or Grid)) return;
            DragMove();
            // Where the user put it: grow downward from there, and stay inside that monitor (the pointer's).
            var (_, scale, work) = Native.CursorAndMonitor();
            workArea = new Rect(work.Left / scale, work.Top / scale, (work.Right - work.Left) / scale, (work.Bottom - work.Top) / scale);
            growsUp = false;
            KeepOnScreen();
        };
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var style = Native.GetWindowLongPtr(handle, Native.GWL_EXSTYLE).ToInt64();
            Native.SetWindowLongPtr(handle, Native.GWL_EXSTYLE, new IntPtr(style | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));
        };
        IsVisibleChanged += (_, _) => { if (IsVisible) InstallHooks(); else RemoveHooks(); };
    }

    private void InstallHooks()
    {
        if (keyboardHook != IntPtr.Zero) return;
        keyboardProc = KeyboardHook;
        mouseProc = MouseHook;
        var module = Native.GetModuleHandle(null);
        keyboardHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, keyboardProc, module, 0);
        mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, mouseProc, module, 0);
    }

    private void RemoveHooks()
    {
        if (keyboardHook != IntPtr.Zero) Native.UnhookWindowsHookEx(keyboardHook);
        if (mouseHook != IntPtr.Zero) Native.UnhookWindowsHookEx(mouseHook);
        keyboardHook = mouseHook = IntPtr.Zero;
    }

    /// <summary>Takes Enter, Esc and Ctrl+C for the card (so they don't reach the app); lets everything else through.</summary>
    private IntPtr KeyboardHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && !keysReleased && wParam.ToInt32() is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN)
        {
            var data = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            // Simulated keys are ZnKeyboard reading a new selection (Ctrl+C) or pasting: never the card's.
            if ((data.Flags & Native.LLKHF_INJECTED) != 0) return Native.CallNextHookEx(keyboardHook, code, wParam, lParam);
            var vk = data.VkCode;
            var hasResult = result != null;
            if (vk == 0x1B)
            {
                Dispatcher.BeginInvoke(() => Close(clearResult: true));
                return new IntPtr(1);
            }
            if (vk == 0x0D && hasResult && !language.IsDropDownOpen && !style.IsDropDownOpen)
            {
                Dispatcher.BeginInvoke(Primary);
                return new IntPtr(1);
            }
            if (vk == 0x43 && hasResult && Native.IsDown(Native.VK_CONTROL) && !Native.IsDown(Native.VK_MENU))
            {
                Dispatcher.BeginInvoke(() => Copy(result));
                return new IntPtr(1);
            }
        }
        return Native.CallNextHookEx(keyboardHook, code, wParam, lParam);
    }

    /// <summary>
    /// A click outside the card (and its lists) closes it; clicking into the text would move
    /// the selection anyway. A pinned card stays, and stops taking Enter, Esc and Ctrl+C from the app clicked.
    /// </summary>
    private IntPtr MouseHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && wParam.ToInt32() is Native.WM_LBUTTONDOWN or 0x204 /* WM_RBUTTONDOWN */)
        {
            var point = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam).Point;
            if (!Native.IsOwnWindowAt(point))
            {
                if (StaysOpen) keysReleased = true;
                else Dispatcher.BeginInvoke(() => Close(clearResult: true));
            }
        }
        return Native.CallNextHookEx(mouseHook, code, wParam, lParam);
    }

    /// <summary>Back to the placeholder for <paramref name="next"/>; the card stays where the user put it.</summary>
    public void ShowLoading(RewriteMode next)
    {
        mode = next;
        result = null;
        original = null;
        pinnable = next.IsRead;
        keysReleased = false;
        UpdatePin();
        var target = next.Target;
        icon.Symbol = next.FromScreenshot ? SymbolRegular.ScanText24 : SymbolRegular.Translate24;
        title.Text = next.FromScreenshot ? L.ScreenshotTranslateTo : next.IsRead ? L.ReadShort : L.TranslateShort;
        updatingLanguage = true;
        language.Visibility = target == null ? Visibility.Collapsed : Visibility.Visible;
        language.ItemsSource = Languages.All.Select(l => l.Label).ToList();
        if (target != null) language.SelectedIndex = Languages.All.ToList().FindIndex(l => l.Code == target.Code);
        style.Visibility = next.IsRead ? Visibility.Collapsed : Visibility.Visible;
        style.ItemsSource = TranslateStyles.All.Select(L.StyleName).ToList();
        style.SelectedIndex = Array.IndexOf(TranslateStyles.All, next.Style);
        style.ToolTip = L.TranslateStyleTitle;
        close.ToolTip = L.CloseHint;
        language.IsEnabled = style.IsEnabled = false;
        updatingLanguage = false;

        body.Children.Clear();
        body.Children.Add(Skeleton());
        leftButtons.Children.Clear();
        rightButtons.Children.Clear();
        Appear();
    }

    /// <summary><paramref name="recognised"/>: the screenshot's text, shown above the translation.</summary>
    public void ShowResult(string text, string? recognised = null)
    {
        result = text;
        original = recognised;
        language.IsEnabled = style.IsEnabled = true;
        body.Children.Clear();
        if (recognised != null)
        {
            body.Children.Add(Caption(L.OriginalText));
            body.Children.Add(ReadOnlyText(recognised, maxHeight: 120, secondary: true));
            var divider = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10) };
            divider.SetResourceReference(Border.BackgroundProperty, "DividerStrokeColorDefaultBrush");
            body.Children.Add(divider);
        }
        body.Children.Add(ReadOnlyText(text, maxHeight: 360, secondary: false));

        leftButtons.Children.Clear();
        rightButtons.Children.Clear();
        if (mode.IsRead)
        {
            copyOriginal = TextButton(L.CopyOriginal, SymbolRegular.TextQuote20, () => Copy(original));
            if (recognised != null) leftButtons.Children.Add(copyOriginal);
            leftButtons.Children.Add(IconButton(SymbolRegular.ArrowClockwise20, L.Regenerate, () => OnRetry()));
            copyTranslation = PrimaryButton(L.CopyTranslation + "   ↵", Primary);
            rightButtons.Children.Add(copyTranslation);
        }
        else
        {
            leftButtons.Children.Add(IconButton(SymbolRegular.Copy20, L.CopyHint, () => Copy(result)));
            leftButtons.Children.Add(IconButton(SymbolRegular.ArrowClockwise20, L.Regenerate, () => OnRetry()));
            rightButtons.Children.Add(PrimaryButton(L.Replace + "   ↵", Primary));
        }
        Appear();
    }

    public void ShowError(string message, bool offerSettings, bool canRetry = false)
    {
        result = null;
        // An error isn't worth keeping on screen.
        pinnable = false;
        keysReleased = false;
        UpdatePin();
        // Another language or style is another try, so only where trying again makes sense.
        language.IsEnabled = style.IsEnabled = canRetry;
        body.Children.Clear();
        var warning = new SymbolIcon(SymbolRegular.Warning20) { FontSize = 18, Margin = new Thickness(0, 1, 10, 0), VerticalAlignment = VerticalAlignment.Top };
        warning.SetResourceReference(ForegroundProperty, "SystemFillColorCautionBrush");
        var text = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
        text.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
        var row = new DockPanel();
        row.Children.Add(warning);
        row.Children.Add(text);
        body.Children.Add(row);

        leftButtons.Children.Clear();
        rightButtons.Children.Clear();
        if (canRetry) rightButtons.Children.Add(TextButton(L.Retry, SymbolRegular.ArrowClockwise20, () => OnRetry()));
        if (offerSettings) rightButtons.Children.Add(PrimaryButton(L.OpenSettings, () => { Close(clearResult: true); OnOpenSettings(); }));
        Appear();
    }

    /// <summary>The pin shows on translations to read, filled and in the accent colour while on.</summary>
    private void UpdatePin()
    {
        var on = Settings.Current.PinTranslationCard;
        pin.Visibility = pinnable ? Visibility.Visible : Visibility.Collapsed;
        pin.ToolTip = on ? L.UnpinCard : L.PinCard;
        if (pin.Icon is SymbolIcon symbol)
        {
            symbol.Filled = on;
            if (on) symbol.SetResourceReference(ForegroundProperty, "AccentTextFillColorPrimaryBrush");
            else symbol.ClearValue(ForegroundProperty);
        }
        // Unpinned after clicking away: the next click elsewhere closes it, and keys are the card's until then.
        if (!on) keysReleased = false;
    }

    public void Close(bool clearResult)
    {
        if (clearResult) result = null;
        if (!IsVisible) return;
        Hide();
        OnDismissed();
    }

    private void Primary()
    {
        if (result is not { } text) return;
        if (mode.IsRead)
        {
            Copy(text);
            return;
        }
        Close(clearResult: true);
        OnReplace(text);
    }

    private Button? copyOriginal, copyTranslation;

    /// <summary>Copies <paramref name="text"/>. A pinned card stays, its button saying 已复制 for a moment; any other closes.</summary>
    private void Copy(string? text)
    {
        var copied = text != null && TextBridge.TrySetClipboard(() => Clipboard.SetText(text));
        if (!StaysOpen)
        {
            Close(clearResult: true);
            return;
        }
        // Another app holding the clipboard: don't claim it was copied.
        if (!copied) return;
        // The same text in both reads as the translation, which is what Enter and Ctrl+C copy.
        if (text == result) Confirm(copyTranslation, L.CopyTranslation + "   ↵", null);
        else Confirm(copyOriginal, L.CopyOriginal, SymbolRegular.TextQuote20);
    }

    private static async void Confirm(Button? button, string label, SymbolRegular? symbol)
    {
        if (button == null) return;
        // The button keeps its width, so nothing beside it moves.
        button.MinWidth = button.ActualWidth;
        button.Content = L.Copied;
        button.Icon = new SymbolIcon(SymbolRegular.Checkmark20);
        await System.Threading.Tasks.Task.Delay(1500);
        button.Content = label;
        button.Icon = symbol is { } original ? new SymbolIcon(original) : null;
    }

    /// <summary>Shows the card near the pointer with a short fade and grow; already visible, it only re-lays out.</summary>
    private void Appear()
    {
        if (IsVisible) return;
        PlaceAtCursor();
        card.Opacity = 0;
        var scale = (ScaleTransform)card.RenderTransform;
        scale.ScaleX = scale.ScaleY = 0.96;
        Show();
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(180);
        card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1, duration) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1, duration) { EasingFunction = ease });
    }

    /// <summary>Three pulsing placeholder lines while the AI works.</summary>
    private static UIElement Skeleton()
    {
        var lines = new StackPanel { Margin = new Thickness(0, 4, 0, 4) };
        foreach (var (width, delay) in new[] { (1.0, 0), (0.9, 120), (0.6, 240) })
        {
            var bar = new Border { Height = 10, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 0, 10), HorizontalAlignment = HorizontalAlignment.Left };
            bar.SetResourceReference(Border.BackgroundProperty, "SubtleFillColorSecondaryBrush");
            bar.Loaded += (_, _) => bar.Width = Math.Max(40, (bar.Parent as FrameworkElement)?.ActualWidth * width ?? 300);
            bar.BeginAnimation(OpacityProperty, new DoubleAnimation(0.35, 1, TimeSpan.FromMilliseconds(700))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromMilliseconds(delay),
            });
            lines.Children.Add(bar);
        }
        lines.SetValue(AutomationProperties.NameProperty, L.Working);
        return lines;
    }

    private static TextBlock Caption(string text)
    {
        var caption = new TextBlock { Text = text, FontSize = 12, Margin = new Thickness(0, 0, 0, 4) };
        caption.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorTertiaryBrush");
        return caption;
    }

    /// <summary>Selectable text without the Fluent text box frame.</summary>
    private static UIElement ReadOnlyText(string text, double maxHeight, bool secondary)
    {
        var box = new TextBox
        {
            Style = new Style(typeof(TextBox)),
            Text = text,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Padding = new Thickness(0),
            FontSize = secondary ? 13 : 14,
        };
        box.SetResourceReference(ForegroundProperty, secondary ? "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush");
        box.SetResourceReference(TextBox.CaretBrushProperty, "TextFillColorPrimaryBrush");
        return new ScrollViewer { MaxHeight = maxHeight, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = box };
    }

    private static Button IconButton(SymbolRegular symbol, string tip, Action action)
    {
        var button = new Button { Icon = new SymbolIcon(symbol), ToolTip = tip, Padding = new Thickness(9, 7, 9, 7), Margin = new Thickness(0, 0, 6, 0) };
        button.Click += (_, _) => action();
        return button;
    }

    private static Button TextButton(string label, SymbolRegular symbol, Action action)
    {
        var button = new Button { Content = label, Icon = new SymbolIcon(symbol), Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(0, 0, 6, 0) };
        button.Click += (_, _) => action();
        return button;
    }

    private static Button PrimaryButton(string label, Action action)
    {
        var button = new Button { Content = label, Appearance = ControlAppearance.Primary, Padding = new Thickness(16, 7, 16, 7), Margin = new Thickness(6, 0, 0, 0) };
        button.Click += (_, _) => action();
        return button;
    }

    /// <summary>A typical result's height (DIPs); with less room than this below the pointer, the card opens upward.</summary>
    private const double RoomForResult = 320;

    /// <summary>Just below and right of the pointer, or above it near the bottom of the screen; kept inside the work area.</summary>
    private void PlaceAtCursor()
    {
        // Under the selection when the app said where it is (Ctrl+A leaves the pointer anywhere), else the pointer.
        var (cursor, cursorScale, cursorWork) = Native.CursorAndMonitor();
        double scale;
        Native.RECT work;
        double x, below, above;
        if (Anchor is { IsEmpty: false } anchor)
        {
            (scale, work) = Native.MonitorAt(new Native.POINT { X = (int)anchor.Left, Y = (int)anchor.Bottom });
            x = anchor.Left / scale;
            below = anchor.Bottom / scale + 6;
            above = anchor.Top / scale - 6;
        }
        else
        {
            (scale, work) = (cursorScale, cursorWork);
            x = cursor.X / scale;
            below = cursor.Y / scale + 4;
            above = cursor.Y / scale - 8;
        }
        Anchor = null;
        workArea = new Rect(work.Left / scale, work.Top / scale, (work.Right - work.Left) / scale, (work.Bottom - work.Top) / scale);
        UpdateLayout();
        var height = ActualHeight > 0 ? ActualHeight : 200;
        var roomBelow = workArea.Bottom - below;
        var roomAbove = above - workArea.Top;
        growsUp = roomBelow < RoomForResult && roomAbove > roomBelow;
        bottomEdge = above;
        Left = Math.Min(Math.Max(x - 8, workArea.Left), workArea.Right - Width);
        Top = growsUp ? bottomEdge - height : below;
        KeepOnScreen();
    }

    /// <summary>Inside the work area on every side, keeping the bottom edge where it was when the card opened upward.</summary>
    private void KeepOnScreen()
    {
        if (workArea.IsEmpty) return;
        var height = ActualHeight > 0 ? ActualHeight : 200;
        if (growsUp) Top = bottomEdge - height;
        Top = Math.Max(Math.Min(Top, workArea.Bottom - height - 8), workArea.Top);
        Left = Math.Max(Math.Min(Left, workArea.Right - Width), workArea.Left);
    }
}
