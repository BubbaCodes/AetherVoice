using System;
using System.Collections.Generic;
using System.Linq;
using AetherVoice;
using Xunit;

public class RecordPruningTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // Index 0 is newest; value is minutes of age.
    private static List<int> Ages(int count) => Enumerable.Range(0, count).ToList();

    [Fact]
    public void FullListDropsOldestTwentyAndKeepsNewest()
    {
        var list = Ages(RecordPruning.Limit);
        var removed = RecordPruning.Prune(list, m => Now.AddMinutes(-m / 10.0), Now);
        Assert.Equal(20, removed);
        Assert.Equal(30, list.Count);
        Assert.Equal(0, list[0]);
        Assert.Equal(29, list[^1]);
    }

    [Fact]
    public void TooOldOldestEntryDropsOldestTwenty()
    {
        var list = new List<int> { 1, 2, 3, 31 };
        Assert.Equal(4, RecordPruning.Prune(list, m => Now.AddMinutes(-m), Now));
        Assert.Empty(list);
        list = Ages(40).Select(i => i < 30 ? 1 : 40).ToList();
        Assert.Equal(20, RecordPruning.Prune(list, m => Now.AddMinutes(-m), Now));
        Assert.Equal(20, list.Count);
    }

    [Fact]
    public void FreshPartialListIsUntouched()
    {
        var list = new List<int> { 1, 2, 3 };
        Assert.Equal(0, RecordPruning.Prune(list, m => Now.AddMinutes(-m), Now));
        Assert.Equal(3, list.Count);
    }
}
