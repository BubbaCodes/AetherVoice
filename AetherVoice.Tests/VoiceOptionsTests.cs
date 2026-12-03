using System;
using System.Linq;
using Xunit;

namespace AetherVoice;

public sealed class VoiceOptionsTests
{
    private static readonly VoiceOption[] Voices =
    [
        new("English female", "en-US", "Female"),
        new("English male", "en-GB", "Male"),
        new("Canadian", "en-CA", "Female"),
        new("Spanish Spain", "es-ES", "Female"),
        new("Spanish Mexico", "es-MX", "Female"),
        new("Spanish Argentina", "es-AR", "Male"),
        new("Japanese female", "ja-JP", "Female"),
        new("Korean female", "ko-KR", "Female"),
        new("Chinese female", "zh-CN", "Female"),
        new("Portuguese male", "pt-BR", "Male"),
    ];

    [Fact]
    public void FiltersVoicesByLanguageAndGender()
    {
        Assert.Equal(new[] { "English male" },
            VoiceOptions.Matching(Voices, "en", "Male").Select(v => v.Name));
        Assert.Equal(3, VoiceOptions.Matching(Voices, "en", "Any").Length);
        Assert.Empty(VoiceOptions.Matching(Voices, "ja", "Male"));
        Assert.Equal("Chinese female", VoiceOptions.Resolve(Voices, "zh", "Any", "")?.Name);
        Assert.Equal("Portuguese male", VoiceOptions.Resolve(Voices, "pt", "Male", "")?.Name);
        Assert.Equal("Korean female", VoiceOptions.Resolve(Voices, "ko", "Any", "")?.Name);
    }

    [Theory]
    [InlineData("en-NA", "English female", "Canadian")]
    [InlineData("en-GB", "English male", null)]
    [InlineData("es-419", "Spanish Mexico", "Spanish Argentina")]
    [InlineData("es-ES", "Spanish Spain", null)]
    public void RegionalVoiceSelectionDoesNotFallBackToOtherRegions(string language, string first, string? second)
    {
        var matches = VoiceOptions.Matching(Voices, language, "Any").Select(v => v.Name).ToArray();
        Assert.Equal(second == null ? new[] { first } : new[] { first, second }, matches);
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
    [InlineData("en-NA", "Welcome to Eorzea, Warrior of Light.")]
    [InlineData("en-GB", "Welcome to Eorzea, Warrior of Light.")]
    [InlineData("ja", "エオルゼアへようこそ、光の戦士。")]
    [InlineData("ko", "에오르제아에 오신 것을 환영합니다, 빛의 전사여.")]
    [InlineData("fr", "Bienvenue en Éorzéa, Guerrier de la Lumière.")]
    [InlineData("de", "Willkommen in Eorzea, Krieger des Lichts.")]
    [InlineData("es", "Bienvenido a Eorzea, Guerrero de la Luz.")]
    [InlineData("es-419", "Bienvenido a Eorzea, Guerrero de la Luz.")]
    [InlineData("es-ES", "Bienvenido a Eorzea, Guerrero de la Luz.")]
    [InlineData("zh", "欢迎来到艾欧泽亚，光之战士。")]
    [InlineData("pt", "Boas-vindas a Eorzea, Guerreiro da Luz.")]
    public void EverySupportedLanguageHasAnOfflinePreview(string language, string expected) =>
        Assert.Equal(expected, VoiceOptions.Preview(language));

    [Fact]
    public void UnsupportedPreviewDoesNotSilentlyUseAnotherLanguage() =>
        Assert.Throws<ArgumentException>(() => VoiceOptions.Preview("xx"));
}
