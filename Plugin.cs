using System;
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
using Dalamud.Game.Text;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace AetherVoice;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface Interface { get; private set; } = null!;
    [PluginService] internal static ICommandManager Commands { get; private set; } = null!;
    [PluginService] internal static IChatGui Chat { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private readonly WindowSystem windows = new("AetherVoice");
    private readonly MainWindow window;

    public Plugin()
    {
        var configuration = Interface.GetPluginConfig() as Configuration ?? new Configuration();
        window = new MainWindow(configuration);
        windows.AddWindow(window);
        Commands.AddHandler("/aethervoice", new CommandInfo((_, _) => window.Toggle())
        {
            HelpMessage = "Open AetherVoice chat speech and translation.",
        });
        Chat.ChatMessage += OnChatMessage;
        Framework.Update += OnUpdate;
        Interface.UiBuilder.Draw += windows.Draw;
        Interface.UiBuilder.OpenMainUi += window.Toggle;
        Interface.UiBuilder.OpenConfigUi += window.Toggle;
    }

    private void OnUpdate(IFramework framework) => window.UpdateRequests();

    private void OnChatMessage(IHandleableChatMessage message)
    {
        if (!message.IsHandled)
            window.Receive(message.LogKind, message.Sender.TextValue, message.Message.TextValue);
    }

    public void Dispose()
    {
        Chat.ChatMessage -= OnChatMessage;
        Framework.Update -= OnUpdate;
        Interface.UiBuilder.Draw -= windows.Draw;
        Interface.UiBuilder.OpenMainUi -= window.Toggle;
        Interface.UiBuilder.OpenConfigUi -= window.Toggle;
        Commands.RemoveHandler("/aethervoice");
        windows.RemoveAllWindows();
        window.Dispose();
    }
}

internal sealed class MainWindow : Window, IDisposable
{
    private static readonly string[] LanguageNames = ["English", "Japanese", "French", "German", "Spanish"];
    private static readonly string[] LanguageCodes = ["en", "ja", "fr", "de", "es"];
    private readonly Configuration config;
    private readonly List<ChatRecord> records = [];
    private readonly TranslationService translator = new();
    private readonly AiService ai = new();
    private readonly CancellationTokenSource cancellation = new();
    private SpeechSynthesizer? speech;
    private Task<string>? pendingTranslation;
    private Task<string>? pendingSpeech;
    private CancellationTokenSource? speechCancellation;
    private ChatRecord? translating;
    private string apiKey = string.Empty;
    private string aiApiKey = string.Empty;
    private string status = string.Empty;
    private string speechStatus = string.Empty;

    public MainWindow(Configuration config) : base("AetherVoice###AetherVoice")
    {
        this.config = config;
        Size = new Vector2(640, 570);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public void Receive(XivChatType type, string sender, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || !Captures(type))
            return;
        var record = new ChatRecord(sender, text);
        records.Insert(0, record);
        if (records.Count > 50)
            records.RemoveAt(records.Count - 1);
        if (config.AutoSpeak)
            Speak(text);
        if (config.AutoTranslate)
            StartTranslation(record);
    }

    private bool Captures(XivChatType type) => type switch
    {
        XivChatType.Party or XivChatType.CrossParty => config.CaptureParty,
        XivChatType.Say => config.CaptureSay,
        XivChatType.TellIncoming => config.CaptureTell,
        _ => false,
    };

