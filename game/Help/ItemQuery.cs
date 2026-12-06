using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.Items;
using TheLastGate.Items.Seen;

namespace TheLastGate.Help;

public sealed record StatFilter(string Stat, int? Least, int? Most);

public sealed record ItemFilter(string Text, IReadOnlyList<StatFilter> Stats, bool Enchantable, bool Soulstoneable);

public sealed record ItemRow(IReadOnlyList<SeenItem> Versions)
{
    public SeenItem Item => Versions[0];
}

public static class ItemQuery
{
    public const string ByName = "Name";
    public const string ByLastSeen = "Last seen";
    public const string ByFirstSeen = "First seen";

    public static IReadOnlyList<string> SortChoices { get; } =
        [ByName, ByLastSeen, ByFirstSeen, .. ItemStatNames.All];

    public static int? StatValue(SeenItem item, string stat) =>
        item.Stats.FirstOrDefault(each => each.Name == stat)?.Passive;

    // Stats whose values aren't the same in every version, including stats only some versions have.
    public static IReadOnlySet<string> ChangedStats(ItemRow row)
    {
        var known = row.Versions.Where(version => version.StatsKnown).ToList();
        return known
            .SelectMany(version => version.Stats)
            .GroupBy(stat => stat.Name)
            .Where(group => group.Count() != known.Count
                || group.Select(stat => (stat.Passive, stat.Active, stat.RankName)).Distinct().Count() > 1)
            .Select(group => group.Key)
            .ToHashSet();
    }

    public static bool CanBe(SeenItem item, ItemModsPossible mod) => item.CanBe.Contains(mod.ToString());

    // Each name shows its latest version with stats, as the player will see it in game.
    public static IReadOnlyList<ItemRow> Run(
        IReadOnlyList<SeenItem> items,
        ItemFilter filter,
        string sortBy,
        bool descending)
    {
        var rows = items
            .GroupBy(item => item.Name)
            .Select(group =>
            {
                var versions = group.OrderByDescending(item => item.StatsKnown)
                    .ThenByDescending(item => item.LastSeen)
                    .ToList();
                return new ItemRow(versions);
            })
            .Where(row => Matches(row.Item, filter))
            .ToList();
        return Sorted(rows, sortBy, descending);
    }

    private static bool Matches(SeenItem item, ItemFilter filter)
    {
        var text = filter.Text.Trim();
        return (text.Length == 0 || item.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
            && (!filter.Enchantable || CanBe(item, ItemModsPossible.CanEnchant))
            && (!filter.Soulstoneable || CanBe(item, ItemModsPossible.CanSoulstone))
            && filter.Stats.All(stat => StatValue(item, stat.Stat) is { } value
                && (stat.Least is not { } least || value >= least)
                && (stat.Most is not { } most || value <= most));
    }

    // Items without the stat sorted on go last, whichever way the list runs, and ties fall back on the name.
    private static IReadOnlyList<ItemRow> Sorted(List<ItemRow> rows, string sortBy, bool descending)
    {
        var sign = descending ? -1 : 1;
        Comparison<ItemRow> comparison = sortBy switch
        {
            ByName => (left, right) => sign * CompareNames(left.Item, right.Item),
            ByLastSeen => (left, right) => sign * left.Item.LastSeen.CompareTo(right.Item.LastSeen),
            ByFirstSeen => (left, right) => sign * left.Item.FirstSeen.CompareTo(right.Item.FirstSeen),
            _ => (left, right) => (StatValue(left.Item, sortBy), StatValue(right.Item, sortBy)) switch
            {
                ({ } first, { } second) when first != second => sign * first.CompareTo(second),
                (not null, null) => -1,
                (null, not null) => 1,
                _ => CompareNames(left.Item, right.Item),
            },
        };
        rows.Sort(comparison);
        return rows;
    }

    // Generated weapons and armor sit with their base item, their suffixes and prefixes in the server's order.
    private static int CompareNames(SeenItem left, SeenItem right)
    {
        var byBase = string.Compare(Base(left), Base(right), StringComparison.OrdinalIgnoreCase);
        if (byBase != 0)
        {
            return byBase;
        }

        var bySuffix = SeenItemNames.SuffixOrder(left.Suffix ?? "")
            .CompareTo(SeenItemNames.SuffixOrder(right.Suffix ?? ""));
        return bySuffix != 0
            ? bySuffix
            : SeenItemNames.PrefixOrder(left.Prefix ?? "").CompareTo(SeenItemNames.PrefixOrder(right.Prefix ?? ""));
    }

    private static string Base(SeenItem item) => item.BaseName ?? item.Name;
}
