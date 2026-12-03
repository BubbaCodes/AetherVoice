using System;

namespace AetherVoice;

internal sealed class LocalTranslationStartup
{
    private bool attempted;

    public bool ShouldStart(bool installed, bool useAiTranslation, string endpoint)
    {
        if (attempted || !installed || useAiTranslation || !UsesBundledServer(endpoint))
            return false;

        attempted = true;
        return true;
    }

    public static bool UsesBundledServer(string endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttp &&
        (uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
         uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) &&
        uri.Port == 5000 &&
        string.IsNullOrEmpty(uri.UserInfo) &&
        string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment);
}
