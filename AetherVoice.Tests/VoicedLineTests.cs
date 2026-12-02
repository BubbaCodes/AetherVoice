using AetherVoice;
using Xunit;

public class VoicedLineTests
{
    [Theory]
    [InlineData("cut/ffxiv/sound/vo_abc/vo_x.scd", true)]
    [InlineData("sound/voice/Vo_Line/8200123.scd", true)]
    [InlineData("sound/voice/Vo_Emote/laugh.scd", false)]
    [InlineData("sound/battle/hit.scd", false)]
    [InlineData("music/ex1/bgm.scd", false)]
    public void ClassifiesVoicePaths(string path, bool voiced) =>
        Assert.Equal(voiced, VoiceLinePaths.IsVoiceLine(path));

    [Fact]
    public void TrackerConsumesVoiceLineOnceAndClearsReusedAddress()
    {
        var tracker = new VoiceLineAddressTracker();
        tracker.OnLoaded("sound/voice/Vo_Line/1.scd", 10);
        Assert.True(tracker.OnPlayed(10));
        Assert.False(tracker.OnPlayed(10));
        tracker.OnLoaded("sound/voice/Vo_Line/2.scd", 20);
        tracker.OnLoaded("sound/vfx/boom.scd", 20);
        Assert.False(tracker.OnPlayed(20));
    }

    [Fact]
    public void UnvoicedLineIsReleasedOnlyAfterHold()
    {
        var gate = new VoicedLineGate();
        gate.Hold("hello", 10_000);
        Assert.Null(gate.Release(10_100, out var voiced));
        Assert.False(voiced);
        Assert.Equal("hello", gate.Release(10_000 + VoicedLineGate.HoldMs, out _));
        Assert.Null(gate.Release(20_000, out _));
    }

    [Fact]
    public void VoicePlayingNearTheLineSkipsIt()
    {
        var gate = new VoicedLineGate();
        gate.VoicePlayed(9_500);
        gate.Hold("voiced before text", 10_000);
        Assert.Null(gate.Release(10_100, out var voiced));
        Assert.True(voiced);

        gate.Hold("voiced after text", 20_000);
        gate.VoicePlayed(20_200);
        Assert.Null(gate.Release(20_300, out voiced));
        Assert.True(voiced);
    }

    [Fact]
    public void OldVoiceDoesNotSkipLaterLine()
    {
        var gate = new VoicedLineGate();
        gate.VoicePlayed(1_000);
        gate.Hold("later", 10_000);
        Assert.Equal("later", gate.Release(11_000, out var voiced));
        Assert.False(voiced);
        Assert.False(gate.VoicePlayedSince(11_000));
    }
}
