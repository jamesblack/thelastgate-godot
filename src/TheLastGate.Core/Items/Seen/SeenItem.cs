using System;
using System.Collections.Generic;

namespace TheLastGate.Items.Seen;

public sealed record SeenStat(string Name, string Kind, int Passive, int Active, int? Required, string RankName);

public sealed record SeenItem(
    string Key,
    string Name,
    bool StatsKnown,
    string Description,
    IReadOnlyList<SeenStat> Stats,
    IReadOnlyList<string> Effects,
    IReadOnlyList<string> OtherLines,
    IReadOnlyList<string> CanBe,
    IReadOnlyList<string> Blessings,
    DateTimeOffset FirstSeen,
    DateTimeOffset LastSeen,
    int? Sprite = null,
    string? Prefix = null,
    string? BaseName = null,
    string? Suffix = null)
{
    public SeenItem WithNameParts()
    {
        var parts = SeenItemNames.Split(Name);
        return this with { Prefix = parts.Prefix, BaseName = parts.BaseName, Suffix = parts.Suffix };
    }
}
