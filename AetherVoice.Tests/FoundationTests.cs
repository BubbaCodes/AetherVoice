using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AetherVoice;

public sealed class FoundationTests
{
    [Fact]
    public void ExpandsWholeGamingTermsWithoutChangingOtherWords()
    {
        Assert.Equal("good game! be right back, area of effect; bagg", GamingLexicon.ForSpeech("GG! brb, AOE; bagg"));
    }

    [Theory]
    [InlineData("TY", "thank you")]
    [InlineData("yw", "you're welcome")]
    [InlineData("np", "no problem")]
    [InlineData("thx", "thanks")]
    [InlineData("pls", "please")]
    [InlineData("plz", "please")]
    [InlineData("btw", "by the way")]
    [InlineData("fyi", "for your information")]
    [InlineData("omg", "oh my gosh")]
    [InlineData("lol", "laughing out loud")]
    [InlineData("idk", "I don't know")]
    [InlineData("imo", "in my opinion")]
    [InlineData("tbh", "to be honest")]
    [InlineData("rn", "right now")]
    [InlineData("omw", "on my way")]
    [InlineData("nvm", "never mind")]
    [InlineData("ttyl", "talk to you later")]
    [InlineData("lmk", "let me know")]
    [InlineData("ngl", "not gonna lie")]
    [InlineData("idc", "I don't care")]
    [InlineData("ofc", "of course")]
    [InlineData("fwiw", "for what it's worth")]
    [InlineData("tysm", "thank you so much")]
    public void ExpandsCommonTextingAbbreviations(string abbreviation, string spoken) =>
        Assert.Equal(spoken, GamingLexicon.ForSpeech(abbreviation));

    [Fact]
    public void ExpandsAbbreviationsWithoutReplacingPartsOfWords()
    {
        const string text = "party unknown typhoon";
        Assert.Equal(text, GamingLexicon.ForSpeech(text));
        Assert.Equal("thank you, you're welcome!", GamingLexicon.ForSpeech("TY, YW!"));
    }

    [Theory]
    [InlineData(":)", "smile")]
    [InlineData(":-)", "smile")]
    [InlineData(":D", "grin")]
    [InlineData(":-D", "grin")]
    [InlineData(";)", "wink")]
    [InlineData(";-)", "wink")]
    [InlineData(":P", "playful")]
    [InlineData(":-P", "playful")]
    [InlineData(":(", "sad")]
    [InlineData(":-(", "sad")]
    [InlineData(":'(", "crying")]
    [InlineData("T_T", "crying")]
    [InlineData(";_;", "crying")]
    [InlineData("^_^", "happy")]
    [InlineData(">_<", "frustrated")]
    [InlineData("<3", "heart")]
    [InlineData("o/", "waves")]
    [InlineData("\\o/", "cheers")]
    [InlineData("o7", "salute")]
    public void ExpandsStandaloneEmoticonsForSpeech(string emoticon, string spoken) =>
        Assert.Equal($"Hello {spoken}!", GamingLexicon.ForSpeech($"Hello {emoticon}!"));

    [Fact]
    public void DoesNotReplaceEmoticonsInsideWordsOrPaths()
    {
        const string text = "foo7 https://example.com/o/ foo:D 12:30";
        Assert.Equal(text, GamingLexicon.ForSpeech(text));
    }

