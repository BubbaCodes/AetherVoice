using System;
using System.Collections.Generic;
using System.Linq;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;

namespace AetherVoice;

internal static class SpeechText
{
    private static readonly Dictionary<string, string> Pronunciations = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cid"] = "s\u026ad",
        ["Hakaze"] = "hakaze",
        ["Jinpu"] = "d\u0292inpu",
        ["Enpi"] = "enpi",
        ["Shifu"] = "\u0283ifu",
        ["Fuga"] = "fuga",
        ["Gekko"] = "gekko",
        ["Iaijutsu"] = "iaid\u0292utsu",
        ["Mangetsu"] = "mangetsu",
        ["Kasha"] = "ka\u0283a",
        ["Oka"] = "oka",
        ["Yukikaze"] = "yukikaze",
        ["Meikyo"] = "meikjo",
        ["Shisui"] = "\u0283isui",
        ["Hissatsu"] = "hisatsu",
        ["Shinten"] = "\u0283inten",
        ["Gyoten"] = "gjoten",
        ["Yaten"] = "jaten",
        ["Kyuten"] = "kjuten",
        ["Hagakure"] = "hagakure",
        ["Ikishoten"] = "iki\u0283oten",
        ["Senei"] = "senei",
        ["Guren"] = "guren",
        ["Tsubame"] = "tsubame",
        ["Gaeshi"] = "gae\u0283i",
        ["Tsubame-gaeshi"] = "tsubamegae\u0283i",
        ["Shoha"] = "\u0283oha",
        ["Tengentsu"] = "tengentsu",
        ["Fuko"] = "fuko",
        ["Ogi"] = "ogi",
        ["Namikiri"] = "namikiri",
        ["Higanbana"] = "higanbana",
        ["Tenka"] = "tenka",
        ["Goken"] = "goken",
        ["Midare"] = "midare",
        ["Setsugekka"] = "setsugekka",
        ["Tendo"] = "tendo",
        ["Kaeshi"] = "kae\u0283i",
        ["Zanshin"] = "zan\u0283in",
        ["Gyofu"] = "gjofu",
    };

    private static readonly Regex PronunciationPattern = new(
        @"(?<![\p{L}\p{M}\p{N}_])(?:Cid|(?i:" +
        string.Join("|", Pronunciations.Keys.Where(name => name != "Cid")
            .OrderByDescending(name => name.Length).Select(Regex.Escape)) +
        @"))(?![\p{L}\p{M}\p{N}_])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string ForChat(string text, string? sender, bool includeSender) =>
        includeSender && !string.IsNullOrWhiteSpace(sender) ? $"{sender.Trim()}: {text}" : text;

    public static void AppendWithNames(PromptBuilder prompt, string text, string language)
    {
        if (!Languages.IsEnglish(language))
        {
            prompt.AppendText(text);
            return;
        }

        var offset = 0;
        foreach (Match match in PronunciationPattern.Matches(text))
        {
            if (match.Index > offset)
                prompt.AppendText(text[offset..match.Index]);
            prompt.AppendTextWithPronunciation(match.Value, Pronunciations[match.Value]);
            offset = match.Index + match.Length;
        }
        if (offset < text.Length)
            prompt.AppendText(text[offset..]);
    }
}
