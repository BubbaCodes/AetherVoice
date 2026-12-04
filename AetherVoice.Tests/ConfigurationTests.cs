using System;
using System.Text.Json;
using Dalamud.Plugin;
using Xunit;

namespace AetherVoice;

public sealed class ConfigurationTests
{
    [Fact]
    public void NewConfigurationEnablesLocalSpeechAndTranslationWithoutCapturingChat()
    {
        var config = new Configuration();
        Assert.True(config.AutoSpeak);
        Assert.True(config.AutoTranslate);
        Assert.True(config.IncludeSenderName);
        Assert.False(config.UseAiSpeechPreparation);
        Assert.False(config.UseAiTranslation);
        Assert.False(config.CaptureSay);
        Assert.False(config.CaptureParty);
        Assert.False(config.AllowRemoteTranslation);
    }

    [Fact]
    public void SavedSpeechAndTranslationChoicesSurviveUpgrade()
    {
        var config = JsonSerializer.Deserialize<Configuration>(
            """{"AutoSpeak":false,"AutoTranslate":false,"UseAiTranslation":true}""");
        Assert.NotNull(config);
        Assert.False(config.AutoSpeak);
        Assert.False(config.AutoTranslate);
        Assert.True(config.UseAiTranslation);
        Assert.True(config.IncludeSenderName);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    [InlineData("en-NA")]
    [InlineData("en-GB")]
    [InlineData("es-419")]
    [InlineData("es-ES")]
    [InlineData("ko")]
    public void LanguageSelectionsSurviveSerialization(string code)
    {
        var config = JsonSerializer.Deserialize<Configuration>(JsonSerializer.Serialize(
            new Configuration { SpeechLanguage = code, TargetLanguage = code }));
        Assert.NotNull(config);
        Assert.Equal(code, config.SpeechLanguage);
        Assert.Equal(code, config.TargetLanguage);
        Assert.NotNull(Languages.Find(code));
    }
}

internal static class Plugin
{
    internal static IDalamudPluginInterface Interface => throw new InvalidOperationException("Not available in tests.");
    internal static Dalamud.Plugin.Services.IPluginLog Log => throw new InvalidOperationException("Not available in tests.");
}
