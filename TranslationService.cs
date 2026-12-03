using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace AetherVoice;

internal sealed class TranslationService : IDisposable
{
    private readonly HttpClient client;

    public TranslationService() : this(new HttpClientHandler { AllowAutoRedirect = false })
    {
    }

    internal TranslationService(HttpMessageHandler handler)
    {
        client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
    }

    public async Task<string> TranslateAsync(string endpoint, bool allowRemote, string text, string target,
        string apiKey, CancellationToken cancellationToken)
    {
        var uri = EndpointPolicy.Validate(endpoint, allowRemote);
        var language = Languages.Find(target) ??
            throw new InvalidOperationException("Choose a valid translation language.");

        var request = new TranslationRequest(text, "auto", language.BaseCode, "text",
            string.IsNullOrWhiteSpace(apiKey) ? null : apiKey);
        using var response = await client.PostAsJsonAsync(uri, request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode is >= HttpStatusCode.MultipleChoices and < HttpStatusCode.BadRequest)
            throw new InvalidOperationException("The translation service redirected the request; redirects are disabled.");
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<TranslationResponse>(cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(result?.TranslatedText))
            throw new InvalidOperationException("The translation service returned no translated text.");
        return result.TranslatedText;
    }

    public void Dispose() => client.Dispose();

    private sealed record TranslationRequest(
        [property: JsonPropertyName("q")] string Text,
        [property: JsonPropertyName("source")] string Source,
        [property: JsonPropertyName("target")] string Target,
        [property: JsonPropertyName("format")] string Format,
        [property: JsonPropertyName("api_key")] string? ApiKey);

    private sealed record TranslationResponse([property: JsonPropertyName("translatedText")] string? TranslatedText);
}
