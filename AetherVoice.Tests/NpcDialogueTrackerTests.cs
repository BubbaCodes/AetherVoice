using Xunit;

namespace AetherVoice;

public sealed class NpcDialogueTrackerTests
{
    [Fact]
    public void ReadsChangedLinesOnceAndResetsBetweenWindows()
    {
        var tracker = new NpcDialogueTracker();
        Assert.True(tracker.TryRead("NPC", " Hello ", out var line));
        Assert.Equal("Hello", line);
        Assert.False(tracker.TryRead("NPC", "Hello", out _));
        Assert.True(tracker.TryRead("NPC", "Another line", out _));
        Assert.True(tracker.TryRead("Other NPC", "Another line", out _));
        tracker.Reset();
        Assert.True(tracker.TryRead("Other NPC", "Another line", out _));
    }

    [Fact]
    public void EmptyDialogueIsNotSpokenAndClearsPreviousLine()
    {
        var tracker = new NpcDialogueTracker();
        Assert.True(tracker.TryRead("", "Hello", out _));
        Assert.False(tracker.TryRead("", "  ", out _));
        Assert.True(tracker.TryRead("", "Hello", out _));
    }

    [Fact]
    public void KeepsOnlyTheLatestWaitingLineAndClearsItOnClose()
    {
        var tracker = new NpcDialogueTracker();
        tracker.Queue("First");
        tracker.Queue("Second");
        Assert.Equal("Second", tracker.TakeQueued());
        Assert.Null(tracker.TakeQueued());
        tracker.Queue("Third");
        tracker.Reset();
        Assert.Null(tracker.TakeQueued());
    }
}
