using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using S = LvBuBiography.LocalizationSettings;

namespace LvBuBiography;

// 运行时多语言管理器，负责从根目录 Lang 加载语言清单与译文、动态切换语言并维护跨语言字体。
public static class Localization
{
    private static readonly Dictionary<string, Dictionary<string, string>> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> SourceTextToKey = new(StringComparer.Ordinal);
    private static bool _initialized;
    private static LanguageManifest _manifest = new();
    private static LanguageSpec[] _languages = Array.Empty<LanguageSpec>();
    private static LanguageSpec _currentSpec = new();
    private static Dictionary<string, string> _defaultTable = new();
    private static Dictionary<string, string> _currentTable = new();
    private static SystemFont _uiFont;

    public static event Action LanguageChanged;

    public static string CurrentLanguage
    {
        get { EnsureInitialized(); return _currentSpec.Code; }
    }

    public static LanguageSpec CurrentSpec
    {
        get { EnsureInitialized(); return _currentSpec; }
    }

    public static SystemFont UiFont
    {
        get { EnsureInitialized(); return _uiFont; }
    }

    // 返回当前全部受支持的语言配置表。
    public static LanguageSpec[] SupportedLanguages()
    {
        EnsureInitialized();
        return _languages;
    }

    // 返回当前选中语言在受支持列表中的下标。
    public static int CurrentLanguageIndex()
    {
        EnsureInitialized();
        return Array.IndexOf(_languages, _currentSpec);
    }

    // 初始化语言清单、默认语言表、反向文本索引、字体以及启动语言选择。
    public static void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        LoadManifest();
        var defaultSpec = FindSpec(_manifest.DefaultLanguage) ?? _languages[0];
        _defaultTable = LoadTable(defaultSpec);
        BuildSourceIndex(_defaultTable);
        _uiFont = new SystemFont { FontNames = defaultSpec.FontNames };

