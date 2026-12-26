using System.Globalization;

namespace ZnKeyboard;

/// <summary>UI text in Chinese or English, following the language setting ("system" uses Windows').</summary>
public static class L
{
    public static bool IsChinese => Settings.Current.UiLanguage switch
    {
        "zh" => true,
        "en" => false,
        _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh",
    };

    private static string T(string zh, string en) => IsChinese ? zh : en;

    // Tray menu
    public static string TranslateTo(TranslateLanguage language) => T($"AI 翻译为{language.DisplayName}", $"Translate to {language.DisplayName}");
    public static string TranslateMenu => T("AI 翻译语言", "Translation Language");
    /// <summary>The pill's button, with the language in its own menu beside it.</summary>
    public static string TranslateButton => T("AI 翻译", "Translate");
    public static string ReadButton => T("翻译", "Translate");
    public static string TranslateStyleTitle => T("翻译风格", "Style");
    public static string TranslateStyleNote => T("只影响「AI 翻译」的语气，阅读和截图翻译始终忠于原文", "How Translate in text boxes sounds. Reading and screenshot translations always stay faithful to the original");
    public static string StyleName(TranslateStyle style) => style switch
    {
        TranslateStyle.Casual => T("日常", "Casual"),
        TranslateStyle.Business => T("商务", "Business"),
        TranslateStyle.Polite => T("礼貌", "Polite"),
        TranslateStyle.Concise => T("简洁", "Concise"),
        _ => T("自动", "Automatic"),
    };
    public static string TranslateShort => T("AI 翻译为", "Translate to");
    public static string SettingsMenu => T("设置…", "Settings…");
    public static string Quit => T("退出 ZnKeyboard", "Quit ZnKeyboard");
    public static string OpenLog => T("打开诊断日志", "Open Diagnostic Log");
    public static string ScreenshotTranslate => T("截图翻译", "Screenshot Translate");
    public static string CheckForUpdates => T("检查更新…", "Check for Updates…");
    public static string About => T("关于 ZnKeyboard", "About ZnKeyboard");
    public static string AboutText(string version) => T($"ZnKeyboard for Windows {version}\n选中文字一键翻译，截图翻译。\n\n官网：zn.2amz.com\n镜像：oprfelix.github.io/znkeyboard\nGPL-3.0 开源",
        $"ZnKeyboard for Windows {version}\nTranslate selected text and screenshots.\n\nWebsite: zn.2amz.com\nMirror: oprfelix.github.io/znkeyboard\nOpen source under GPL-3.0");
    public static string UpdateAvailable(string version) => T($"有新版本 {version}", $"ZnKeyboard {version} is available");
    public static string UpdateAvailableNote(string current) => T($"你正在使用 {current}。点「立即更新」会自动下载并替换，完成后重新启动 ZnKeyboard，设置和 API Key 都会保留。",
        $"You have {current}. Update Now downloads and installs it, then restarts ZnKeyboard; your settings and API key stay.");
    public static string UpdateAvailableBalloon => T("点这里立即更新，或右键托盘图标选择「立即更新」。", "Click here to update now, or choose Update Now from the tray menu.");
    public static string UpdateNow => T("立即更新", "Update Now");
    public static string NewVersionMenu(string version) => T($"有新版本 {version}，立即更新…", $"Update to {version}…");
    public static string DownloadingUpdate(string version) => T($"正在下载 ZnKeyboard {version}…", $"Downloading ZnKeyboard {version}…");
    public static string InstallingUpdate => T("正在安装，完成后会自动重新启动…", "Installing; ZnKeyboard will restart…");
    public static string UpdateFailed => T("更新没有完成", "The update didn't finish");
    public static string UpdateFailedNote(string reason) => T($"{reason}\n当前版本没有改动。要打开下载页手动安装吗？", $"{reason}\nNothing was changed. Open the download page to install it yourself?");
    public static string UpdateDidNotStart => T("新版本没有成功启动，可能被安全软件拦截了。", "The new version didn't start; security software may have stopped it.");
    public static string UpdateDownloadFailed => T("下载失败，请检查网络。", "The download failed. Check your connection.");
    public static string UpdateDamaged => T("下载的文件不完整或不是 ZnKeyboard，为安全起见没有安装。", "The download was incomplete or not ZnKeyboard, so it wasn't installed.");
    public static string AutomaticUpdates => T("自动检查更新", "Check for updates automatically");
    public static string AnonymousStats => T("发送匿名使用统计", "Send anonymous usage statistics");
    public static string AnonymousStatsNote => T("每天一次，只发送随机编号、平台、版本和使用次数，不包含任何文字", "Once a day: a random ID, platform, version and how often you used it. Never any text");
    public static string AutomaticUpdatesNote => T("每天检查一次，有新版本时提醒你，点一下即可更新", "Checks once a day and offers new versions; one click installs them");
    public static string AutoUpdatedNote => T("设置和 API Key 都已保留。", "Your settings and API key were kept.");
    public static string UpToDate(string current) => T($"ZnKeyboard {current} 已是最新版本。", $"ZnKeyboard {current} is up to date.");
    public static string UpdateCheckFailed => T("无法检查更新，请检查网络。\n\n要打开 GitHub 发布页看看吗？", "Couldn't check for updates. Check your connection.\n\nOpen the releases page on GitHub?");

