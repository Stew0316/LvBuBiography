using Godot;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace LvBuBiography;

// 定义单个语言包的元数据、字体回退链与局部字号适配。
public sealed class LanguageSpec
{
    [JsonPropertyName("code")] public string Code { get; init; } = LocalizationSettings.DefaultLanguage;
    [JsonPropertyName("godot_locale")] public string GodotLocale { get; init; } = LocalizationSettings.DefaultGodotLocale;
    [JsonPropertyName("native_name")] public string NativeName { get; init; } = LocalizationSettings.DefaultNativeName;
    [JsonPropertyName("file")] public string FilePath { get; init; } = LocalizationSettings.DefaultFilePath;
    [JsonPropertyName("fonts")] public string[] FontNames { get; init; } = LvBuCourtyard.Fonts;
    [JsonPropertyName("break_seal_font_size")] public int BreakSealFontSize { get; init; } = PosturePresentation.SealFont;
    [JsonPropertyName("banner_font_size")] public int BannerFontSize { get; init; } = ArmySettings.BannerFont;
}

// 对应根目录 Lang/languages.json 的多语言清单结构。
public sealed class LanguageManifest
{
    [JsonPropertyName("default_language")] public string DefaultLanguage { get; init; } = LocalizationSettings.DefaultLanguage;
    [JsonPropertyName("aliases")] public Dictionary<string, string> Aliases { get; init; } = new();
    [JsonPropertyName("languages")] public List<LanguageSpec> Languages { get; init; } = new();
}

// 多语言运行时的入口路径、命令行参数和界面布局静态配置；各语言包内容统一存放在根目录 Lang 文件夹下。
public static class LocalizationSettings
{
    public const string ManifestPath = "res://Lang/languages.json";
    public const string DefaultLanguage = "zh-CN";
    public const string DefaultGodotLocale = "zh_CN";
    public const string DefaultNativeName = "简体中文";
    public const string DefaultFilePath = "res://Lang/zh-CN.json";
    public const string SettingsPath = "user://language.cfg";
    public const string SettingsSection = "localization";
    public const string SettingsKey = "language";
    public const string CliArgPrefix = "--lang=";
    public static readonly string[] ValidationArgPrefixes = { "--validate-", "--capture-" };
    public const string ParseErrorFormat = "Failed to parse language file {0}: {1}";
    public static readonly char[] LocaleSuffixDelimiters = { '.', '@' };
    public const char LocaleUnderscore = '_', LocaleDash = '-';
    public static readonly Vector2 PickerMinimumSize = new(118f, 34f);
    public static readonly Vector2 ArenaPickerPosition = new(218f, 44f);
    public static readonly Vector2 ArenaPickerSize = new(120f, 34f);
}
