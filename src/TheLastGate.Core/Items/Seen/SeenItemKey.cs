using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace TheLastGate.Items.Seen;

// The remote server rebuilds this key, so the canonical text uses control characters that game text never contains
// rather than JSON, whose escaping differs between encoders.
public static class SeenItemKey
{
    private const char FieldSeparator = '\u001d';
    private const char ItemSeparator = '\u001e';
    private const char ValueSeparator = '\u001f';

    public static string For(SeenItem item) => Sha256(item.StatsKnown ? Canonical(item) : item.Name);

    private static string Canonical(SeenItem item) =>
        string.Join(
            FieldSeparator,
            item.Name,
            item.Description,
            List(item.Stats.Select(Canonical)),
            List(item.Effects),
            List(item.OtherLines),
            List(item.CanBe));

    private static string Canonical(SeenStat stat) =>
        string.Join(
            ValueSeparator,
            stat.Name,
            stat.Kind,
            Number(stat.Passive),
            Number(stat.Active),
            stat.Required is { } required ? Number(required) : "",
            stat.RankName);

    private static string List(IEnumerable<string> items) => string.Join(ItemSeparator, items);

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Sha256(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