    // Installer
    public static string InstalledTitle => T("ZnKeyboard 已安装", "ZnKeyboard is installed");
    public static string InstalledNote => T("可以从开始菜单打开，开机会自动启动。下载的文件可以删除了。", "Open it from the Start menu; it starts with Windows. You can delete the download.");
    public static string UpdatedTitle(string version) => T($"已更新到 {version}", $"Updated to {version}");
    public static string UpdatedNote => T("设置和 API Key 都已保留。下载的文件可以删除了。", "Your settings and API key were kept. You can delete the download.");
    public static string InstallFailed(string reason) => T($"无法安装到本机（{reason}），这次先从当前位置运行。", $"Couldn't install ZnKeyboard ({reason}). It will run from where it is this time.");
    public static string ShortcutDescription => T("选中文字一键翻译", "Translate selected text");
    public static string Uninstall => T("卸载", "Uninstall");
    public static string UninstallHeading => T("要卸载 ZnKeyboard 吗？", "Uninstall ZnKeyboard?");
    public static string UninstallText => T("会退出 ZnKeyboard，并移除程序、开始菜单快捷方式和开机启动。", "This quits ZnKeyboard and removes the app, its Start menu shortcut and Start with Windows.");
    public static string UninstallRemoveData => T("同时删除设置和 API Key", "Also delete settings and API keys");

    // Review panel
    public static string Working => T("处理中…", "Working…");
    public static string Replace => T("替换", "Replace");
    public static string Copy => T("复制", "Copy");
    public static string Cancel => T("取消", "Cancel");
    public static string OpenSettings => T("打开设置", "Open Settings");
    public static string Retry => T("重试", "Try Again");
    public static string Regenerate => T("重新生成", "Regenerate");
    public static string CloseHint => T("关闭（Esc）", "Close (Esc)");
    public static string CopyHint => T("复制结果（Ctrl+C）", "Copy the result (Ctrl+C)");
    public static string ScreenshotTranslateTo => T("截图翻译为", "Screenshot to");
    public static string OriginalText => T("原文", "Original");
    public static string Copied => T("已复制", "Copied");
    public static string CopyOriginal => T("复制原文", "Copy Original");
    public static string CopyTranslation => T("复制译文", "Copy Translation");
    public static string NoTextFound => T("截图里没有识别到文字。", "No text found in the screenshot.");
    public static string OcrFailed => T("识别文字失败。请确认 Windows 设置 → 时间和语言 → 语言和区域 里装有中文或英文语言包，再试一次。",
        "Couldn't read the text. Make sure a Chinese or English language pack is installed (Settings → Time & language → Language & region), then try again.");