    public override void Draw()
    {
        ImGui.TextWrapped("Chat capture and speech are off by default. Messages are kept only in memory.");
        Checkbox("Capture party and cross-world party", config.CaptureParty, v => config.CaptureParty = v);
        Checkbox("Capture say", config.CaptureSay, v => config.CaptureSay = v);
        Checkbox("Capture incoming tells", config.CaptureTell, v => config.CaptureTell = v);
        Checkbox("Speak captured messages", config.AutoSpeak, v => config.AutoSpeak = v);
        Checkbox("Expand common gaming abbreviations for English speech", config.ExpandGamingTerms, v => config.ExpandGamingTerms = v);
        var speechLanguage = Array.IndexOf(LanguageCodes, config.SpeechLanguage);
        if (ImGui.Combo("Speech language", ref speechLanguage, LanguageNames, LanguageNames.Length))
        {
            config.SpeechLanguage = LanguageCodes[speechLanguage];
            config.Save();
        }
        ImGui.TextWrapped("Speech uses installed Windows voices. Install a matching voice in Windows if needed.");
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
        ImGui.TextWrapped("Translation sends message text to the configured endpoint. Local endpoints stay on this computer; remote services may store text or charge fees.");
        Checkbox("Automatically translate captured messages", config.AutoTranslate, v => config.AutoTranslate = v);
        var target = Array.IndexOf(LanguageCodes, config.TargetLanguage);
        if (ImGui.Combo("Translate to", ref target, LanguageNames, LanguageNames.Length))
        {
            config.TargetLanguage = LanguageCodes[target];
            config.Save();
        }
        if (ImGui.Button("Clear recent messages"))
            records.Clear();
        ImGui.SameLine();
        if (ImGui.Button("Stop speech"))
        {
            speechCancellation?.Cancel();
            speech?.SpeakAsyncCancelAll();
            speechStatus = "Speech stopped.";
        }
        if (!string.IsNullOrEmpty(status))
            ImGui.TextWrapped(status);
        if (!string.IsNullOrEmpty(speechStatus))
            ImGui.TextWrapped(speechStatus);
        ImGui.Separator();
        if (ImGui.BeginChild("messages", Vector2.Zero, true))
        {
            foreach (var record in records)
            {
                ImGui.PushID(record.Id.ToString());
                ImGui.TextWrapped($"{record.Sender}: {record.Text}");
                if (!string.IsNullOrEmpty(record.Translation))
                    ImGui.TextWrapped($"Translation: {record.Translation}");
                if (ImGui.Button("Speak"))
                    Speak(record.Text);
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

    private void Speak(string text)
    {
        if (!config.UseAiSpeechPreparation)
        {
            PlaySpeech(text);
            return;
        }
        if (pendingSpeech != null)
        {
            speechStatus = "AI speech preparation is busy; this message was not queued.";
            return;
        }
        speechCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token);
        pendingSpeech = ai.PrepareSpeechAsync(config.AiEndpoint, config.AllowRemoteAi, config.AiModel,
            aiApiKey, text, speechCancellation.Token);
        speechStatus = "Preparing speech with AI...";
    }

    private void PlaySpeech(string text)
    {
        try
        {
            speech ??= new SpeechSynthesizer();
            var voice = speech.GetInstalledVoices()
                .FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == config.SpeechLanguage);
            if (voice == null)
            {
                speechStatus = $"No installed Windows voice for '{config.SpeechLanguage}'.";
                return;
            }
            speech.SpeakAsyncCancelAll();
            speech.SelectVoice(voice.VoiceInfo.Name);
            speech.SpeakAsync(config.ExpandGamingTerms && config.SpeechLanguage == "en"
                ? GamingLexicon.ForSpeech(text) : text);
            speechStatus = string.Empty;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or
                                   PlatformNotSupportedException or System.Runtime.InteropServices.COMException)
        {
            Plugin.Log.Error(ex, "Unable to speak a message");
            speechStatus = $"Speech failed: {ex.Message}";
        }
    }

    private void StartTranslation(ChatRecord record)
    {
        if (pendingTranslation != null)
        {
            status = "A translation is already in progress; this message was not queued.";
            return;
        }
        translating = record;
        var target = Array.IndexOf(LanguageCodes, config.TargetLanguage);
        if (target < 0)
        {
            translating = null;
            status = "Choose a valid translation language.";
            return;
        }
        pendingTranslation = config.UseAiTranslation
            ? ai.TranslateAsync(config.AiEndpoint, config.AllowRemoteAi, config.AiModel, aiApiKey,
                record.Text, LanguageNames[target], cancellation.Token)
            : translator.TranslateAsync(config.TranslationEndpoint, config.AllowRemoteTranslation,
                record.Text, config.TargetLanguage, apiKey, cancellation.Token);
        status = "Translating...";
    }

    public void UpdateRequests()
    {
        CompleteTranslation();
        CompleteSpeech();
    }

    private void CompleteTranslation()
    {
        if (pendingTranslation == null || !pendingTranslation.IsCompleted)
            return;
        try
        {
            var result = pendingTranslation.GetAwaiter().GetResult();
            if (translating != null)
                translating.Translation = result;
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
                PlaySpeech(result);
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
            speechCancellation?.Dispose();
            speechCancellation = null;
        }
    }

    public void Dispose()
    {
        cancellation.Cancel();
        speechCancellation?.Cancel();
        speech?.SpeakAsyncCancelAll();
        speech?.Dispose();
        translator.Dispose();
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
    }
}
