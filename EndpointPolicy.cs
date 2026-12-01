using System;

namespace AetherVoice;

internal static class EndpointPolicy
{
    public static Uri Validate(string endpoint, bool allowRemote)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("Enter an HTTP(S) endpoint without URL credentials, a query, or a fragment.");
        if (!uri.IsLoopback && !allowRemote)
            throw new InvalidOperationException("Remote access is disabled. Enable it before sending chat to this service.");
        if (!uri.IsLoopback && uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Remote services require HTTPS.");
        return uri;
    }
}
