using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ZnKeyboard;

/// <summary>
/// One shortcut press: read the selection (or a screenshot's text), ask the AI, show the result,
/// replace or copy on Enter. The card can run the same text again or into another language.
/// </summary>
public sealed class Controller
{
    private readonly ReviewWindow panel = new();
    private CancellationTokenSource? running;
    /// <summary>The text being worked on, kept so ↻ and the language and style menus don't read it again.</summary>
    private (string text, RewriteMode mode, AIClient client)? last;

    public Action OpenSettings { get; set; } = () => { };

    public bool IsPanelVisible => panel.IsVisible;

    /// <summary>A pinned translation card the user has gone back to reading beside.</summary>
    public bool IsPanelPinned => panel.IsVisible && panel.StaysOpen;

    public Controller()
    {
        panel.OnOpenSettings = () => OpenSettings();
        panel.OnRetry = () => { if (last is { } l) Process(l.text, l.mode, l.client); };
        // Whatever was still running for a closed card is dropped: nobody will see it.
        panel.OnDismissed = () => running?.Cancel();
    }

    /// <summary>
    /// The AI 翻译 shortcut, as on the Mac: text selected in a text box is translated to replace it;
    /// text selected while reading (a web page, a document) gets a translation to read instead.
    /// </summary>
    public void RunTranslate() => Start(null);

    /// <summary>Translate the selection, or (<see cref="RewriteMode.IsRead"/>) translate text selected while reading.</summary>
    public void Run(RewriteMode mode) => Start(mode);

    /// <summary>Clears the last card and request, and returns the new request's own cancellation.</summary>
    private CancellationTokenSource Begin()
    {
        // A card left open (pinned, or not yet dismissed) would show the old result while this one is read.
        panel.Close(clearResult: true);
        running?.Cancel();
        last = null;
        panel.OnLanguageChange = _ => { };
        panel.OnStyleChange = _ => { };
        return running = new CancellationTokenSource();
    }

    /// <param name="wanted">What to do, or null to decide by whether the selection is in a text box.</param>
    private async void Start(RewriteMode? wanted)
    {
        // The window whose text is selected; the paste must land there.
        var source = Native.GetForegroundWindow();
        if (Native.IsOwnWindow(source)) source = IntPtr.Zero;
        var cancel = Begin();

        var client = Settings.Current.CreateClient();
        if (client.ApiKey.Length == 0 || !client.HasValidEndpoint)
        {
            panel.ShowError(client.ApiKey.Length == 0 ? L.NeedKey : L.BadEndpoint, offerSettings: true);
            return;
        }

        // What is selected, what kind of place it is in and where it ends, asked together.
        var read = TextBridge.SelectedTextAsync();
        var look = Task.Run(() => TextBridge.InspectFocusedSelection([], wanted?.IsRead ?? true));
        // Most apps answer at once, and the card then opens beside the selection; one that doesn't gets it
        // at the pointer. Either way it is up before the text is read, so the shortcut is seen to work.
        // It never takes focus, so a simulated Ctrl+C still copies from the app.
        await Task.WhenAny(look, Task.Delay(150));
        if (cancel.IsCancellationRequested) return;
        var mode = wanted ?? ModeFor(look);
        panel.Anchor = look.IsCompletedSuccessfully && look.Result.state is TextBridge.SelectionState.Selected or TextBridge.SelectionState.Reading ? look.Result.end : null;
        panel.ShowLoading(mode);
        if (wanted == null && !look.IsCompleted)
        {
            // An app that doesn't answer UI Automation in time is taken for a text box.
            await Task.WhenAny(look, Task.Delay(650));
            if (cancel.IsCancellationRequested) return;
            var now = ModeFor(look);
            if (now.IsRead != mode.IsRead) panel.ShowLoading(mode = now);
        }
        var selection = await read;
        if (cancel.IsCancellationRequested) return;
        if (string.IsNullOrWhiteSpace(selection))
        {
            panel.ShowError(L.NoSelection, offerSettings: false);
            return;
        }

        panel.OnReplace = text => _ = TextBridge.ReplaceSelectionAsync(source, selection, text);
        // Picking another language or style in the card translates the same selection again and remembers it.
        var reading = mode.IsRead;
        panel.OnLanguageChange = language =>
        {
            if (reading) Settings.Current.ScreenshotTarget = language.Code; else Settings.Current.TranslateTarget = language.Code;
            Settings.Current.Save();
            Process(selection, reading ? RewriteMode.Read(language) : RewriteMode.Translate(language, Settings.Current.Style), client);
        };
        panel.OnStyleChange = style =>
        {
            Settings.Current.Style = style;
            Process(selection, RewriteMode.Translate(Settings.Current.Target, style), client);
        };
        // Text already in the reading language (Chinese) goes to English instead, as for screenshots.
        if (reading && mode.Target is { Code: "ZH" or "TW" } && ScreenText.IsMostlyChinese(selection)) mode = RewriteMode.Read(Languages.ByCode("EN"));
        Process(selection, mode, client);
    }

