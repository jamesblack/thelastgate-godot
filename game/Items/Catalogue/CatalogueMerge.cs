using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.Items.Seen;

namespace TheLastGate.Items.Catalogue;

public sealed record MergedItems(IReadOnlyList<SeenItem> Items, int SharedNames);

public static class CatalogueMerge
{
    // The same rules the seen-items log keeps: a placeholder gives way to any version with stats, and every version
    // of a name carries all of that name's blessings.
    public static MergedItems With(IReadOnlyList<SeenItem> local, IReadOnlyList<CatalogueRow> rows)
    {
        var localKeys = local.Select(item => item.Key).ToHashSet();
        var localNames = local.Select(item => item.Name).ToHashSet();
        var shared = rows
            .SelectMany(row => row.Versions)
            .Where(version => !localKeys.Contains(version.Key))
            .DistinctBy(version => version.Key)
            .ToList();
        var items = local
            .Concat(shared)
            .GroupBy(item => item.Name)
            .SelectMany(Kept)
            .ToList();
        var sharedNames = shared.Select(item => item.Name).Where(name => !localNames.Contains(name)).Distinct().Count();
        return new MergedItems(items, sharedNames);
    }

    private static IEnumerable<SeenItem> Kept(IGrouping<string, SeenItem> named)
    {
        var versions = named.Any(item => item.StatsKnown) ? named.Where(item => item.StatsKnown) : named;
        var blessings = named
            .SelectMany(item => item.Blessings)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
        return versions.Select(item =>
            item.Blessings.SequenceEqual(blessings) ? item : item with { Blessings = blessings });
    }
}
