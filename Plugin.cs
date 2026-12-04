using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Numerics;
using System.Speech.Synthesis;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Chat;
using Dalamud.Game.Command;
using Dalamud.Game;
using Dalamud.Game.Text;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace AetherVoice;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface Interface { get; private set; } = null!;
    [PluginService] internal static ICommandManager Commands { get; private set; } = null!;
    [PluginService] internal static IChatGui Chat { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static ISigScanner SigScanner { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider GameInterop { get; private set; } = null!;
    [PluginService] internal static IDataManager Data { get; private set; } = null!;

    private readonly WindowSystem windows = new("AetherVoice");
    private readonly GameTheme theme = new();
    private readonly MainWindow window;
    private readonly VoiceLineDetector voiceDetector;

    public Plugin()
    {
        var configuration = Interface.GetPluginConfig() as Configuration ?? new Configuration();
        var gate = new VoicedLineGate();
        voiceDetector = new VoiceLineDetector(SigScanner, GameInterop, Log, gate);
        window = new MainWindow(configuration, gate, voiceDetector, theme);
        windows.AddWindow(window);
        Commands.AddHandler("/aethervoice", new CommandInfo((_, _) => window.Toggle())
        {
            HelpMessage = "Open AetherVoice chat speech and translation.",
        });
        Chat.ChatMessage += OnChatMessage;
        Framework.Update += OnUpdate;
        Interface.UiBuilder.Draw += Draw;
        Interface.UiBuilder.OpenMainUi += window.Toggle;
        Interface.UiBuilder.OpenConfigUi += window.Toggle;
    }

    private void Draw()
    {
        if (window.IsOpen)
            theme.Draw(windows.Draw);
        else
            windows.Draw();
    }

    private void OnUpdate(IFramework framework)
    {
        window.UpdateNpcDialogue();
        window.UpdateRequests();
    }

    private void OnChatMessage(IHandleableChatMessage message)
    {
        if (!message.IsHandled)
            window.Receive(message.LogKind, message.Sender.TextValue, message.Message.TextValue);
    }

    public void Dispose()
    {
        Chat.ChatMessage -= OnChatMessage;
        Framework.Update -= OnUpdate;
        Interface.UiBuilder.Draw -= Draw;
        Interface.UiBuilder.OpenMainUi -= window.Toggle;
        Interface.UiBuilder.OpenConfigUi -= window.Toggle;
        Commands.RemoveHandler("/aethervoice");
        windows.RemoveAllWindows();
        window.Dispose();
        theme.Dispose();
        voiceDetector.Dispose();
    }
}

internal sealed class MainWindow : Window, IDisposable
{
    private readonly Configuration config;
    private readonly List<ChatRecord> records = [];
    private readonly TranslationService translator = new();
    private readonly AiService ai;
    private readonly LibreTranslateInstaller libre = new(System.IO.Path.Combine(Plugin.Interface.GetPluginConfigDirectory(), "LibreTranslate"));
    private readonly VoiceLanguageInstaller voiceInstaller = new();
    private readonly LocalTranslationStartup localTranslationStartup = new();
    private readonly CancellationTokenSource cancellation = new();
    private readonly NpcDialogueTracker npcDialogue = new();
    private readonly VoicedLineGate voiceGate;
    private readonly VoiceLineDetector voiceDetector;
    private readonly GameTheme theme;
    private long npcSpokenAt;
    private readonly Queue<(string Text, string? Sender)> queuedChat = new();
    private readonly ConcurrentQueue<Exception> speechErrors = new();
    private Prompt? npcPrompt;
    private SpeechSynthesizer? speech;
    private VoiceOption[] voices = [];
    private InstalledVoiceLanguage[] installedVoiceLanguages = [];
    private bool voicesLoaded;
    private int installLanguage;
    private Task<string>? pendingTranslation;
    private Task<string>? pendingSpeech;
    private CancellationTokenSource? speechCancellation;
    private bool pendingNpcSpeech;
    private string? pendingSpeechSender;
    private bool activeNpcSpeech;
    private ChatRecord? translating;
    private string apiKey = string.Empty;
    private string aiApiKey = string.Empty;
    private string status = string.Empty;
    private string speechStatus = string.Empty;

    public MainWindow(Configuration config, VoicedLineGate voiceGate, VoiceLineDetector voiceDetector, GameTheme theme) : base("AetherVoice###AetherVoice")
    {
        this.config = config;
        this.voiceGate = voiceGate;
        this.voiceDetector = voiceDetector;
        this.theme = theme;
        var actions = Plugin.Data.GetExcelSheet<Lumina.Excel.Sheets.Action>(ClientLanguage.English)
            .Where(action => action.IsPlayerAction && action.ClassJobCategory.RowId != 0)
            .Select(action => action.Name.ToString());
        var crafts = Plugin.Data.GetExcelSheet<Lumina.Excel.Sheets.CraftAction>(ClientLanguage.English)
            .Select(action => action.Name.ToString());
        ai = new AiService(new SkillGlossary(actions.Concat(crafts)));
        Size = new Vector2(640, 570);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public void Receive(XivChatType type, string sender, string text)
    {
        var channel = ChatChannels.FromType(type);
        if (string.IsNullOrWhiteSpace(text) || channel == null)
            return;
        var (capture, speak) = ChannelSettings(channel.Value);
        if (!capture)
            return;
        var record = new ChatRecord(sender, text);
        AddRecord(record);
        var speakNow = ChatChannels.ShouldSpeak(capture, config.AutoSpeak, speak);
        if (speakNow)
            Speak(text, sender: sender);
        if (config.AutoTranslate)
        {
            record.SpeakTranslation = speakNow;
            StartTranslation(record);
        }
    }

    private void AddRecord(ChatRecord record)
    {
        RecordPruning.Prune(records, r => r.Received, DateTime.UtcNow);
        records.Insert(0, record);
    }

    private bool AnyChannelCaptured() => Enum.GetValues<ChatChannel>().Any(c => ChannelSettings(c).Capture);

    private (bool Capture, bool Speak) ChannelSettings(ChatChannel channel) => channel switch
    {
        ChatChannel.Say => (config.CaptureSay, config.SpeakSay),
        ChatChannel.Shout => (config.CaptureShout, config.SpeakShout),
        ChatChannel.Yell => (config.CaptureYell, config.SpeakYell),
        ChatChannel.IncomingTell => (config.CaptureTell, config.SpeakTell),
        ChatChannel.OutgoingTell => (config.CaptureOutgoingTell, config.SpeakOutgoingTell),
        ChatChannel.Party => (config.CaptureParty, config.SpeakParty),
        ChatChannel.Alliance => (config.CaptureAlliance, config.SpeakAlliance),
        ChatChannel.FreeCompany => (config.CaptureFreeCompany, config.SpeakFreeCompany),
        ChatChannel.Linkshell => (config.CaptureLinkshell, config.SpeakLinkshell),
        ChatChannel.CrossWorldLinkshell => (config.CaptureCrossWorldLinkshell, config.SpeakCrossWorldLinkshell),
        ChatChannel.NoviceNetwork => (config.CaptureNoviceNetwork, config.SpeakNoviceNetwork),
        ChatChannel.PvpTeam => (config.CapturePvpTeam, config.SpeakPvpTeam),
        _ => throw new ArgumentOutOfRangeException(nameof(channel)),
    };

    public override void Draw()
    {
        DrawLibreTranslate();
        ImGui.Separator();
        ImGui.TextWrapped("Capture controls recent messages and automatic translation. Speech also requires capture and the master speech toggle. Recent-message history is kept in memory.");
        Checkbox("Speak captured messages", config.AutoSpeak, v => config.AutoSpeak = v);
        if (!AnyChannelCaptured())
            ImGui.TextWrapped("No chat channels are captured, so real chat is ignored. Open \"Chat channels\" below and tick Capture (and Speak) for the channels you want.");
        Checkbox("Include sender name in chat speech", config.IncludeSenderName, v => config.IncludeSenderName = v);
        ImGui.TextWrapped("Automatic translation sends captured messages to the configured service; a local service may forward them.");
        if (ImGui.CollapsingHeader("Chat channels"))
        {
            ChannelRow("Say", config.CaptureSay, v => config.CaptureSay = v, config.SpeakSay, v => config.SpeakSay = v);
            ChannelRow("Shout", config.CaptureShout, v => config.CaptureShout = v, config.SpeakShout, v => config.SpeakShout = v);
            ChannelRow("Yell", config.CaptureYell, v => config.CaptureYell = v, config.SpeakYell, v => config.SpeakYell = v);
            ChannelRow("Incoming tell", config.CaptureTell, v => config.CaptureTell = v, config.SpeakTell, v => config.SpeakTell = v);
            ChannelRow("Outgoing tell", config.CaptureOutgoingTell, v => config.CaptureOutgoingTell = v, config.SpeakOutgoingTell, v => config.SpeakOutgoingTell = v);
            ChannelRow("Party / cross-world party", config.CaptureParty, v => config.CaptureParty = v, config.SpeakParty, v => config.SpeakParty = v);
            ChannelRow("Alliance", config.CaptureAlliance, v => config.CaptureAlliance = v, config.SpeakAlliance, v => config.SpeakAlliance = v);
            ChannelRow("Free company", config.CaptureFreeCompany, v => config.CaptureFreeCompany = v, config.SpeakFreeCompany, v => config.SpeakFreeCompany = v);
            ChannelRow("Linkshells", config.CaptureLinkshell, v => config.CaptureLinkshell = v, config.SpeakLinkshell, v => config.SpeakLinkshell = v);
            ChannelRow("Cross-world linkshells", config.CaptureCrossWorldLinkshell, v => config.CaptureCrossWorldLinkshell = v, config.SpeakCrossWorldLinkshell, v => config.SpeakCrossWorldLinkshell = v);
            ChannelRow("Novice network", config.CaptureNoviceNetwork, v => config.CaptureNoviceNetwork = v, config.SpeakNoviceNetwork, v => config.SpeakNoviceNetwork = v);
            ChannelRow("PvP team", config.CapturePvpTeam, v => config.CapturePvpTeam = v, config.SpeakPvpTeam, v => config.SpeakPvpTeam = v);
        }
        Checkbox("Speak NPC dialogue (including cutscenes)", config.SpeakNpcDialogue, v =>
        {
            config.SpeakNpcDialogue = v;
            if (!v)
                StopNpcSpeech();
        });
        ImGui.TextWrapped("Reads the NPC dialogue window when enabled.");
        Checkbox("Skip NPC lines the game voice-acts", config.SkipVoicedNpcDialogue, v =>
        {
            config.SkipVoicedNpcDialogue = v;
            voiceGate.Clear();
        });
        ImGui.TextWrapped(voiceDetector.Available
            ? "Voice-line detection is active. A voiced line is skipped, and speech already started is stopped when the game's voice plays. Non-voiced lines start about half a second late so this can be checked."
            : "Voice-line detection is unavailable (the game's sound functions were not found, often after a game patch), so NPC lines may be spoken over voice acting.");
        Checkbox("Expand common gaming abbreviations and emoticons for English speech", config.ExpandGamingTerms, v => config.ExpandGamingTerms = v);
        if (!voicesLoaded)
            RefreshVoices();
        if (ImGui.Button("Refresh installed voices"))
            RefreshVoices();
        ImGui.TextWrapped("Voices and gender choices depend on installed Windows speech voices.");
        DrawVoiceLanguages();
        ImGui.Separator();
        ImGui.TextUnformatted("Preferred spoken language");
        var speechLanguage = Languages.IndexOf(config.SpeechLanguage);
        if (ImGui.Combo("Preferred spoken language", ref speechLanguage, Languages.Names, Languages.Names.Length))
        {
            config.SpeechLanguage = Languages.Options[speechLanguage].Code;
            config.SpeechVoice = string.Empty;
            config.Save();
        }
        VoiceSelector("Preferred", config.SpeechLanguage, config.SpeechVoiceGender, config.SpeechVoice,
            (gender, voice) => { config.SpeechVoiceGender = gender; config.SpeechVoice = voice; });
        ImGui.Separator();
        ImGui.TextUnformatted("Translate to language");
        var target = Languages.IndexOf(config.TargetLanguage);
        if (ImGui.Combo("Translate to language", ref target, Languages.Names, Languages.Names.Length))
        {
            config.TargetLanguage = Languages.Options[target].Code;
            config.TargetVoice = string.Empty;
            config.Save();
        }
        VoiceSelector("Translation", config.TargetLanguage, config.TargetVoiceGender, config.TargetVoice,
            (gender, voice) => { config.TargetVoiceGender = gender; config.TargetVoice = voice; });
        if (!config.UseAiTranslation && Languages.Find(config.TargetLanguage)?.Regional == true)
            ImGui.TextWrapped("LibreTranslate uses generic English or Spanish; it cannot guarantee the selected regional variety. Use AI translation for a regional-language request.");
        ImGui.TextWrapped("With automatic translation on, translations of spoken messages are also read aloud in the translation voice, after the original. The recent-message list keeps 50 messages and clears the oldest 20 when it is full or its oldest message is over 30 minutes old.");
        ImGui.Separator();
        ImGui.TextUnformatted("Optional OpenAI-compatible AI");
        var aiEndpoint = config.AiEndpoint;
        if (ImGui.InputText("AI chat completions endpoint", ref aiEndpoint, 512))
        {
            config.AiEndpoint = aiEndpoint;
            config.Save();
        }
        var aiModel = config.AiModel;
        if (ImGui.InputText("AI model ID", ref aiModel, 256))
        {
            config.AiModel = aiModel;
            config.Save();
        }
        ImGui.InputText("AI API key (not saved)", ref aiApiKey, 512, ImGuiInputTextFlags.Password);
        Checkbox("Allow sending chat to a remote AI service", config.AllowRemoteAi, v => config.AllowRemoteAi = v);
        ImGui.TextWrapped("AI processing sends each selected message and a gaming glossary to the configured endpoint. Remote services may store text and charge fees.");
        Checkbox("Use AI for translation instead of LibreTranslate", config.UseAiTranslation, v => config.UseAiTranslation = v);
        Checkbox("Use AI to prepare speech text", config.UseAiSpeechPreparation, v => config.UseAiSpeechPreparation = v);
        ImGui.Separator();
        ImGui.TextUnformatted("LibreTranslate (when AI translation is off)");
        var endpoint = config.TranslationEndpoint;
        if (ImGui.InputText("LibreTranslate endpoint", ref endpoint, 512))
        {
            config.TranslationEndpoint = endpoint;
            config.Save();
        }
        ImGui.InputText("LibreTranslate API key (not saved)", ref apiKey, 512, ImGuiInputTextFlags.Password);
        Checkbox("Allow sending chat to a remote translation service", config.AllowRemoteTranslation,
            v => config.AllowRemoteTranslation = v);
        ImGui.TextWrapped("Translation sends message text to the configured endpoint. Local services may forward it; remote services may store text or charge fees.");
        Checkbox("Automatically translate captured messages", config.AutoTranslate, v => config.AutoTranslate = v);
        if (ImGui.Button("Test chat log"))
            RunChatTest();
        ImGui.SameLine();
        if (ImGui.Button("Clear recent messages"))
            records.Clear();
        ImGui.SameLine();
        if (ImGui.Button("Stop speech"))
        {
            speechCancellation?.Cancel();
            queuedChat.Clear();
            speech?.SpeakAsyncCancelAll();
            speechStatus = "Speech stopped.";
        }
        if (!string.IsNullOrEmpty(status))
            ImGui.TextWrapped(status);
        if (!string.IsNullOrEmpty(speechStatus))
            ImGui.TextWrapped(speechStatus);
        ImGui.Separator();
        if (ImGui.BeginChild("messages", new Vector2(0, 220), true))
        {
            foreach (var record in records)
            {
                ImGui.PushID(record.Id.ToString());
                theme.MessageText($"{record.Sender}: {record.Text}");
                if (!string.IsNullOrEmpty(record.Translation))
                    theme.MessageText($"Translation: {record.Translation}");
                if (ImGui.Button("Speak"))
                    Speak(record.Text, sender: record.Sender);
                ImGui.SameLine();
                if (ImGui.Button("Translate"))
                    StartTranslation(record);
                ImGui.Separator();
                ImGui.PopID();
            }
        }
        ImGui.EndChild();
    }

    private void Checkbox(string label, bool value, Action<bool> update)
    {
        if (ImGui.Checkbox(label, ref value))
        {
            update(value);
            config.Save();
        }
    }

    private void ChannelRow(string name, bool capture, Action<bool> updateCapture, bool speak, Action<bool> updateSpeak)
    {
        ImGui.PushID(name);
        Checkbox("Capture", capture, updateCapture);
        ImGui.SameLine();
        Checkbox("Speak", speak, updateSpeak);
        ImGui.SameLine();
        ImGui.TextUnformatted(name);
        ImGui.PopID();
    }

    private void RefreshVoices()
    {
        voicesLoaded = true;
        try
        {
            if (speech == null)
            {
                speech = new SpeechSynthesizer();
                speech.SpeakCompleted += OnSpeakCompleted;
            }
            voices = speech.GetInstalledVoices().Where(v => v.Enabled)
                .Select(v => new VoiceOption(v.VoiceInfo.Name,
                    v.VoiceInfo.Culture.Name, v.VoiceInfo.Gender.ToString()))
                .ToArray();
            installedVoiceLanguages = VoiceOptions.InstalledLanguages(voices);
            speechStatus = voices.Length == 0 ? "No enabled Windows speech voices were found." : string.Empty;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or
                                   PlatformNotSupportedException or System.Runtime.InteropServices.COMException)
        {
            Plugin.Log.Error(ex, "Unable to enumerate Windows speech voices");
            voices = [];
            installedVoiceLanguages = [];
            speechStatus = $"Unable to list Windows voices: {ex.Message}";
        }
    }

    private void DrawVoiceLanguages()
    {
        if (!ImGui.CollapsingHeader("Install and view voice languages"))
        {
            if (!string.IsNullOrEmpty(voiceInstaller.Detail))
                ImGui.TextWrapped(voiceInstaller.Detail);
            return;
        }
        ImGui.TextWrapped("Install Windows speech features for a language and region. This downloads Windows components, changes system-wide features, and asks for administrator approval. Installation may slow down the game; avoid installing during gameplay.");
        ImGui.BeginDisabled(voiceInstaller.Installing);
        ImGui.Combo("Language to install", ref installLanguage, VoiceLanguageInstaller.Names, VoiceLanguageInstaller.Names.Length);
        if (ImGui.Button("Install selected language"))
            voiceInstaller.Start(VoiceLanguageInstaller.Languages[installLanguage]);
        ImGui.EndDisabled();
        if (!string.IsNullOrEmpty(voiceInstaller.Detail))
            ImGui.TextWrapped(voiceInstaller.Detail);
        ImGui.TextWrapped("Installed voice languages available to this game session:");
        if (installedVoiceLanguages.Length == 0)
            ImGui.TextWrapped("No enabled Windows voices available.");
        foreach (var language in installedVoiceLanguages)
            ImGui.BulletText($"{language.Name} ({language.Culture}): {language.VoiceCount} voice(s)");
        ImGui.TextWrapped("Restart the game after installing voices to update this list.");
    }

    private void VoiceSelector(string label, string language, string gender, string name, Action<string, string> update)
    {
        ImGui.PushID(label);
        var genderIndex = Array.IndexOf(VoiceOptions.Genders, gender);
        if (ImGui.Combo("Voice gender", ref genderIndex, VoiceOptions.Genders, VoiceOptions.Genders.Length))
        {
            gender = VoiceOptions.Genders[genderIndex];
            name = string.Empty;
            update(gender, name);
            config.Save();
        }
        var matches = VoiceOptions.Matching(voices, language, gender);
        var names = new string[matches.Length + 1];
        names[0] = "Automatic";
        for (var i = 0; i < matches.Length; i++)
            names[i + 1] = $"{matches[i].Name} ({matches[i].Gender})";
        var voiceIndex = string.IsNullOrEmpty(name) ? 0 : Array.FindIndex(matches, v => v.Name == name) + 1;
        if (!string.IsNullOrEmpty(name) && voiceIndex == 0)
            voiceIndex = -1;
        if (ImGui.Combo("Voice", ref voiceIndex, names, names.Length))
        {
            name = voiceIndex == 0 ? string.Empty : matches[voiceIndex - 1].Name;
            update(gender, name);
            config.Save();
        }
        if (VoiceOptions.Resolve(voices, language, gender, name) == null)
            ImGui.TextWrapped(string.IsNullOrEmpty(name)
                ? "No matching voice is available. Install a voice or change the selection."
                : $"Selected voice '{name}' is unavailable. Refresh voices or choose another.");
        if (ImGui.Button("Listen to both voices"))
            PreviewVoices();
        ImGui.PopID();
    }

    private void PreviewVoices()
    {
        try
        {
            var preferred = VoiceOptions.Resolve(voices, config.SpeechLanguage, config.SpeechVoiceGender, config.SpeechVoice);
            var target = VoiceOptions.Resolve(voices, config.TargetLanguage, config.TargetVoiceGender, config.TargetVoice);
            if (preferred == null || target == null || speech == null)
            {
                speechStatus = "Install or select available voices for both languages before previewing.";
                return;
            }
            var (preferredPrompt, targetPrompt) = VoiceOptions.PreviewPrompts(
                preferred, config.SpeechLanguage, target, config.TargetLanguage);
            speechCancellation?.Cancel();
            speech.SpeakAsyncCancelAll();
            speech.SpeakAsync(preferredPrompt);
            speech.SpeakAsync(targetPrompt);
            activeNpcSpeech = false;
            speechStatus = "Playing preferred-language and translation-language previews.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or
                                   PlatformNotSupportedException or System.Runtime.InteropServices.COMException)
        {
            Plugin.Log.Error(ex, "Unable to preview Windows voices");
            speechStatus = $"Voice preview failed: {ex.Message}";
        }
    }

    public unsafe void UpdateNpcDialogue()
    {
        var skipVoiced = config.SkipVoicedNpcDialogue && voiceDetector.Available;
        var now = Environment.TickCount64;
        if (!config.SpeakNpcDialogue)
        {
            voiceGate.Clear();
            npcDialogue.Reset();
            return;
        }
        if (skipVoiced)
        {
            var ready = voiceGate.Release(now, out var voiced);
            if (voiced)
                speechStatus = "Skipped a voice-acted NPC line.";
            if (ready != null)
                SpeakNpcLine(ready, now);
            if (activeNpcSpeech && voiceGate.VoicePlayedSince(npcSpokenAt))
            {
                CancelNpcSpeech();
                speechStatus = "Stopped NPC speech because the game played a voice line.";
            }
        }
        var addon = (AddonTalk*)(nint)Plugin.GameGui.GetAddonByName("Talk", 1);
        if (addon == null || !addon->AtkUnitBase.IsVisible ||
            addon->AtkTextNode220 == null || addon->AtkTextNode228 == null)
        {
            voiceGate.Clear();
            npcDialogue.Reset();
            return;
        }
        var speaker = addon->AtkTextNode220->NodeText.AsDalamudSeString().TextValue;
        var text = addon->AtkTextNode228->NodeText.AsDalamudSeString().TextValue;
        if (!npcDialogue.TryRead(speaker, text, out var line))
            return;
        if (skipVoiced)
            voiceGate.Hold(line, now);
        else
            SpeakNpcLine(line, now);
    }

    private void SpeakNpcLine(string line, long now)
    {
        npcSpokenAt = now;
        Speak(line, true);
    }

    private void CancelNpcSpeech()
    {
        if (pendingNpcSpeech)
            speechCancellation?.Cancel();
        if (npcPrompt != null)
            speech?.SpeakAsyncCancel(npcPrompt);
        activeNpcSpeech = false;
    }

    private void StopNpcSpeech()
    {
        voiceGate.Clear();
        npcDialogue.Reset();
        CancelNpcSpeech();
    }

    private void Speak(string text, bool npc = false, string? sender = null)
    {
        if (!config.UseAiSpeechPreparation)
        {
            PlaySpeech(text, npc, sender);
            return;
        }
        if (pendingSpeech != null)
        {
            if (npc)
            {
                npcDialogue.Queue(text);
                if (pendingNpcSpeech)
                    speechCancellation?.Cancel();
                speechStatus = "Waiting to prepare the latest NPC dialogue.";
                return;
            }
            speechStatus = "AI speech preparation is busy; this message is queued.";
            if (queuedChat.Count < 20)
                queuedChat.Enqueue((text, sender));
            else
                speechStatus = "AI speech preparation is busy and the queue is full; this message was skipped.";
            return;
        }
        speechCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
        pendingNpcSpeech = npc;
        pendingSpeechSender = sender;
        pendingSpeech = ai.PrepareSpeechAsync(config.AiEndpoint, config.AllowRemoteAi, config.AiModel,
            aiApiKey, text, speechCancellation.Token);
        speechStatus = "Preparing speech with AI...";
    }

    private void SpeakTranslation(ChatRecord record)
    {
        if (string.Equals(record.Translation.Trim(), record.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            return;
        try
        {
            if (!voicesLoaded)
                RefreshVoices();
            var voice = VoiceOptions.Resolve(voices, config.TargetLanguage, config.TargetVoiceGender, config.TargetVoice);
            if (voice == null || speech == null)
            {
                speechStatus = $"No matching Windows voice for translation language '{config.TargetLanguage}'.";
                return;
            }
            // A prompt-level voice keeps the original message's queued speech intact.
            var prompt = VoiceOptions.CreatePrompt(voice);
            SpeechText.AppendWithNames(prompt,
                SpeechText.ForChat(record.Translation, record.Sender, config.IncludeSenderName), config.TargetLanguage);
            prompt.EndVoice();
            speech.SpeakAsync(prompt);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or
                                   PlatformNotSupportedException or System.Runtime.InteropServices.COMException)
        {
            Plugin.Log.Error(ex, "Unable to speak a translation");
            speechStatus = $"Translation speech failed: {ex.Message}";
        }
    }

    private void PlaySpeech(string text, bool npc, string? sender)
    {
        try
        {
            if (!voicesLoaded)
                RefreshVoices();
            var voice = VoiceOptions.Resolve(voices, config.SpeechLanguage, config.SpeechVoiceGender, config.SpeechVoice);
            if (voice == null || speech == null)
            {
                speechStatus = $"No matching Windows voice for '{config.SpeechLanguage}'.";
                return;
            }
            // Queue behind anything already speaking; only a newer NPC line replaces an older NPC line.
            if (npc && npcPrompt != null)
                speech.SpeakAsyncCancel(npcPrompt);
            var spokenText = config.ExpandGamingTerms && Languages.IsEnglish(config.SpeechLanguage)
                ? GamingLexicon.ForSpeech(text) : text;
            var prompt = VoiceOptions.CreatePrompt(voice);
            SpeechText.AppendWithNames(prompt,
                SpeechText.ForChat(spokenText, npc ? null : sender, config.IncludeSenderName), config.SpeechLanguage);
            prompt.EndVoice();
            var queued = new Prompt(prompt);
            speech.SpeakAsync(queued);
            npcPrompt = npc ? queued : npcPrompt;
            activeNpcSpeech = npc;
            speechStatus = string.Empty;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or
                                   PlatformNotSupportedException or System.Runtime.InteropServices.COMException)
        {
            Plugin.Log.Error(ex, "Unable to speak a message");
            speechStatus = $"Speech failed: {ex.Message}";
        }
    }

    private void DrawLibreTranslate()
    {
        ImGui.TextUnformatted("Bundled LibreTranslate");
        if (libre.State == InstallState.Installed)
        {
            var pos = ImGui.GetCursorScreenPos();
            var h = ImGui.GetTextLineHeight();
            var draw = ImGui.GetWindowDrawList();
            var color = ImGui.GetColorU32(ImGuiCol.Text);
            draw.AddLine(new Vector2(pos.X + 2, pos.Y + h * 0.55f), new Vector2(pos.X + h * 0.4f, pos.Y + h * 0.85f), color, 3f);
            draw.AddLine(new Vector2(pos.X + h * 0.4f, pos.Y + h * 0.85f), new Vector2(pos.X + h * 0.9f, pos.Y + h * 0.2f), color, 3f);
            ImGui.Dummy(new Vector2(h, h));
            ImGui.SameLine();
            ImGui.TextUnformatted("LibreTranslate downloaded");
            ImGui.SameLine();
            if (libre.ServerRunning)
            {
                if (ImGui.Button("Stop local server"))
                    libre.StopServer();
            }
            else if (ImGui.Button("Start local server"))
                libre.StartServer();
        }
        else
        {
            ImGui.TextWrapped("Download LibreTranslate to use the bundled local translation server.");
            ImGui.BeginDisabled(libre.State == InstallState.Installing);
            if (ImGui.Button("Download LibreTranslate"))
                libre.Install();
            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("Re-check"))
                libre.Check();
        }
        if (!string.IsNullOrEmpty(libre.Detail))
            ImGui.TextWrapped(libre.Detail);
        ImGui.TextWrapped("LibreTranslate is free, open-source software made by the LibreTranslate project. It is NOT affiliated with, owned by, or endorsed by BubbaCodes or AetherVoice. It is free to use; AetherVoice only downloads it for you, together with a private copy of Python, into its own plugin folder (about 1 GB with language models).");
        if (ImGui.Button("LibreTranslate website (libretranslate.com)"))
            Util.OpenLink("https://libretranslate.com");
        ImGui.SameLine();
        if (ImGui.Button("Source code (GitHub)"))
            Util.OpenLink("https://github.com/LibreTranslate/LibreTranslate");
    }

    private void RunChatTest()
    {
        const string sender = "AetherVoice Test";
        var record = new ChatRecord(sender, "Welcome to Eorzea") { SpeakTranslation = true };
        AddRecord(record);
        Speak(record.Text, sender: sender);
        StartTranslation(record);
        if (!config.AutoSpeak)
            speechStatus = "Test spoken once; \"Speak captured messages\" is off, so real chat will not be spoken.";
    }

    private void StartTranslation(ChatRecord record)
    {
        if (!config.UseAiTranslation && LocalTranslationStartup.UsesBundledServer(config.TranslationEndpoint) &&
            libre.State != InstallState.Installed)
        {
            status = "Download LibreTranslate (top of this window) to enable translation.";
            return;
        }
        if (pendingTranslation != null)
        {
            status = "A translation is already in progress; this message was not queued.";
            return;
        }
        translating = record;
        var target = Languages.Find(config.TargetLanguage);
        if (target == null)
        {
            translating = null;
            status = "Choose a valid translation language.";
            return;
        }
        pendingTranslation = config.UseAiTranslation
            ? ai.TranslateAsync(config.AiEndpoint, config.AllowRemoteAi, config.AiModel, aiApiKey,
                record.Text, target.Name, cancellation.Token)
            : translator.TranslateAsync(config.TranslationEndpoint, config.AllowRemoteTranslation,
                record.Text, target.Code, apiKey, cancellation.Token);
        status = "Translating...";
    }

    public void UpdateRequests()
    {
        voiceInstaller.Update();
        while (speechErrors.TryDequeue(out var error))
        {
            Plugin.Log.Error(error, "Windows speech playback failed");
            speechStatus = $"Speech playback failed: {error.Message}";
        }
        libre.UpdateServer();
        if (localTranslationStartup.ShouldStart(libre.State == InstallState.Installed,
                config.UseAiTranslation, config.TranslationEndpoint) && !libre.ServerRunning)
            libre.StartServer();
        RecordPruning.Prune(records, r => r.Received, DateTime.UtcNow);
        CompleteTranslation();
        CompleteSpeech();
    }

    private void OnSpeakCompleted(object? sender, SpeakCompletedEventArgs e)
    {
        if (!e.Cancelled && e.Error != null)
            speechErrors.Enqueue(e.Error);
    }

    private void CompleteTranslation()
    {
        if (pendingTranslation == null || !pendingTranslation.IsCompleted)
            return;
        try
        {
            var result = pendingTranslation.GetAwaiter().GetResult();
            if (translating != null)
            {
                translating.Translation = result;
                if (translating.SpeakTranslation)
                    SpeakTranslation(translating);
            }
            status = "Translation complete.";
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or NotSupportedException or FormatException or
                                   TaskCanceledException or System.Text.Json.JsonException)
        {
            Plugin.Log.Warning(ex, "Translation failed");
            status = $"Translation failed: {ex.Message}";
        }
        finally
        {
            pendingTranslation = null;
            translating = null;
        }
    }

    private void CompleteSpeech()
    {
        if (pendingSpeech == null || !pendingSpeech.IsCompleted)
            return;
        try
        {
            var result = pendingSpeech.GetAwaiter().GetResult();
            if (speechCancellation?.IsCancellationRequested != true)
                PlaySpeech(result, pendingNpcSpeech, pendingSpeechSender);
        }
        catch (TaskCanceledException) when (speechCancellation?.IsCancellationRequested == true)
        {
            speechStatus = "Speech stopped.";
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or NotSupportedException or FormatException or
                                   TaskCanceledException or System.Text.Json.JsonException)
        {
            Plugin.Log.Warning(ex, "AI speech preparation failed");
            speechStatus = $"AI speech preparation failed: {ex.Message}";
        }
        finally
        {
            pendingSpeech = null;
            pendingNpcSpeech = false;
            pendingSpeechSender = null;
            speechCancellation?.Dispose();
            speechCancellation = null;
            var queuedNpcLine = npcDialogue.TakeQueued();
            if (config.SpeakNpcDialogue && queuedNpcLine != null)
                Speak(queuedNpcLine, true);
            else if (queuedChat.Count > 0)
            {
                var next = queuedChat.Dequeue();
                Speak(next.Text, sender: next.Sender);
            }
        }
    }

    public void Dispose()
    {
        cancellation.Cancel();
        speechCancellation?.Cancel();
        speech?.SpeakAsyncCancelAll();
        speech?.Dispose();
        translator.Dispose();
        libre.Dispose();
        ai.Dispose();
        speechCancellation?.Dispose();
        cancellation.Dispose();
    }

    private sealed class ChatRecord(string sender, string text)
    {
        public Guid Id { get; } = Guid.NewGuid();
        public string Sender { get; } = sender;
        public string Text { get; } = text;
        public string Translation { get; set; } = string.Empty;
        public bool SpeakTranslation { get; set; }
        public DateTime Received { get; } = DateTime.UtcNow;
    }
}
