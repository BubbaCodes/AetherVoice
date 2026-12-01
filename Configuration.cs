using System;
using Dalamud.Configuration;

namespace AetherVoice;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public bool CaptureParty { get; set; }
    public bool CaptureSay { get; set; }
    public bool CaptureTell { get; set; }
    public bool AutoSpeak { get; set; }
    public bool AutoTranslate { get; set; }
    public bool AllowRemoteTranslation { get; set; }
    public string TranslationEndpoint { get; set; } = "http://127.0.0.1:5000/translate";
    public string TargetLanguage { get; set; } = "en";
    public string SpeechLanguage { get; set; } = "en";
    public bool ExpandGamingTerms { get; set; } = true;
    public bool UseAiTranslation { get; set; }
    public bool UseAiSpeechPreparation { get; set; }
    public bool AllowRemoteAi { get; set; }
    public string AiEndpoint { get; set; } = "http://127.0.0.1:1234/v1/chat/completions";
    public string AiModel { get; set; } = string.Empty;
    public void Save() => Plugin.Interface.SavePluginConfig(this);
}