    // Errors
    public static string NeedKey => T("请先在设置里填写 API Key。", "Add your API key in Settings first.");
    public static string NeedModel => T("请先在设置里填写模型。", "Enter a model in Settings first.");
    public static string BadEndpoint => T("API 地址无效，请在设置里填写以 https:// 开头的地址。", "The API address is invalid. Enter one starting with https:// in Settings.");
    public static string NoSelection => T("请先选中要处理的文字。", "Select some text first.");
    public static string TooLong => T("文字太长，请分段处理（最多 5000 字）。", "The text is too long; do it in parts (5,000 characters max).");
    public static string NoChange => T("没有需要修改的地方。", "Nothing to change.");
    public static string KeyRejected => T("API Key 无效或没有权限，请在设置里检查。", "The API key was rejected. Check it in Settings.");
    public static string RegionUnsupported => T("Gemini 在你所在的地区不可用。请在设置里改用 DeepSeek，或通过代理网络使用 Gemini。",
        "Gemini isn't available in your region. Switch to DeepSeek in Settings, or reach Gemini through a proxy.");
    public static string ProviderBusy(int code) => T($"AI 服务商暂时繁忙（{code}），自动重试后仍未成功。请稍后再试，或在设置里换用其他服务商。",
        $"The AI provider is busy right now ({code}) and still didn't answer after a few tries. Try again shortly, or switch providers in Settings.");
    public static string RateLimited => T("请求太频繁，或免费额度已用完（429）。请稍后再试，或检查账户额度。",
        "Too many requests, or the free quota is used up (429). Try again later, or check your account.");
    public static string OutOfCredit => T("AI 账户余额不足（402），请充值后再试。", "Your AI account is out of credit (402). Top it up and try again.");
    public static string RequestRejected(int code, string? reason) => reason == null
        ? T($"服务商拒绝了请求（{code}）。", $"The provider rejected the request ({code}).")
        : T($"服务商拒绝了请求（{code}）：{reason}", $"The provider rejected the request ({code}): {reason}");
    public static string BadResponse => T("AI 没有返回可用的结果，请再试一次。", "The AI returned nothing usable. Try again.");
    public static string TimedOut => T("AI 服务没有及时回应，请稍后重试。", "The AI service took too long to answer. Try again in a moment.");
    public static string NetworkFailed => T("无法连接 AI 服务，请检查网络和 API 地址。", "Couldn't reach the AI service. Check your connection and API address.");

    // Settings
    public static string SettingsTitle => T("ZnKeyboard 设置", "ZnKeyboard Settings");
    public static string AiSection => T("AI 服务", "AI service");
    public static string Provider => T("服务商", "Provider");
    public static string OpenAICompatible => T("OpenAI 兼容", "OpenAI compatible");
    public static string ApiBaseUrl => T("API 地址", "API address");
    public static string ApiKey => T("API Key", "API key");
    public static string NoKeyYet => T("还没有 Key？在 Google AI Studio 免费获取 ↗", "No key yet? Get one free in Google AI Studio ↗");
    public static string NoDeepSeekKeyYet => T("还没有 Key？在 DeepSeek 开放平台获取 ↗", "No key yet? Get one on the DeepSeek platform ↗");
    public static string KeyChecking => T("正在验证 API Key…", "Checking the API key…");
    public static string KeyWorks => T("API Key 可用", "API key works");
    public static string KeyStoredNote => T("粘贴后自动保存并验证，安全存放在 Windows 凭据管理器", "Saves and checks itself once pasted; kept safe in Windows Credential Manager");
    public static string KeyInvalid => T("API Key 无效或没有权限，请检查是否复制完整、是否已过期。", "This API key was rejected. Check it was copied in full and is still active.");
    public static string KeyUnverified(string reason) => T($"暂时无法验证 API Key：{reason}", $"Couldn't check the API key: {reason}");
    public static string Model => T("模型", "Model");
    public static string Recommended => T("推荐", "recommended");
    public static string GeminiNote => T("Flash-Lite 速度快、费用低，适合日常翻译；Helium 更强，费用也更高。翻译时，选中的文字会发给 Google Gemini。",
        "Flash-Lite is fast and low-cost, enough for everyday translation; Helium is stronger and costs more. When you translate, the selected text is sent to Google Gemini.");
    public static string ProviderNote => T("翻译用哪家 AI 服务", "Which AI service translates");
    public static string ApiBaseUrlNote => T("以 https:// 开头", "Starts with https://");
    public static string ModelNote => T("翻译使用的模型", "The model that translates");
    public static string DeepSeekNote => T("地址已内置，填好 API Key 就能用，国内可直连。翻译时，选中的文字会发给 DeepSeek。",
        "The address is built in, so a key is all you need; fast in mainland China. When you translate, the selected text is sent to DeepSeek.");
    public static string OpenAINote => T("可接 OpenAI、OpenRouter 等兼容服务，填写对方的 API 地址和模型。翻译时，选中的文字会发给该服务。",
        "Works with OpenAI, OpenRouter and other compatible services: enter their API address and model. When you translate, the selected text is sent to that service.");

