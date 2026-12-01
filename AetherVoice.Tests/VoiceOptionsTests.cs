using System;
using System.Linq;
using Xunit;

namespace AetherVoice;

public sealed class VoiceOptionsTests
{
    private static readonly VoiceOption[] Voices =
    [
        new("English female", "en", "Female"),
        new("English male", "en", "Male"),
        new("Japanese female", "ja", "Female"),
        new("Chinese female", "zh", "Female"),
        new("Portuguese male", "pt", "Male"),
    ];

    [Fact]
    public void FiltersVoicesByLanguageAndGender()
    {
        Assert.Equal(new[] { "English male" },
            VoiceOptions.Matching(Voices, "en", "Male").Select(v => v.Name));
        Assert.Equal(2, VoiceOptions.Matching(Voices, "en", "Any").Length);
        Assert.Empty(VoiceOptions.Matching(Voices, "ja", "Male"));
        Assert.Equal("Chinese female", VoiceOptions.Resolve(Voices, "zh", "Any", "")?.Name);
        Assert.Equal("Portuguese male", VoiceOptions.Resolve(Voices, "pt", "Male", "")?.Name);
    }

    [Fact]
    public void ExplicitMissingVoiceDoesNotFallBackToAnother()
    {
        Assert.Equal("English female", VoiceOptions.Resolve(Voices, "en", "Any", "")?.Name);
        Assert.Equal("English male", VoiceOptions.Resolve(Voices, "en", "Male", "English male")?.Name);
        Assert.Null(VoiceOptions.Resolve(Voices, "en", "Male", "English female"));
        Assert.Null(VoiceOptions.Resolve(Voices, "fr", "Any", ""));
    }

    [Theory]
    [InlineData("en", "Welcome to Eorzea, Warrior of Light.")]
    [InlineData("ja", "エオルゼアへようこそ、光の戦士。")]
    [InlineData("fr", "Bienvenue en Éorzéa, Guerrier de la Lumière.")]
    [InlineData("de", "Willkommen in Eorzea, Krieger des Lichts.")]
    [InlineData("es", "Bienvenido a Eorzea, Guerrero de la Luz.")]
    [InlineData("zh", "欢迎来到艾欧泽亚，光之战士。")]
    [InlineData("pt", "Boas-vindas a Eorzea, Guerreiro da Luz.")]
    public void EverySupportedLanguageHasAnOfflinePreview(string language, string expected) =>
        Assert.Equal(expected, VoiceOptions.Preview(language));

    [Fact]
    public void UnsupportedPreviewDoesNotSilentlyUseAnotherLanguage() =>
        Assert.Throws<ArgumentException>(() => VoiceOptions.Preview("xx"));
}
