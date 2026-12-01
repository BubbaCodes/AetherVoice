using Dalamud.Game.Text;

namespace AetherVoice;

internal enum ChatChannel
{
    Say, Shout, Yell, IncomingTell, OutgoingTell, Party, Alliance, FreeCompany,
    Linkshell, CrossWorldLinkshell, NoviceNetwork, PvpTeam,
}

internal static class ChatChannels
{
    public static ChatChannel? FromType(XivChatType type) => type switch
    {
        XivChatType.Say => ChatChannel.Say,
        XivChatType.Shout => ChatChannel.Shout,
        XivChatType.Yell => ChatChannel.Yell,
        XivChatType.TellIncoming => ChatChannel.IncomingTell,
        XivChatType.TellOutgoing => ChatChannel.OutgoingTell,
        XivChatType.Party or XivChatType.CrossParty => ChatChannel.Party,
        XivChatType.Alliance => ChatChannel.Alliance,
        XivChatType.FreeCompany => ChatChannel.FreeCompany,
        XivChatType.Ls1 or XivChatType.Ls2 or XivChatType.Ls3 or XivChatType.Ls4 or
            XivChatType.Ls5 or XivChatType.Ls6 or XivChatType.Ls7 or XivChatType.Ls8 => ChatChannel.Linkshell,
        XivChatType.CrossLinkShell1 or XivChatType.CrossLinkShell2 or XivChatType.CrossLinkShell3 or
            XivChatType.CrossLinkShell4 or XivChatType.CrossLinkShell5 or XivChatType.CrossLinkShell6 or
            XivChatType.CrossLinkShell7 or XivChatType.CrossLinkShell8 => ChatChannel.CrossWorldLinkshell,
        XivChatType.NoviceNetwork => ChatChannel.NoviceNetwork,
        XivChatType.PvPTeam => ChatChannel.PvpTeam,
        _ => null,
    };

    public static bool ShouldSpeak(bool capture, bool autoSpeak, bool channelSpeech) =>
        capture && autoSpeak && channelSpeech;
}
