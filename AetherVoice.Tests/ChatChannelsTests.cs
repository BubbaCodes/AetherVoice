using Dalamud.Game.Text;
using Xunit;

namespace AetherVoice;

public sealed class ChatChannelsTests
{
    [Theory]
    [InlineData(XivChatType.Say, "Say")]
    [InlineData(XivChatType.CrossParty, "Party")]
    [InlineData(XivChatType.TellIncoming, "IncomingTell")]
    [InlineData(XivChatType.TellOutgoing, "OutgoingTell")]
    [InlineData(XivChatType.Ls8, "Linkshell")]
    [InlineData(XivChatType.CrossLinkShell8, "CrossWorldLinkshell")]
    [InlineData(XivChatType.FreeCompany, "FreeCompany")]
    public void MapsChatTypesToTheirSettings(XivChatType type, string expected) =>
        Assert.Equal(expected, ChatChannels.FromType(type)?.ToString());

    [Theory]
    [InlineData(XivChatType.NPCDialogue)]
    [InlineData(XivChatType.NPCDialogueAnnouncements)]
    [InlineData(XivChatType.SystemMessage)]
    public void DoesNotTreatNpcOrSystemMessagesAsPlayerChat(XivChatType type) =>
        Assert.Null(ChatChannels.FromType(type));

    [Fact]
    public void SpeechRequiresCaptureMasterAndChannelPermission()
    {
        Assert.True(ChatChannels.ShouldSpeak(true, true, true));
        Assert.False(ChatChannels.ShouldSpeak(true, true, false));
        Assert.False(ChatChannels.ShouldSpeak(true, false, true));
        Assert.False(ChatChannels.ShouldSpeak(false, true, true));
    }
}
