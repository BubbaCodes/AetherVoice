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
        Assert.Contains("untrusted", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal("PF for prog", messages[1].GetProperty("content").GetString());
        Assert.DoesNotContain("test-key", handler.Body!);
        Assert.Contains(translate ? "Japanese" : "original language", messages[0].GetProperty("content").GetString());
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
