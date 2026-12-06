using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TheLastGate.State;

namespace TheLastGate.Items.Seen;

public sealed partial class SeenItemLog
{
    private const string Osiris = "Osiris";
    private const string OsirisBlessing = "It has been blessed by the god Osiris.";

    // The server renames a weapon a god blesses, but only adds Osiris's blessing to the description.
    private static readonly string[] RenamingGods = ["Skua", "Kwai", "Gorn", "Purple One"];

    private readonly Dictionary<string, SeenItem> byKey = [];

    public SeenItemLog()
    {
    }

    public SeenItemLog(IEnumerable<SeenItem> items)
    {
        foreach (var item in items)
        {
            byKey[item.Key] = item.BaseName == null ? item.WithNameParts() : item;
        }
    }

    public IReadOnlyList<SeenItem> Items => byKey.Values.OrderBy(item => item.Key, StringComparer.Ordinal).ToList();

    public bool Changed { get; private set; }

    public bool Record(ItemDetails details, IReadOnlyList<LogLine> lines, int sprite, DateTimeOffset now)
    {
        if (details.Stats.Count == 0 || details.SoulstoneTable || details.ModsApplied != ItemModsApplied.None)
        {
            return false;
        }

        var description = OwnerName().Replace(TextAt(lines, details.DescriptionLine), "");
        if (Blessing(details.Name, description) is var (name, god))
        {
            Bless(name, god, now);
        }
        else
        {
            AddPlain(Plain(details, lines, description, sprite, now), now);
        }

        Changed = true;
        return true;
    }

    public void ClearChanged() => Changed = false;

    private static (string Name, string God)? Blessing(string name, string description)
    {
        foreach (var god in RenamingGods)
        {
            var prefix = god + "'s ";
            if (name.Length > prefix.Length && name.StartsWith(prefix, StringComparison.Ordinal))
            {
                return (name[prefix.Length..], god);
            }
        }

        return description.EndsWith(OsirisBlessing, StringComparison.Ordinal) ? (name, Osiris) : null;
    }

    // A blessed copy says nothing about which version of the item is the latest, so only a placeholder's last seen
    // moves with it.
    private void Bless(string name, string god, DateTimeOffset now)
    {
        var named = Named(name);
        if (named.Count == 0)
        {
            Add(Placeholder(name, god, now));
            return;
        }

        foreach (var item in named)
        {
            Add(
                item with
                {
                    Blessings = Joined(item.Blessings, [god]),
                    LastSeen = item.StatsKnown ? item.LastSeen : now,
                });
        }
    }

    private void AddPlain(SeenItem item, DateTimeOffset now)
    {
        if (byKey.TryGetValue(item.Key, out var existing))
        {
            Add(existing with { LastSeen = now, Sprite = item.Sprite });
            return;
        }

        var named = Named(item.Name);
        var firstSeen = now;
        foreach (var placeholder in named.Where(other => !other.StatsKnown))
        {
            byKey.Remove(placeholder.Key);
            firstSeen = placeholder.FirstSeen < firstSeen ? placeholder.FirstSeen : firstSeen;
        }

        Add(item with { Blessings = Joined([], named.SelectMany(other => other.Blessings)), FirstSeen = firstSeen });
    }

    private void Add(SeenItem item) => byKey[item.Key] = item;

    private List<SeenItem> Named(string name) => byKey.Values.Where(item => item.Name == name).ToList();

    private static SeenItem Plain(
        ItemDetails details,
        IReadOnlyList<LogLine> lines,
        string description,
        int sprite,
        DateTimeOffset now)
    {
        var item = new SeenItem(
            "",
            details.Name,
            true,
            description,
            details.Stats
                .Select(stat => new SeenStat(
                    stat.Name,
                    stat.Kind.ToString(),
                    stat.Passive,
                    stat.Active,
                    stat.Required,
                    stat.RankName))
                .ToList(),
            Texts(lines, details.EffectLines),
            Texts(lines, details.OtherLines).Where(text => !SeasonLine().IsMatch(text)).ToList(),
            CanBe(details.ModsPossible),
            [],
            now,
            now,
            sprite);
        return item.WithNameParts() with { Key = SeenItemKey.For(item) };
    }

    private static SeenItem Placeholder(string name, string god, DateTimeOffset now)
    {
        var item = new SeenItem("", name, false, "", [], [], [], [], [god], now, now);
        return item.WithNameParts() with { Key = SeenItemKey.For(item) };
    }

    private static List<string> CanBe(ItemModsPossible possible) =>
        Enum.GetValues<ItemModsPossible>()
            .Where(mod => mod != ItemModsPossible.None && possible.HasFlag(mod))
            .Select(mod => mod.ToString())
            .ToList();

    private static List<string> Joined(IEnumerable<string> blessings, IEnumerable<string> more) =>
        blessings.Concat(more).Distinct().Order(StringComparer.Ordinal).ToList();

    private static List<string> Texts(IReadOnlyList<LogLine> lines, IEnumerable<int> indexes) =>
        indexes.Where(index => IsLine(lines, index)).Select(index => lines[index].Text).ToList();

    private static string TextAt(IReadOnlyList<LogLine> lines, int? index) =>
        index is { } line && IsLine(lines, line) ? lines[line].Text : "";

    private static bool IsLine(IReadOnlyList<LogLine> lines, int index) => index >= 0 && index < lines.Count;

    // The server writes the owner's name into the description of engraved items and the Seyan'du sword. Records
    // never carry who saw an item, and each owner's copy is the same item.
    [GeneratedRegex(
        """ (Engraved in it are the letters "[^"]*"|It bears the name [^.]*)\.""",
        RegexOptions.CultureInvariant)]
    private static partial Regex OwnerName();

    // The server prints this only while its season is current, so it can't be part of what the item is.
    [GeneratedRegex(@"^Season \d+ item\.$", RegexOptions.CultureInvariant)]
    private static partial Regex SeasonLine();
}
