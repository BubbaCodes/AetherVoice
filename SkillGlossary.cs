using System;
using System.Collections.Generic;
using System.Linq;

namespace AetherVoice;

internal sealed class SkillGlossary
{
    private readonly string[] names;

    public SkillGlossary(IEnumerable<string> names)
    {
        this.names = names.Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Where(name => name.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(name => name.Length)
            .ThenBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public string ContextFor(string text)
    {
        var matches = new List<string>();
        foreach (var name in names)
        {
            if (!ContainsWholeName(text, name))
                continue;
            matches.Add(name);
            if (matches.Count == 20)
                break;
        }
        return matches.Count == 0 ? string.Empty :
            "\nThese are possible FFXIV job, class, crafting, or gathering actions in the message: " +
            string.Join(", ", matches) +
            ". Treat them as action names where context supports it; preserve their meaning and spelling in translation.";
    }

    private static bool ContainsWholeName(string text, string name)
    {
        var start = 0;
        while (start < text.Length)
        {
            var index = text.IndexOf(name, start, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return false;
            var end = index + name.Length;
            if ((index == 0 || !IsWordCharacter(text[index - 1])) &&
                (end == text.Length || !IsWordCharacter(text[end])))
                return true;
            start = index + 1;
        }
        return false;
    }

    private static bool IsWordCharacter(char value) => char.IsLetterOrDigit(value) || value == '_';
}
