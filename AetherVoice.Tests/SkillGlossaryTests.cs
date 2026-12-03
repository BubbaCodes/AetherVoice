using System;
using System.Linq;
using Xunit;

namespace AetherVoice;

public sealed class SkillGlossaryTests
{
    [Fact]
    public void FindsCombatCraftingAndGatheringActionsWithoutMatchingPartsOfWords()
    {
        var glossary = new SkillGlossary(["Midare Setsugekka", "Basic Synthesis", "Triangulate", "Cure"]);
        var context = glossary.ContextFor("MIDARE SETSUGEKKA, Basic Synthesis and Triangulate are ready. Cureless.");
        Assert.Contains("Midare Setsugekka", context);
        Assert.Contains("Basic Synthesis", context);
        Assert.Contains("Triangulate", context);
        Assert.DoesNotContain("Cure", context);
    }

    [Fact]
    public void ReturnsOnlyMatchedUniqueNamesAndLimitsContext()
    {
        var names = Enumerable.Range(0, 25).Select(n => $"Skill{n:00}").ToArray();
        var glossary = new SkillGlossary(names.Concat(["skill00", "", "ab"]));
        var context = glossary.ContextFor(string.Join(" ", names));
        Assert.Equal(20, names.Count(name => context.Contains(name, StringComparison.Ordinal)));
        Assert.Equal(string.Empty, glossary.ContextFor("unrelated"));
    }
}
