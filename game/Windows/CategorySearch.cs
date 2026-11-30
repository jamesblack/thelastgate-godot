using System;
using System.Collections.Generic;

namespace TheLastGate.Windows;

public readonly record struct CategorySearchResult(
    IReadOnlyList<CategoryRow> Rows,
    IReadOnlySet<CategoryDrag> Matches,
    IReadOnlySet<int> Open);

public static class CategorySearch
{
    public static bool Matches(string text, string search)
    {
        var wanted = search.Trim();
        return wanted.Length > 0 && text.Contains(wanted, StringComparison.OrdinalIgnoreCase);
    }

    public static CategorySearchResult Filter(
        IReadOnlyList<CategoryRow> allRows,
        Func<CategoryRow, string> textOf,
        string search,
        IReadOnlyDictionary<int, bool> toggled)
    {
        var matching = new bool[allRows.Count];
        for (var index = 0; index < allRows.Count; index++)
        {
            matching[index] = Matches(textOf(allRows[index]), search);
        }

        var leadsToMatch = FoldersAboveMatches(allRows, matching);
        var shownRows = new List<CategoryRow>();
        var matches = new HashSet<CategoryDrag>();
        var open = new HashSet<int>();
        var above = new Stack<ShownFolder>();
        for (var index = 0; index < allRows.Count; index++)
        {
            var row = allRows[index];
            while (above.Count > 0 && above.Peek().Depth >= row.Depth)
            {
                above.Pop();
            }

            var parent = above.Count > 0 ? above.Peek() : new ShownFolder(-1, true, true, false);
            var shown = parent.Shown && parent.Open && (parent.ShowsAll || matching[index] || leadsToMatch[index]);
            if (shown)
            {
                shownRows.Add(row);
                if (matching[index])
                {
                    matches.Add(new CategoryDrag(row.Id, row.IsCategory));
                }
            }

            if (!row.IsCategory)
            {
                continue;
            }

            var isOpen = toggled.TryGetValue(row.Id, out var chosen) ? chosen : leadsToMatch[index];
            if (shown && isOpen)
            {
                open.Add(row.Id);
            }

            above.Push(new ShownFolder(row.Depth, shown, isOpen, parent.ShowsAll || matching[index]));
        }

        return new CategorySearchResult(shownRows, matches, open);
    }

    private static bool[] FoldersAboveMatches(IReadOnlyList<CategoryRow> allRows, bool[] matching)
    {
        var leads = new bool[allRows.Count];
        var above = new Stack<int>();
        for (var index = 0; index < allRows.Count; index++)
        {
            while (above.Count > 0 && allRows[above.Peek()].Depth >= allRows[index].Depth)
            {
                above.Pop();
            }

            if (matching[index])
            {
                foreach (var folder in above)
                {
                    leads[folder] = true;
                }
            }

            if (allRows[index].IsCategory)
            {
                above.Push(index);
            }
        }

        return leads;
    }

    private readonly record struct ShownFolder(int Depth, bool Shown, bool Open, bool ShowsAll);
}
