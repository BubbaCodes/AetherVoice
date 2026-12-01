using Xunit;

namespace AetherVoice;

public sealed class SpeechTextTests
{
    [Fact]
    public void SenderCanBeIncludedOrOmitted()
    {
        Assert.Equal("Warrior Light: Hello", SpeechText.ForChat("Hello", " Warrior Light ", true));
        Assert.Equal("Hello", SpeechText.ForChat("Hello", "Warrior Light", false));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void MissingSenderDoesNotAddAPrefix(string? sender) =>
        Assert.Equal("Hello", SpeechText.ForChat("Hello", sender, true));

    [Fact]
    public void LocalAbbreviationExpansionDoesNotChangeTheSenderName() =>
        Assert.Equal("GG: good game", SpeechText.ForChat(GamingLexicon.ForSpeech("gg"), "GG", true));
}
