namespace AetherVoice;

internal static class SpeechText
{
    public static string ForChat(string text, string? sender, bool includeSender) =>
        includeSender && !string.IsNullOrWhiteSpace(sender) ? $"{sender.Trim()}: {text}" : text;
}
