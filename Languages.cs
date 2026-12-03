using System;
using System.Linq;

namespace AetherVoice;

internal sealed record LanguageOption(string Code, string Name, string BaseCode, bool Regional);

internal static class Languages
{
    public static readonly LanguageOption[] Options =
    [
        new("en", "English (any region)", "en", false),
        new("en-NA", "English (North America)", "en", true),
        new("en-GB", "English (United Kingdom)", "en", true),
        new("ja", "Japanese", "ja", false),
        new("ko", "Korean", "ko", false),
        new("fr", "French", "fr", false),
        new("de", "German", "de", false),
        new("es", "Spanish (any region)", "es", false),
        new("es-419", "Spanish (Latin America)", "es", true),
        new("es-ES", "Spanish (Spain)", "es", true),
        new("zh", "Chinese", "zh", false),
        new("pt", "Portuguese", "pt", false),
    ];

    public static readonly string[] Names = Options.Select(option => option.Name).ToArray();

    public static int IndexOf(string code) =>
        Array.FindIndex(Options, option => string.Equals(option.Code, code, StringComparison.OrdinalIgnoreCase));

    public static LanguageOption? Find(string code)
    {
        var index = IndexOf(code);
        return index < 0 ? null : Options[index];
    }

    public static bool IsEnglish(string code) => Find(code)?.BaseCode == "en";
}
