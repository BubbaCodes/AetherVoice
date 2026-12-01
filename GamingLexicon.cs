using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AetherVoice;

internal static class GamingLexicon
{
    public const string Context = """
        FFXIV and gaming terminology (use context; preserve uncertain or ambiguous terms):
        AoE = area of effect; AFK = away from keyboard; BRB = be right back; GG = good game.
        PF = Party Finder; DF = Duty Finder; LB = Limit Break; GCD = global cooldown;
        oGCD = off-global cooldown; DoT = damage over time; HoT = healing over time;
        MT = main tank; OT = off tank; DPS can mean a damage-dealing role or damage per second.
        Wipe means the party is defeated; prog means practice/progression; pull can mean
        engaging enemies or a boss attempt; mechanics are encounter actions players must handle.
        Preserve character names, FFXIV place names, job names, numbers, and unfamiliar slang.
        """;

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
