using System;
using System.Runtime.InteropServices;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;

namespace AetherVoice;

// Hooks the game's sound loader and player to notice voice-acted lines (.scd files). The signatures
// match those used by the Sound Filter and TextToTalk plugins and may break after game patches; when
// they cannot be found, Available is false and NPC speech works as before.
internal sealed unsafe class VoiceLineDetector : IDisposable
{
    private const string LoadSoundFileSignature = "E8 ?? ?? ?? ?? 48 85 C0 75 12 B0 F6";
    private const string PlaySpecificSoundSignature = "48 89 5C 24 ?? 48 89 74 24 ?? 57 48 83 EC 20 33 F6 8B DA 48 8B F9 0F BA E2 0F";

    private delegate nint LoadSoundFileDelegate(nint resourceHandle, uint arg2);
    private delegate nint PlaySpecificSoundDelegate(nint sound, int arg2);

    private readonly Hook<LoadSoundFileDelegate>? loadHook;
    private readonly Hook<PlaySpecificSoundDelegate>? playHook;
    private readonly VoiceLineAddressTracker tracker = new();
    private readonly VoicedLineGate gate;
    private readonly IPluginLog log;
    private readonly object trackerLock = new();

    public bool Available => loadHook != null && playHook != null;

    public VoiceLineDetector(ISigScanner scanner, IGameInteropProvider interop, IPluginLog log, VoicedLineGate gate)
    {
        this.log = log;
        this.gate = gate;
        try
        {
            if (scanner.TryScanText(LoadSoundFileSignature, out var load) &&
                scanner.TryScanText(PlaySpecificSoundSignature, out var play))
            {
                loadHook = interop.HookFromAddress<LoadSoundFileDelegate>(load, LoadDetour);
                playHook = interop.HookFromAddress<PlaySpecificSoundDelegate>(play, PlayDetour);
                loadHook.Enable();
                playHook.Enable();
            }
            else
            {
                log.Warning("Voice-line detection unavailable: sound signatures were not found.");
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "Voice-line detection could not be started.");
            loadHook?.Dispose();
            playHook?.Dispose();
            loadHook = null;
            playHook = null;
        }
    }

    private nint LoadDetour(nint handle, uint arg2)
    {
        var result = loadHook!.Original(handle, arg2);
        try
        {
            var name = ((ResourceHandle*)handle)->FileName.ToString();
            if (VoiceLinePaths.IsSoundContainer(name))
            {
                var data = Marshal.ReadIntPtr(handle + Marshal.SizeOf<ResourceHandle>());
                if (data != nint.Zero)
                    lock (trackerLock)
                        tracker.OnLoaded(name, data);
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "Voice-line load check failed.");
        }
        return result;
    }

    private nint PlayDetour(nint sound, int arg2)
    {
        var result = playHook!.Original(sound, arg2);
        try
        {
            var data = Marshal.ReadIntPtr(sound + Marshal.SizeOf<nint>());
            bool voiced;
            lock (trackerLock)
                voiced = tracker.OnPlayed(data);
            if (voiced)
                gate.VoicePlayed(Environment.TickCount64);
        }
        catch (Exception ex)
        {
            log.Error(ex, "Voice-line playback check failed.");
        }
        return result;
    }

    public void Dispose()
    {
        loadHook?.Dispose();
        playHook?.Dispose();
    }
}
