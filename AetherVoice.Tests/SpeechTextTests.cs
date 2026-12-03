using System.Globalization;
using System.Linq;
using System.Speech.Synthesis;
using System.Xml.Linq;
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

    [Fact]
    public void CidIsPronouncedAsANameInEnglishSpeech()
    {
        var prompt = new PromptBuilder(new CultureInfo("en-US"));
        SpeechText.AppendWithNames(prompt, "Cid: Cid's friend & CID met Lucid and Cid.", "en");
        var xml = XDocument.Parse(prompt.ToXml());
        var names = xml.Descendants().Where(e => e.Name.LocalName == "phoneme").ToArray();
        Assert.Equal(3, names.Length);
        Assert.All(names, name =>
        {
            Assert.Equal("Cid", name.Value);
            Assert.Equal("s\u026ad", name.Attribute("ph")?.Value);
        });
        Assert.Contains("CID met Lucid", xml.Root!.Value);
        Assert.Contains("friend &", xml.Root.Value);
    }

    [Fact]
    public void CidPronunciationDoesNotAlterNonEnglishSpeech()
    {
        var prompt = new PromptBuilder(new CultureInfo("ja-JP"));
        SpeechText.AppendWithNames(prompt, "Cid", "ja");
        var xml = XDocument.Parse(prompt.ToXml());
        Assert.DoesNotContain(xml.Descendants(), e => e.Name.LocalName == "phoneme");
        Assert.Equal("Cid", xml.Root!.Value);
    }

    [Theory]
    [InlineData("en-NA")]
    [InlineData("en-GB")]
    public void EnglishRegionalSpeechUsesNamePronunciations(string language)
    {
        var prompt = new PromptBuilder(new CultureInfo("en-US"));
        SpeechText.AppendWithNames(prompt, "Cid", language);
        Assert.Contains(XDocument.Parse(prompt.ToXml()).Descendants(), e => e.Name.LocalName == "phoneme");
    }

    [Theory]
    [InlineData("Midare Setsugekka", 2)]
    [InlineData("Hissatsu: Shinten", 2)]
    [InlineData("Tsubame-gaeshi", 1)]
    [InlineData("Ogi Namikiri", 2)]
    [InlineData("Iaijutsu", 1)]
    [InlineData("midare setsugekka", 2)]
    public void SamuraiSkillsReceivePhoneticPronunciation(string skill, int expected)
    {
        var prompt = new PromptBuilder(new CultureInfo("en-US"));
        SpeechText.AppendWithNames(prompt, skill, "en");
        var xml = XDocument.Parse(prompt.ToXml(), LoadOptions.PreserveWhitespace);
        Assert.Equal(expected, xml.Descendants().Count(e => e.Name.LocalName == "phoneme"));
        Assert.Equal(skill, xml.Root!.Value);
    }

    [Fact]
    public void SamuraiPronunciationsDoNotMatchWithinOtherWordsOrNonEnglish()
    {
        var english = new PromptBuilder(new CultureInfo("en-US"));
        SpeechText.AppendWithNames(english, "Midarex Higanbana_ Ogi2", "en");
        Assert.DoesNotContain(XDocument.Parse(english.ToXml()).Descendants(), e => e.Name.LocalName == "phoneme");
        var japanese = new PromptBuilder(new CultureInfo("ja-JP"));
        SpeechText.AppendWithNames(japanese, "Midare Setsugekka", "ja");
        Assert.DoesNotContain(XDocument.Parse(japanese.ToXml()).Descendants(), e => e.Name.LocalName == "phoneme");
    }
}
