using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Speech.Synthesis;

namespace AetherVoice;

internal sealed record VoiceOption(string Name, string Language, string Gender);
internal sealed record InstalledVoiceLanguage(string Name, string Culture, int VoiceCount);

internal static class VoiceOptions
{
    public static readonly string[] Genders = ["Any", "Female", "Male", "Neutral", "NotSet"];

    public static InstalledVoiceLanguage[] InstalledLanguages(IEnumerable<VoiceOption> voices) =>
        voices.GroupBy(v => v.Language, StringComparer.OrdinalIgnoreCase)
            .Select(group => new InstalledVoiceLanguage(
                CultureInfo.GetCultureInfo(group.Key).DisplayName, group.Key, group.Count()))
            .OrderBy(language => language.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

    public static VoiceOption[] Matching(IEnumerable<VoiceOption> voices, string language, string gender) =>
        voices.Where(v => MatchesLanguage(v.Language, language) &&
                          (gender == "Any" || string.Equals(v.Gender, gender, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

    private static bool MatchesLanguage(string culture, string language)
    {
        var option = Languages.Find(language);
        if (option == null)
            return false;
        var parts = culture.Split('-');
        if (!string.Equals(parts[0], option.BaseCode, StringComparison.OrdinalIgnoreCase))
            return false;
        if (!option.Regional)
            return true;
        if (parts.Length < 2)
            return false;
        var region = parts[^1].ToUpperInvariant();
        return option.Code switch
        {
            "en-NA" => region is "US" or "CA",
            "en-GB" => region == "GB",
            "es-ES" => region == "ES",
            "es-419" => region is "419" or "AR" or "BO" or "BR" or "BZ" or "CL" or "CO" or "CR" or "CU" or
                "DO" or "EC" or "GT" or "HN" or "MX" or "NI" or "PA" or "PE" or "PR" or "PY" or "SV" or
                "US" or "UY" or "VE",
            _ => false,
        };
    }

    public static VoiceOption? Resolve(IEnumerable<VoiceOption> voices, string language, string gender, string name)
    {
        var matches = Matching(voices, language, gender);
        return string.IsNullOrEmpty(name) ? matches.FirstOrDefault() :
            matches.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.Ordinal));
    }

    public static PromptBuilder CreatePrompt(VoiceOption voice)
    {
        var prompt = new PromptBuilder(CultureInfo.GetCultureInfo(voice.Language));
        prompt.StartVoice(voice.Name);
        return prompt;
    }

    public static (PromptBuilder Preferred, PromptBuilder Target) PreviewPrompts(
        VoiceOption preferred, string preferredLanguage, VoiceOption target, string targetLanguage)
    {
        var preferredPrompt = CreatePrompt(preferred);
        preferredPrompt.AppendText(Preview(preferredLanguage));
        preferredPrompt.EndVoice();
        var targetPrompt = CreatePrompt(target);
        targetPrompt.AppendText(Preview(targetLanguage));
        targetPrompt.EndVoice();
        return (preferredPrompt, targetPrompt);
    }

    public static string Preview(string language) => Languages.Find(language)?.BaseCode switch
    {
        "en" => "Welcome to Eorzea, Warrior of Light.",
        "ja" => "エオルゼアへようこそ、光の戦士。",
        "ko" => "에오르제아에 오신 것을 환영합니다, 빛의 전사여.",
        "fr" => "Bienvenue en Éorzéa, Guerrier de la Lumière.",
        "de" => "Willkommen in Eorzea, Krieger des Lichts.",
        "es" => "Bienvenido a Eorzea, Guerrero de la Luz.",
        "zh" => "欢迎来到艾欧泽亚，光之战士。",
        "pt" => "Boas-vindas a Eorzea, Guerreiro da Luz.",
        _ => throw new ArgumentException("Unsupported preview language.", nameof(language)),
    };
}
