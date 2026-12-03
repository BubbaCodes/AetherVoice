using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace AetherVoice;

internal static class GamingLexicon
{
    public static string Context { get; } = LoadContext();

    private static string LoadContext()
    {
        using var stream = typeof(GamingLexicon).Assembly.GetManifestResourceStream("AetherVoice.GamingLexicon.txt")
            ?? throw new System.InvalidOperationException("The bundled gaming lexicon is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static readonly Dictionary<string, string> Terms = new(System.StringComparer.OrdinalIgnoreCase)
    {
        ["brb"] = "be right back",
        ["gg"] = "good game",
        ["afk"] = "away from keyboard",
        ["aoe"] = "area of effect",
    };

    private static readonly Regex Pattern = new(@"\b(?:brb|gg|afk|aoe)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Dictionary<string, string> Emoticons = new(System.StringComparer.OrdinalIgnoreCase)
    {
        [":)"] = "smile",
        [":-)"] = "smile",
        [":D"] = "grin",
        [":-D"] = "grin",
        [";)"] = "wink",
        [";-)"] = "wink",
        [":P"] = "playful",
        [":-P"] = "playful",
        [":("] = "sad",
        [":-("] = "sad",
        [":'("] = "crying",
        ["T_T"] = "crying",
        [";_;"] = "crying",
        ["^_^"] = "happy",
        [">_<"] = "frustrated",
        ["<3"] = "heart",
        ["o/"] = "waves",
        ["\\o/"] = "cheers",
        ["o7"] = "salute",
    };

    private static readonly Regex EmoticonPattern = new(
        @"(?<![\p{L}\p{N}_/\\])(?:\\o/|:-[)DP(]|;-\)|:'\(|:\)|:D|;\)|:P|:\(|T_T|;_;|\^_\^|>_<|<3|o/|o7)(?![\p{L}\p{N}_/\\])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string ForSpeech(string text) =>
        EmoticonPattern.Replace(Pattern.Replace(text, match => Terms[match.Value]),
            match => Emoticons[match.Value]);
}
