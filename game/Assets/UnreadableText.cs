using System;
using System.Collections.Generic;
using System.Text;

namespace TheLastGate.Assets;

public readonly record struct TextRun(string Text, bool Unreadable);

public static class UnreadableText
{
    // Stray draws its upper and lower case letters alike, so these are all of its distinct glyphs.
    public const string StrayLetters = "123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private const uint FnvOffset = 2166136261;
    private const uint FnvPrime = 16777619;

    public static IReadOnlyList<TextRun> Runs(string text, Func<char, bool> canDraw)
    {
        var runs = new List<TextRun>();
        var run = new StringBuilder();
        var runUnreadable = false;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            var unreadable = character >= ' ' && !canDraw(character);
            if (unreadable != runUnreadable && run.Length > 0)
            {
                runs.Add(new TextRun(run.ToString(), runUnreadable));
                run.Clear();
            }

            runUnreadable = unreadable;
            run.Append(unreadable ? Letter(text, index) : character);
        }

        if (run.Length > 0)
        {
            runs.Add(new TextRun(run.ToString(), runUnreadable));
        }

        return runs;
    }

    // Seeded from the word around the character, so a corrupted name looks the same wherever it is shown.
    public static char Letter(string text, int index)
    {
        var start = index;
        while (start > 0 && char.IsLetterOrDigit(text[start - 1]) && char.IsLetterOrDigit(text[index]))
        {
            start--;
        }

        var end = index + 1;
        while (end < text.Length && char.IsLetterOrDigit(text[end]) && char.IsLetterOrDigit(text[index]))
        {
            end++;
        }

        var hash = FnvOffset;
        foreach (var character in text.AsSpan(start, end - start))
        {
            hash = (hash ^ character) * FnvPrime;
        }

        hash = (hash ^ (uint)(index - start)) * FnvPrime;
        return StrayLetters[(int)(hash % StrayLetters.Length)];
    }
}
