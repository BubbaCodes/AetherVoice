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
    public bool CaptureOutgoingTell { get; set; }
    public bool CaptureShout { get; set; }
    public bool CaptureYell { get; set; }
    public bool CaptureAlliance { get; set; }
    public bool CaptureFreeCompany { get; set; }
    public bool CaptureLinkshell { get; set; }
    public bool CaptureCrossWorldLinkshell { get; set; }
    public bool CaptureNoviceNetwork { get; set; }
    public bool CapturePvpTeam { get; set; }
    public bool SpeakParty { get; set; } = true;
    public bool SpeakSay { get; set; } = true;
    public bool SpeakTell { get; set; } = true;
    public bool SpeakOutgoingTell { get; set; } = true;
    public bool SpeakShout { get; set; } = true;
    public bool SpeakYell { get; set; } = true;
    public bool SpeakAlliance { get; set; } = true;
    public bool SpeakFreeCompany { get; set; } = true;
    public bool SpeakLinkshell { get; set; } = true;
    public bool SpeakCrossWorldLinkshell { get; set; } = true;
    public bool SpeakNoviceNetwork { get; set; } = true;
    public bool SpeakPvpTeam { get; set; } = true;
    public bool AutoSpeak { get; set; } = true;
    public bool IncludeSenderName { get; set; } = true;
    public bool SpeakNpcDialogue { get; set; }
    public bool SkipVoicedNpcDialogue { get; set; } = true;
    public bool AutoTranslate { get; set; } = true;
    public bool AllowRemoteTranslation { get; set; }
    public string TranslationEndpoint { get; set; } = "http://127.0.0.1:5000/translate";
    public string TargetLanguage { get; set; } = "en";
    public string SpeechLanguage { get; set; } = "en";
    public string SpeechVoiceGender { get; set; } = "Any";
    public string SpeechVoice { get; set; } = string.Empty;
    public string TargetVoiceGender { get; set; } = "Any";
    public string TargetVoice { get; set; } = string.Empty;
    public bool ExpandGamingTerms { get; set; } = true;
    public bool UseAiTranslation { get; set; }
    public bool UseAiSpeechPreparation { get; set; }
    public bool AllowRemoteAi { get; set; }
    public string AiEndpoint { get; set; } = "http://127.0.0.1:1234/v1/chat/completions";
    public string AiModel { get; set; } = string.Empty;
    public void Save() => Plugin.Interface.SavePluginConfig(this);
}
