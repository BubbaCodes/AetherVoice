using System;
using System.Collections.Generic;

namespace AetherVoice;

internal static class RecordPruning
{
    public const int Limit = 50;
    public const int Batch = 20;
    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(30);

    // The list is newest first. When it is full or its oldest entry is too old, drop the oldest batch only.
    public static int Prune<T>(List<T> newestFirst, Func<T, DateTime> received, DateTime now)
    {
        if (newestFirst.Count == 0 ||
            (newestFirst.Count < Limit && now - received(newestFirst[^1]) <= MaxAge))
            return 0;
        var remove = Math.Min(Batch, newestFirst.Count);
        newestFirst.RemoveRange(newestFirst.Count - remove, remove);
        return remove;
    }
}
