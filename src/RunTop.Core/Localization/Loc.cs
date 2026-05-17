using System.Globalization;
using System.Resources;

namespace RunTop.Core.Localization;

public static class Loc
{
    private static readonly ResourceManager Manager = new(
        "RunTop.Core.Localization.Strings",
        typeof(Loc).Assembly);

    private static CultureInfo _culture = ResolveDefaultCulture();

    public static CultureInfo Culture
    {
        get => _culture;
        set => _culture = value;
    }

    public static string T(string key) =>
        Manager.GetString(key, _culture)
        ?? Manager.GetString(key, CultureInfo.InvariantCulture)
        ?? key;

    public static string T(string key, params object[] args)
    {
        var template = T(key);
        return args.Length == 0 ? template : string.Format(_culture, template, args);
    }

    public static void ApplyLanguage(string? lang)
    {
        Culture = ResolveCulture(lang);
    }

    public static void ToggleLanguage()
    {
        Culture = Culture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? new CultureInfo("en-US")
            : new CultureInfo("zh-CN");
    }

    public static CultureInfo ResolveCulture(string? lang)
    {
        if (string.IsNullOrWhiteSpace(lang) ||
            lang.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
            lang.Equals("system", StringComparison.OrdinalIgnoreCase))
        {
            return ResolveDefaultCulture();
        }

        return lang.ToLowerInvariant() switch
        {
            "zh" or "zh-cn" or "cn" => new CultureInfo("zh-CN"),
            "en" or "en-us" => new CultureInfo("en-US"),
            _ => CultureInfo.GetCultureInfo(lang),
        };
    }

    private static CultureInfo ResolveDefaultCulture() =>
        CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? new CultureInfo("zh-CN")
            : new CultureInfo("en-US");
}