        string initialCode = ResolveInitialLanguage(out _);
        ApplyLanguage(FindSpec(initialCode) ?? defaultSpec, save: false, notify: false);
    }

    // 切换当前界面语言，更新字体、通知所有界面刷新并按需持久化偏好。
    public static bool SetLanguage(string code, bool save = true)
    {
        EnsureInitialized();
        var spec = FindSpec(code);
        if (spec == null) return false;
        bool changed = !spec.Code.Equals(_currentSpec.Code, StringComparison.OrdinalIgnoreCase);
        ApplyLanguage(spec, save, notify: changed);
        return true;
    }

    // 按语言列表下标切换当前语言，供下拉框回调直接使用。
    public static bool SetLanguageByIndex(int index, bool save = true)
    {
        EnsureInitialized();
        if (index < 0 || index >= _languages.Length) return false;
        return SetLanguage(_languages[index].Code, save);
    }

    // 按键名获取当前语言文案，缺失时自动回退至默认语言与键名本身。
    public static string Tr(string key)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(key)) return string.Empty;
        if (_currentTable.TryGetValue(key, out string value)) return value;
        if (_defaultTable.TryGetValue(key, out string fallback)) return fallback;
        return key;
    }

    // 按键名获取当前语言格式模板并填入动态参数，模板格式异常时安全回退原文。
    public static string Format(string key, params object[] args)
    {
        string template = Tr(key);
        try { return string.Format(template, args); }
        catch (FormatException ex)
        {
            GD.PushError($"Localization.Format failed for key '{key}': {ex.Message}");
            return template;
        }
    }

    // 将资源或场景导出的默认简体中文文本映射为当前语言译文。
    public static string TrText(string sourceText)
    {
        EnsureInitialized();
        if (string.IsNullOrEmpty(sourceText)) return string.Empty;
        return SourceTextToKey.TryGetValue(sourceText, out string key) ? Tr(key) : sourceText;
    }

    private static readonly Dictionary<int, Theme> ThemeCache = new();

    // 创建或复用按字号缓存的共享跨语言字体控件主题，切换语言时自动更新字体族。
    public static Theme CreateTheme(int fontSize)
    {
        EnsureInitialized();
        if (!ThemeCache.TryGetValue(fontSize, out var theme))
        {
            theme = new Theme { DefaultFont = UiFont, DefaultFontSize = fontSize };
            ThemeCache[fontSize] = theme;
        }
        return theme;
    }

    // 创建可选全部受支持语言的下拉框控件，并绑定语言切换事件。
    public static OptionButton CreateLanguagePicker(int fontSize)
    {
        EnsureInitialized();
        var picker = new OptionButton
        {
            Theme = CreateTheme(fontSize),
            CustomMinimumSize = S.PickerMinimumSize,
            FocusMode = Control.FocusModeEnum.None,
            TooltipText = Tr(LocalizationKeys.LangTooltip)
        };
        foreach (var spec in _languages) picker.AddItem(spec.NativeName);
        picker.Select(CurrentLanguageIndex());
        picker.ItemSelected += index => SetLanguageByIndex((int)index);
        return picker;
    }

    // 同步语言下拉框的选中项与悬浮提示文本。
    public static void SyncLanguagePicker(OptionButton picker)
    {
        if (picker == null) return;
        int index = CurrentLanguageIndex();
        if (picker.Selected != index) picker.Select(index);
        picker.TooltipText = Tr(LocalizationKeys.LangTooltip);
    }

    // 从根目录 Lang/languages.json 读取受支持语言列表与别名映射。
    private static void LoadManifest()
    {
        string json = ReadResourceText(S.ManifestPath);
        LanguageManifest parsed = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                parsed = JsonSerializer.Deserialize<LanguageManifest>(json);
            }
            catch (Exception ex)
            {
                GD.PushError(string.Format(S.ParseErrorFormat, S.ManifestPath, ex.Message));
            }
        }
        _manifest = parsed ?? new LanguageManifest();
        _languages = _manifest.Languages.Count > 0 ? _manifest.Languages.ToArray() : new[] { new LanguageSpec() };
    }

    // 根据给定系统区域标识解析受支持的语言代码，不在语言包内时回退为默认简体中文。
    public static string ResolveLanguageForLocale(string locale)
    {
        EnsureInitialized();
        return FindSpec(locale)?.Code ?? _manifest.DefaultLanguage;
    }

    // 读取当前运行设备的系统语言标识，兼容引擎区域设置与 .NET 文化设置。
    public static string DetectSystemLocale()
    {
        string osLocale = OS.GetLocale();
        if (!string.IsNullOrWhiteSpace(osLocale)) return osLocale;
        string uiCulture = CultureInfo.CurrentUICulture?.Name;
        if (!string.IsNullOrWhiteSpace(uiCulture)) return uiCulture;
        return CultureInfo.CurrentCulture?.Name ?? string.Empty;
    }

    // 按语言代码匹配受支持语言配置，按最长边界前缀兼容区域别名。
    private static LanguageSpec FindSpec(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        string trimmed = code.Trim();
        int suffixIndex = trimmed.IndexOfAny(S.LocaleSuffixDelimiters);
        if (suffixIndex >= 0) trimmed = trimmed.Substring(0, suffixIndex);
        string normalized = trimmed.Replace(S.LocaleUnderscore, S.LocaleDash);
        foreach (var spec in _languages)
            if (spec.Code.Equals(normalized, StringComparison.OrdinalIgnoreCase))
                return spec;
        if (_manifest.Aliases != null)
        {
            foreach (var alias in _manifest.Aliases.OrderByDescending(pair => pair.Key.Length))
            {
                if (normalized.Equals(alias.Key, StringComparison.OrdinalIgnoreCase) ||
                    normalized.StartsWith(alias.Key + S.LocaleDash, StringComparison.OrdinalIgnoreCase))
                    return _languages.FirstOrDefault(spec => spec.Code.Equals(alias.Value, StringComparison.OrdinalIgnoreCase));
            }
        }
        return null;
    }

    // 依据命令行参数、验证模式、本地偏好和系统语言决定启动时使用的语言。
    private static string ResolveInitialLanguage(out bool fromCli)
    {
        fromCli = false;
        var args = OS.GetCmdlineUserArgs();
        foreach (string arg in args)
        {
            if (arg.StartsWith(S.CliArgPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string requested = arg.Substring(S.CliArgPrefix.Length);
                if (FindSpec(requested) != null)
                {
                    fromCli = true;
                    return requested;
                }
            }
        }
        bool isValidation = args.Any(arg =>
            S.ValidationArgPrefixes.Any(prefix => arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
        if (isValidation) return _manifest.DefaultLanguage;

        var config = new ConfigFile();
        if (config.Load(S.SettingsPath) == Error.Ok)
        {
            string saved = config.GetValue(S.SettingsSection, S.SettingsKey, string.Empty).AsString();
            if (FindSpec(saved) != null) return saved;
        }
        return FindSpec(DetectSystemLocale())?.Code ?? _manifest.DefaultLanguage;
    }

    // 应用指定语言包、刷新共享字体、更新引擎语言并按需写入配置。
    private static void ApplyLanguage(LanguageSpec spec, bool save, bool notify)
    {
        _currentSpec = spec;
        _currentTable = LoadTable(spec);
        _uiFont.FontNames = spec.FontNames;
        TranslationServer.SetLocale(spec.GodotLocale);
        if (save) SaveLanguage(spec.Code);
        if (notify) LanguageChanged?.Invoke();
    }

    // 将用户手动选定的语言写入本地配置文件。
    private static void SaveLanguage(string code)
    {
        var config = new ConfigFile();
        config.SetValue(S.SettingsSection, S.SettingsKey, code);
        config.Save(S.SettingsPath);
    }

    // 从根目录 Lang 对应的 JSON 文件读取并缓存键值字典。
    private static Dictionary<string, string> LoadTable(LanguageSpec spec)
    {
        if (Cache.TryGetValue(spec.Code, out var cached)) return cached;
        string json = ReadResourceText(spec.FilePath);
        Dictionary<string, string> table = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                table = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            }
            catch (Exception ex)
            {
                GD.PushError(string.Format(S.ParseErrorFormat, spec.FilePath, ex.Message));
            }
        }
        table ??= new Dictionary<string, string>();
        Cache[spec.Code] = table;
        return table;
    }

    // 优先经由 Godot 资源文件系统读取语言文件，兼容编辑器与导出包。
    private static string ReadResourceText(string resourcePath)
    {
        if (FileAccess.FileExists(resourcePath))
            return FileAccess.GetFileAsString(resourcePath);
        string globalPath = ProjectSettings.GlobalizePath(resourcePath);
        return System.IO.File.Exists(globalPath) ? System.IO.File.ReadAllText(globalPath) : string.Empty;
    }

    // 用默认语言基准表建立文本到键名的反向映射，跳过 HUD 短名键以避免与完整技能名冲突。
    private static void BuildSourceIndex(Dictionary<string, string> defaultTable)
    {
        SourceTextToKey.Clear();
        foreach (var pair in defaultTable)
        {
            if (string.IsNullOrEmpty(pair.Value) || pair.Key.StartsWith("hud.skill_short_", StringComparison.Ordinal))
                continue;
            if (!SourceTextToKey.ContainsKey(pair.Value))
                SourceTextToKey[pair.Value] = pair.Key;
        }
    }
}
