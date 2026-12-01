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
}

internal static class Plugin
{
    internal static IDalamudPluginInterface Interface => throw new InvalidOperationException("Not available in tests.");
}
