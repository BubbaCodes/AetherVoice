using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;

namespace AetherVoice;

internal static class VoiceLinePaths
{
    private static readonly Regex Voice = new(@"^(cut/.*/(vo_|voice)|sound/voice/Vo_Line/)", RegexOptions.Compiled);
    private static readonly Regex Ignored = new(
        @"^(bgcommon|music|sound/(battle|foot|instruments|strm|vfx|voice/Vo_Emote|zingle))/", RegexOptions.Compiled);

    public static bool IsSoundContainer(string path) => path.EndsWith(".scd", StringComparison.OrdinalIgnoreCase);
    public static bool IsVoiceLine(string path) => !Ignored.IsMatch(path) && Voice.IsMatch(path);
}

// Remembers which loaded sound addresses are voice lines. Addresses are reused by the game, so any
// other sound loaded at a remembered address clears it, and a voice line is consumed when it plays.
internal sealed class VoiceLineAddressTracker
{
    private readonly HashSet<nint> known = [];

    public void OnLoaded(string path, nint address)
    {
        if (VoiceLinePaths.IsVoiceLine(path))
            known.Add(address);
        else
            known.Remove(address);
    }

    public bool OnPlayed(nint address) => known.Remove(address);
}

// Decides whether an NPC line is voice acted. A line is held briefly so the game's voice playback,
// which can start just before or just after the text appears, can be noticed before TTS speaks.
internal sealed class VoicedLineGate
{
    public const long HoldMs = 600;
    public const long LookbackMs = 1500;
    private long lastVoiceMs = long.MinValue / 2;
    private string? held;
    private long heldAt;

    public long LastVoiceMs => Interlocked.Read(ref lastVoiceMs);

    public void VoicePlayed(long nowMs) => Interlocked.Exchange(ref lastVoiceMs, nowMs);

    public void Hold(string line, long nowMs)
    {
        held = line;
        heldAt = nowMs;
    }

    public void Clear() => held = null;

    // Returns the held line once it is safe to speak; null while waiting or when it was voiced.
    public string? Release(long nowMs, out bool voiced)
    {
        voiced = false;
        if (held == null)
            return null;
        if (LastVoiceMs >= heldAt - LookbackMs)
        {
            held = null;
            voiced = true;
            return null;
        }
        if (nowMs - heldAt < HoldMs)
            return null;
        var line = held;
        held = null;
        return line;
    }

    public bool VoicePlayedSince(long sinceMs) => LastVoiceMs >= sinceMs;
}
