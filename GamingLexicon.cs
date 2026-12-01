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

    public static string ForSpeech(string text) => Pattern.Replace(text, match => Terms[match.Value]);
}