    private static RewriteMode ModeFor(Task<(TextBridge.SelectionState state, System.Windows.Rect? end)> look) =>
        look.IsCompletedSuccessfully && look.Result.state == TextBridge.SelectionState.Reading
            ? RewriteMode.Read(Settings.Current.ReadTarget)
            : RewriteMode.Translate(Settings.Current.Target, Settings.Current.Style);

    /// <summary>
    /// Screenshot translation: drag over part of the screen, read its text on this PC, and translate
    /// it to read. Text already in the reading language (Chinese by default) goes to English instead.
    /// </summary>
    /// <summary>Set while the screen is dimmed for dragging; another screenshot shortcut then does nothing.</summary>
    private bool capturing;

    public async void RunScreenshot()
    {
        if (capturing) return;
        var cancel = Begin();

        // Key and address problems are fixed in Settings, before any dragging.
        var client = Settings.Current.CreateClient();
        if (client.ApiKey.Length == 0 || !client.HasValidEndpoint)
        {
            panel.ShowError(client.ApiKey.Length == 0 ? L.NeedKey : L.BadEndpoint, offerSettings: true);
            return;
        }

        capturing = true;
        System.Drawing.Bitmap? captured;
        try { captured = await ScreenText.SelectRegionAsync(); }
        finally { capturing = false; }
        using var image = captured;
        if (image == null || cancel.IsCancellationRequested) return;
        var target = Settings.Current.ReadTarget;
        var mode = RewriteMode.Read(target, fromScreenshot: true);
        panel.ShowLoading(mode);
        string text;
        try
        {
            text = (await ScreenText.RecognizeAsync(image)).Trim();
        }
        catch (Exception e)
        {
            DebugLog.Note($"OCR failed: {e.GetType().Name} {e.Message}");
            if (!cancel.IsCancellationRequested) panel.ShowError(L.OcrFailed, offerSettings: false);
            return;
        }
        if (cancel.IsCancellationRequested) return;
        if (text.Length == 0)
        {
            panel.ShowError(L.NoTextFound, offerSettings: false);
            return;
        }
        if (target.Code is "ZH" or "TW" && ScreenText.IsMostlyChinese(text)) mode = RewriteMode.Read(Languages.ByCode("EN"), fromScreenshot: true);

        panel.OnLanguageChange = language =>
        {
            Settings.Current.ScreenshotTarget = language.Code;
            Settings.Current.Save();
            Process(text, RewriteMode.Read(language, fromScreenshot: true), client);
        };
        Process(text, mode, client);
    }

    private async void Process(string selection, RewriteMode mode, AIClient client)
    {
        running?.Cancel();
        var cancel = new CancellationTokenSource();
        running = cancel;
        last = (selection, mode, client);
        panel.ShowLoading(mode);
        var (leading, core, trailing) = SplitWhitespace(selection);
        try
        {
            var result = await client.RewriteAsync(core, mode, cancel.Token);
            UsageStats.RecordUse();
            if (cancel.IsCancellationRequested || !panel.IsVisible) return;
            // The original shows above the translation, to copy as well (a screenshot's text especially).
            if (mode.IsRead) panel.ShowResult(result, recognised: selection);
            // Keep the selection's surrounding spaces and line breaks so the paste fits back in.
            else panel.ShowResult(leading + result + trailing);
        }
        catch (RewriteException e)
        {
            if (!cancel.IsCancellationRequested && panel.IsVisible) panel.ShowError(e.Describe(), e.FixableInSettings, canRetry: !e.FixableInSettings);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (!cancel.IsCancellationRequested && panel.IsVisible) panel.ShowError(L.NetworkFailed, offerSettings: false, canRetry: true);
        }
    }

    /// <summary>Splits off leading and trailing whitespace, which the model would drop.</summary>
    private static (string leading, string core, string trailing) SplitWhitespace(string text)
    {
        var leading = new string(text.TakeWhile(char.IsWhiteSpace).ToArray());
        var trailing = new string(text.Reverse().TakeWhile(char.IsWhiteSpace).Reverse().ToArray());
        return (leading, text[leading.Length..^trailing.Length], trailing);
    }
}
