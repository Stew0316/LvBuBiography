namespace LvBuBiography;

public static class JsonSettings
{
    public const string OpenError = "[JsonHelper] Failed to open file: {0}";
    public const string WriteError = "[JsonHelper] Failed to write file: {0}";
    public const string ParseError = "[JsonHelper] JSON parse error: {0}";
    public const string NullTokenError = "[JsonHelper] SaveDynamic: token is null";
    public const string Indent = "  ";
    public const char PathSeparator = '.';
}
