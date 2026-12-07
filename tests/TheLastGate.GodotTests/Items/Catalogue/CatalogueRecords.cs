using System.Text.Json;
using TheLastGate.Items.Seen;

namespace TheLastGate.GodotTests.Items.Catalogue;

public static class CatalogueRecords
{
    public static readonly DateTimeOffset Seen = new(2026, 12, 6, 17, 18, 42, TimeSpan.Zero);
    public static readonly DateTimeOffset Now = Seen.AddHours(1);

    public static readonly SeenItem PickAxe = Keyed(
        new SeenItem(
            "",
            "Pick-Axe",
            true,
            "A pick.",
            [new SeenStat("Weapon Value", "Plain", 5, 5, null, "")],
            [],
            [],
            ["CanWhetstone", "CanEnchant"],
            [],
            Seen,
            Seen,
            1234));

    public static readonly SeenItem Ramsay = Keyed(
        new SeenItem("", "The Ramsay", false, "", [], [], [], [], ["Osiris"], Seen, Seen));

    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static SeenItem Keyed(SeenItem item) => item with { Key = SeenItemKey.For(item) };

    public static string RowsJson(params SeenItem[] versions) =>
        JsonSerializer.Serialize(
            new
            {
                rows = versions
                    .GroupBy(version => version.Name)
                    .Select(group => new { name = group.Key, moreVersions = false, versions = group.ToList() }),
                page = 1,
                pageSize = 200,
                total = versions.Select(version => version.Name).Distinct().Count(),
            },
            Options);

    public sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
