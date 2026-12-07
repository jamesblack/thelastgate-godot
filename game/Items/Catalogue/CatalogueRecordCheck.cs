using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TheLastGate.Items.Seen;

namespace TheLastGate.Items.Catalogue;

// The same rules the catalogue service applies to uploads (thelastgate-player-api's RecordValidator), so a record
// that reaches the Items page from the service is one the service would have accepted.
public static class CatalogueRecordCheck
{
    public const int SpriteLimit = 133072;
    private const int KeyLength = 64;
    private const int MostTextLength = 500;
    private const int MostLines = 64;
    private const int MostCanBe = 6;
    private const int MostBlessings = 5;
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);
    private static readonly DateTimeOffset Earliest = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly string[] Kinds = ["Plain", "Percent", "Soulstone", "Regen", "Duration", "Single", "Rank"];

    private static readonly string[] CanBeValues =
        ["CanWhetstone", "CanSoulstone", "CannotSoulstone", "CanEnchant", "CannotEnchant", "CanOsiris"];

    private static readonly string[] BlessingValues = ["Gorn", "Kwai", "Osiris", "Purple One", "Skua"];

    public static SeenItem? Checked(SeenItem? item, DateTimeOffset now) =>
        item != null && SeenItems.IsWhole(item) && IsSafe(item, now) ? item.WithNameParts() : null;

    private static bool IsSafe(SeenItem item, DateTimeOffset now) =>
        IsKey(item.Key)
        && Texts(item).All(IsPlainText)
        && HasSizesInBounds(item)
        && item.Stats.All(stat => Kinds.Contains(stat.Kind, StringComparer.Ordinal))
        && IsInOrder(item.CanBe, CanBeValues)
        && IsInOrder(item.Blessings, BlessingValues)
        && HasItsShape(item)
        && item.FirstSeen <= item.LastSeen
        && item.FirstSeen >= Earliest
        && item.LastSeen <= now + ClockSkew
        && item.Sprite is null or >= 0 and < SpriteLimit
        && item.Key == SeenItemKey.For(item);

    private static bool IsKey(string key) =>
        key.Length == KeyLength && key.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    private static IEnumerable<string> Texts(SeenItem item) =>
        new[] { item.Name, item.Description }
            .Concat(item.Stats.SelectMany(stat => new[] { stat.Name, stat.Kind, stat.RankName }))
            .Concat(item.Effects)
            .Concat(item.OtherLines)
            .Concat(item.CanBe)
            .Concat(item.Blessings);

    private static bool IsPlainText(string text)
    {
        var remaining = text.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out var rune, out var consumed) != OperationStatus.Done
                || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control
                    or UnicodeCategory.Format
                    or UnicodeCategory.PrivateUse
                    or UnicodeCategory.Surrogate
                    or UnicodeCategory.OtherNotAssigned)
            {
                return false;
            }

            remaining = remaining[consumed..];
        }

        return true;
    }

    private static bool HasSizesInBounds(SeenItem item) =>
        item.Name.Length is >= 1 and <= SeenItemNames.ServerNameLength
        && Texts(item).Skip(1).All(text => text.Length <= MostTextLength)
        && item.Stats.Count <= MostLines
        && item.Effects.Count <= MostLines
        && item.OtherLines.Count <= MostLines
        && item.CanBe.Count <= MostCanBe
        && item.Blessings.Count <= MostBlessings;

    private static bool IsInOrder(IReadOnlyList<string> values, string[] allowed)
    {
        var places = values.Select(value => Array.IndexOf(allowed, value)).ToList();
        return places.All(place => place >= 0) && places.Zip(places.Skip(1)).All(pair => pair.First < pair.Second);
    }

    private static bool HasItsShape(SeenItem item) =>
        item.StatsKnown
            ? item.Stats.Count > 0
            : item is { Description.Length: 0, Stats.Count: 0, Effects.Count: 0, OtherLines.Count: 0, CanBe.Count: 0 }
            && item.Blessings.Count > 0;
}