    public static string UsageSection => T("使用", "Usage");
    public static string LanguagesGroup => T("翻译语言", "Languages");
    public static string ButtonsGroup => T("选中文字时显示按钮", "Show buttons on selected text");
    public static string SelectionPill => T("输入框", "In text boxes");
    public static string SelectionPillNote => T("AI 翻译", "Translate");
    public static string ReadingPill => T("网页和文档", "On web pages and documents");
    public static string ReadingPillNote => T("划词翻译", "Translate what you read");
    public static string ReadShort => T("翻译为", "Translate to");
    public static string PinCard => T("固定，点别处时不关闭", "Pin to keep it open");
    public static string UnpinCard => T("取消固定", "Unpin");
    public static string TranslateTarget => T("AI 翻译为", "Translate to");
    public static string TranslateTargetNote => T("用于输入框里的「AI 翻译」", "For Translate in text boxes");
    public static string ScreenshotTarget => T("划词和截图翻译为", "Selection and screenshots to");
    public static string ScreenshotTargetNote => T("原文是中文时翻成英文；图片只在本机识别，不会上传",
        "Chinese text goes to English. Images are read on this PC and never uploaded");
    public static string ShortcutsSection => T("快捷键", "Shortcuts");
    public static string TranslateShortcut => T("AI 翻译", "Translate");
    public static string TranslateShortcutNote => T("输入框里的文字直接翻译替换；网页和文档里的文字弹出译文", "In a text box, translated in place; on a web page or in a document, a translation to read");
    public static string ScreenshotShortcut => T("截图翻译", "Screenshot translate");
    public static string ScreenshotShortcutNote => T("按下后框选屏幕上要翻译的区域", "Then drag over the part of the screen to translate");
    public static string ShortcutsNote => T("没有按钮的程序里也能用快捷键。点一下快捷键，再按新的组合键即可修改；Esc 取消。",
        "Shortcuts work even where no buttons appear. Click one, then press the new keys; Esc cancels.");
    public static string PressShortcut => T("按下新快捷键…", "Press keys…");
    public static string ResetDefault => T("恢复默认", "Reset");
    public static string NeedModifier => T("需要包含 Ctrl、Alt 或 Win 中的至少一个。", "Include at least one of Ctrl, Alt or Win.");
    public static string ShortcutUsedByOther => T("另一个功能已在用这个快捷键。", "The other action already uses this shortcut.");
    public static string ShortcutTaken => T("这个快捷键已被其他程序占用，换一个试试。", "Another app already uses this shortcut. Try another.");

    public static string GeneralSection => T("通用", "General");
    public static string UiLanguage => T("界面语言", "Language");
    public static string FollowSystem => T("跟随系统", "System");
    public static string StartWithWindows => T("开机自动启动", "Start with Windows");
    public static string StartWithWindowsNote => T("登录 Windows 后在托盘里待命", "Wait in the tray after you sign in");
    public static string UiLanguageNote => T("设置、托盘菜单和结果卡片的语言", "For Settings, the tray menu and the result card");
    public static string Version => T("版本", "Version");
    public static string DiagnosticLog => T("诊断日志", "Diagnostic log");
    public static string DiagnosticLogNote => T("遇到问题时发给我们，不包含任何文字内容", "Send it when something goes wrong; it never contains your text");
    public static string Open => T("打开", "Open");
    public static string TrayHint => T("ZnKeyboard：选中文字后按快捷键翻译", "ZnKeyboard: select text and press a shortcut");
}
