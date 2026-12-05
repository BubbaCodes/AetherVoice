using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        ["ty"] = "thank you",
        ["tysm"] = "thank you so much",
        ["yw"] = "you're welcome",
        ["np"] = "no problem",
        ["thx"] = "thanks",
        ["pls"] = "please",
        ["plz"] = "please",
        ["btw"] = "by the way",
        ["fyi"] = "for your information",
        ["omg"] = "oh my gosh",
        ["lol"] = "laughing out loud",
        ["idk"] = "I don't know",
        ["imo"] = "in my opinion",
        ["tbh"] = "to be honest",
        ["rn"] = "right now",
        ["omw"] = "on my way",
        ["nvm"] = "never mind",
        ["ttyl"] = "talk to you later",
        ["lmk"] = "let me know",
        ["ngl"] = "not gonna lie",
        ["idc"] = "I don't care",
        ["ofc"] = "of course",
        ["fwiw"] = "for what it's worth",
    };

    private static readonly Regex Pattern = new(
        @"\b(?:" + string.Join("|", Terms.Keys.OrderByDescending(term => term.Length).Select(Regex.Escape)) + @")\b",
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