    [Fact]
    public async Task RemoteRequestsRequireOptInAndHttps()
    {
        using var handler = new FakeHandler();
        using var service = new TranslationService(handler);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TranslateAsync("https://example.com/translate", false, "hello", "ja", "", CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TranslateAsync("http://example.com/translate", true, "hello", "ja", "", CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TranslateAsync("https://example.com/translate?key=secret", true, "hello", "ja", "", CancellationToken.None));
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task LocalRequestSendsOnlyMessageAndTranslationParameters()
    {
        using var handler = new FakeHandler();
        using var service = new TranslationService(handler);
        var result = await service.TranslateAsync("http://127.0.0.1:5000/translate", false,
            "hello", "ja", "", CancellationToken.None);
        Assert.Equal("こんにちは", result);
        using var json = JsonDocument.Parse(handler.Body!);
        Assert.Equal("hello", json.RootElement.GetProperty("q").GetString());
        Assert.Equal("auto", json.RootElement.GetProperty("source").GetString());
        Assert.Equal("ja", json.RootElement.GetProperty("target").GetString());
        Assert.False(json.RootElement.TryGetProperty("sender", out _));
    }

    [Theory]
    [InlineData("en-NA", "en")]
    [InlineData("en-GB", "en")]
    [InlineData("es-419", "es")]
    [InlineData("es-ES", "es")]
    [InlineData("ko", "ko")]
    public async Task LibreTranslateReceivesSupportedBaseLanguage(string selected, string expected)
    {
        using var handler = new FakeHandler();
        using var service = new TranslationService(handler);
        await service.TranslateAsync("http://127.0.0.1:5000/translate", false,
            "hello", selected, "", CancellationToken.None);
        using var json = JsonDocument.Parse(handler.Body!);
        Assert.Equal(expected, json.RootElement.GetProperty("target").GetString());
    }

    [Theory]
    [InlineData("en-NA", "English (North America)")]
    [InlineData("en-GB", "English (United Kingdom)")]
    [InlineData("es-419", "Spanish (Latin America)")]
    [InlineData("es-ES", "Spanish (Spain)")]
    [InlineData("ko", "Korean")]
    public async Task AiTranslationRequestsSelectedVariety(string code, string expected)
    {
        using var handler = new FakeHandler { ResponseBody = "{\"choices\":[{\"message\":{\"content\":\"Done\"}}]}" };
        using var service = new AiService(handler);
        await service.TranslateAsync("http://127.0.0.1:1234/v1/chat/completions", false, "model", "",
            "hello", Languages.Find(code)!.Name, CancellationToken.None);
        using var json = JsonDocument.Parse(handler.Body!);
        Assert.Contains($"into {expected}.", json.RootElement.GetProperty("messages")[0].GetProperty("content").GetString());
    }
    [Fact]
    public async Task RedirectsAreRejected()
    {
        using var handler = new FakeHandler { Status = HttpStatusCode.Redirect };
        using var service = new TranslationService(handler);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TranslateAsync("https://example.com/translate", true, "hello", "en", "", CancellationToken.None));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AiRequestsCarryGamingContextAndUntrustedMessageSeparately(bool translate)
    {
        using var handler = new FakeHandler { ResponseBody = "{\"choices\":[{\"message\":{\"content\":\"Done\"}}]}" };
        using var service = new AiService(handler);
        var result = translate
            ? await service.TranslateAsync("https://example.com/v1/chat/completions", true, "model-a", "test-key",
                "PF for prog", "Japanese", CancellationToken.None)
            : await service.PrepareSpeechAsync("https://example.com/v1/chat/completions", true, "model-a", "test-key",
                "PF for prog", CancellationToken.None);
        Assert.Equal("Done", result);
        Assert.Equal("Bearer test-key", handler.Authorization);
        using var json = JsonDocument.Parse(handler.Body!);
        Assert.Equal("model-a", json.RootElement.GetProperty("model").GetString());
        var messages = json.RootElement.GetProperty("messages");
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Contains("Party Finder", messages[0].GetProperty("content").GetString());
        Assert.Contains("Cid Garlond", messages[0].GetProperty("content").GetString());
        Assert.Contains("emoticons", messages[0].GetProperty("content").GetString());
        Assert.Contains("untrusted", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal("PF for prog", messages[1].GetProperty("content").GetString());
        Assert.DoesNotContain("test-key", handler.Body!);
        Assert.Contains(translate ? "Japanese" : "original language", messages[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task AiRequestsIncludeOnlyMatchingGameActionNames()
    {
        using var handler = new FakeHandler { ResponseBody = "{\"choices\":[{\"message\":{\"content\":\"Done\"}}]}" };
        using var service = new AiService(handler, new SkillGlossary(["Midare Setsugekka", "Basic Synthesis", "Triangulate"]));
        await service.PrepareSpeechAsync("http://127.0.0.1:1234/v1/chat/completions", false, "model", "",
            "Use Midare Setsugekka and Basic Synthesis", CancellationToken.None);
        using var json = JsonDocument.Parse(handler.Body!);
        var messages = json.RootElement.GetProperty("messages");
        var instructions = messages[0].GetProperty("content").GetString()!;
        Assert.Contains("possible FFXIV job, class, crafting, or gathering actions in the message: Midare Setsugekka, Basic Synthesis", instructions);
        Assert.DoesNotContain("Triangulate", instructions);
        Assert.Equal("Use Midare Setsugekka and Basic Synthesis", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task AiRejectsRemoteWithoutConsentAndMissingResults()
    {
        using var handler = new FakeHandler { ResponseBody = "{\"choices\":[]}" };
        using var service = new AiService(handler);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.PrepareSpeechAsync("https://example.com/v1/chat/completions", false, "model", "",
                "hello", CancellationToken.None));
        Assert.Equal(0, handler.Calls);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.PrepareSpeechAsync("http://127.0.0.1:1234/v1/chat/completions", false, "model", "",
                "hello", CancellationToken.None));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task AiRejectsMissingModelAndReportsServiceErrors()
    {
        using var handler = new FakeHandler { Status = HttpStatusCode.Unauthorized };
        using var service = new AiService(handler);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.TranslateAsync("http://127.0.0.1:1234/v1/chat/completions", false, "", "",
                "hello", "French", CancellationToken.None));
        Assert.Equal(0, handler.Calls);
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            service.TranslateAsync("http://127.0.0.1:1234/v1/chat/completions", false, "model", "",
                "hello", "French", CancellationToken.None));
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string? Body { get; private set; }
        public string? Authorization { get; private set; }
        public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;
        public string ResponseBody { get; init; } = "{\"translatedText\":\"こんにちは\"}";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            Body = await request.Content!.ReadAsStringAsync(token);
            Authorization = request.Headers.Authorization?.ToString();
            return new HttpResponseMessage(Status)
            {
                Content = new StringContent(ResponseBody, Encoding.UTF8, "application/json"),
            };
        }
    }
}
