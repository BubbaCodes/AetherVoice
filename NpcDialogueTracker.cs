namespace AetherVoice;

internal sealed class NpcDialogueTracker
{
    private string? lastSpeaker;
    private string? lastText;
    private string? queuedLine;

    public bool TryRead(string speaker, string text, out string line)
    {
        line = text.Trim();
        speaker = speaker.Trim();
        if (line.Length == 0)
        {
            Reset();
            return false;
        }
        if (lastSpeaker == speaker && lastText == line)
            return false;
        lastSpeaker = speaker;
        lastText = line;
        return true;
    }

    public void Queue(string line) => queuedLine = line;

    public string? TakeQueued()
    {
        var line = queuedLine;
        queuedLine = null;
        return line;
    }

    public void Reset()
    {
        lastSpeaker = null;
        lastText = null;
        queuedLine = null;
    }
}
