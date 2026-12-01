using System;
using System.Collections.Generic;
using System.Linq;

namespace AetherVoice;

internal sealed record VoiceOption(string Name, string Language, string Gender);

internal static class VoiceOptions
{
    public static readonly string[] Genders = ["Any", "Female", "Male", "Neutral", "NotSet"];

    public static VoiceOption[] Matching(IEnumerable<VoiceOption> voices, string language, string gender) =>
        voices.Where(v => string.Equals(v.Language, language, StringComparison.OrdinalIgnoreCase) &&
                          (gender == "Any" || string.Equals(v.Gender, gender, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

    public static VoiceOption? Resolve(IEnumerable<VoiceOption> voices, string language, string gender, string name)
    {
        var matches = Matching(voices, language, gender);
        return string.IsNullOrEmpty(name) ? matches.FirstOrDefault() :
            matches.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.Ordinal));
    }

    public static string Preview(string language) => language switch
    {
        "en" => "Welcome to Eorzea, Warrior of Light.",
        "ja" => "エオルゼアへようこそ、光の戦士。",
        "fr" => "Bienvenue en Éorzéa, Guerrier de la Lumière.",
        "de" => "Willkommen in Eorzea, Krieger des Lichts.",
        "es" => "Bienvenido a Eorzea, Guerrero de la Luz.",
        "zh" => "欢迎来到艾欧泽亚，光之战士。",
        "pt" => "Boas-vindas a Eorzea, Guerreiro da Luz.",
        _ => throw new ArgumentException("Unsupported preview language.", nameof(language)),
    };
}
