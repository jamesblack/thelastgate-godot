using TheLastGate.Items;
using TheLastGate.Items.Seen;

namespace TheLastGate.Tests;

public class ItemQueryTests
{
    private const string BraveSword = "Bear's Damascus Dual-Sword of Braveness";
    private const string WizardSword = "Damascus Dual-Sword of Wizardry";
    private const string PlainSword = "Damascus Dual-Sword";
    private const string Cloak = "Cloak of Shadows";

    private static readonly DateTimeOffset Morning = new(2026, 12, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Noon = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Evening = new(2026, 12, 5, 21, 0, 0, TimeSpan.Zero);

    private static readonly ItemFilter Everything = new("", [], false, false);

    [Fact]
    public void SortChoices_StartWithNameAndDatesThenEveryStat()
    {
        Assert.Equal(new[] { "Name", "Last seen", "First seen" }, ItemQuery.SortChoices.Take(3));
        Assert.Equal(ItemStatNames.All, ItemQuery.SortChoices.Skip(3));
    }

    [Fact]
    public void ByName_SortsAffixedItemsWithTheirBaseInTheServersOrder()
    {
        var items = new[] { Item(WizardSword), Item(BraveSword), Item(Cloak), Item(PlainSword) };

        Assert.Equal(
            new[] { Cloak, PlainSword, BraveSword, WizardSword },
            Names(ItemQuery.Run(items, Everything, ItemQuery.ByName, false)));
    }

    [Fact]
    public void ByName_SameSuffix_SortsByPrefixInTheServersOrder()
    {
        var items = new[] { Item("Godly Titanium Sword"), Item("Lion's Titanium Sword"), Item("Titanium Sword") };

        Assert.Equal(
            new[] { "Titanium Sword", "Lion's Titanium Sword", "Godly Titanium Sword" },
            Names(ItemQuery.Run(items, Everything, ItemQuery.ByName, false)));
    }

    [Fact]
    public void Descending_ReversesTheOrder()
    {
        var items = new[] { Item(PlainSword), Item(Cloak) };

        Assert.Equal(new[] { PlainSword, Cloak }, Names(ItemQuery.Run(items, Everything, ItemQuery.ByName, true)));
    }

    [Fact]
    public void ByLastSeen_SortsByTheLatestVersion()
    {
        var items = new[] { Item(Cloak, lastSeen: Evening), Item(PlainSword, lastSeen: Morning) };

        Assert.Equal(new[] { PlainSword, Cloak }, Names(ItemQuery.Run(items, Everything, ItemQuery.ByLastSeen, false)));
    }

    [Fact]
    public void ByFirstSeen_SortsByWhenItWasFirstSeen()
    {
        var items = new[] { Item(Cloak, Noon), Item(PlainSword, Morning) };

        Assert.Equal(
            new[] { PlainSword, Cloak },
            Names(ItemQuery.Run(items, Everything, ItemQuery.ByFirstSeen, false)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ByStat_PutsItemsWithoutTheStatLastEitherWay(bool descending)
    {
        var items = new[]
        {
            Item(Cloak),
            Item(PlainSword, Stat("Weapon Value", 30)),
            Item(WizardSword, Stat("Weapon Value", 40)),
        };

        var names = Names(ItemQuery.Run(items, Everything, "Weapon Value", descending));

        Assert.Equal(Cloak, names[^1]);
        Assert.Equal(descending ? WizardSword : PlainSword, names[0]);
    }

    [Fact]
    public void ByStat_TiesFallBackOnTheName()
    {
        var items = new[]
        {
            Item(WizardSword, Stat("Weapon Value", 30)),
            Item(BraveSword, Stat("Weapon Value", 30)),
            Item(PlainSword, Stat("Weapon Value", 30)),
        };

        Assert.Equal(
            new[] { PlainSword, BraveSword, WizardSword },
            Names(ItemQuery.Run(items, Everything, "Weapon Value", true)));
    }

    [Fact]
    public void Text_MatchesTheNameIgnoringCase()
    {
        var items = new[] { Item(Cloak), Item(PlainSword) };

        Assert.Equal(new[] { Cloak }, Names(Run(items, Everything with { Text = "  cloak " })));
    }

    [Fact]
    public void Text_DoesNotMatchTheDescription()
    {
        var items = new[] { Item(Cloak, description: "A cloak cut from a sword sheath.") };

        Assert.Empty(Run(items, Everything with { Text = "sword" }));
    }

    [Fact]
    public void Enchantable_KeepsOnlyItemsThatCanBeEnchanted()
    {
        var items = new[] { Item(Cloak, canBe: ["CanEnchant"]), Item(PlainSword, canBe: ["CanSoulstone"]) };

        Assert.Equal(new[] { Cloak }, Names(Run(items, Everything with { Enchantable = true })));
    }

    [Fact]
    public void Soulstoneable_KeepsOnlyItemsThatCanBeSoulstoned()
    {
        var items = new[] { Item(Cloak, canBe: ["CanEnchant"]), Item(PlainSword, canBe: ["CanSoulstone"]) };

        Assert.Equal(new[] { PlainSword }, Names(Run(items, Everything with { Soulstoneable = true })));
    }

    [Theory]
    [InlineData(null, null, new[] { PlainSword, WizardSword })]
    [InlineData(35, null, new[] { WizardSword })]
    [InlineData(null, 35, new[] { PlainSword })]
    [InlineData(30, 40, new[] { PlainSword, WizardSword })]
    [InlineData(31, 39, new string[0])]
    public void AStatFilter_KeepsItemsWithTheStatInRange(int? least, int? most, string[] expected)
    {
        var items = new[]
        {
            Item(Cloak),
            Item(PlainSword, Stat("Weapon Value", 30)),
            Item(WizardSword, Stat("Weapon Value", 40)),
        };

        var filter = Everything with { Stats = [new StatFilter("Weapon Value", least, most)] };

        Assert.Equal(expected, Names(Run(items, filter)));
    }

    [Fact]
    public void EveryStatFilter_MustMatch()
    {
        var items = new[]
        {
            Item(PlainSword, Stat("Weapon Value", 30), Stat("Strength", 2)),
            Item(WizardSword, Stat("Weapon Value", 40)),
        };

        var filter = Everything with
        {
            Stats = [new StatFilter("Weapon Value", 20, null), new StatFilter("Strength", 1, null)],
        };

        Assert.Equal(new[] { PlainSword }, Names(Run(items, filter)));
    }

    [Fact]
    public void Versions_AreOneRowWithTheLatestFirst()
    {
        var items = new[]
        {
            Item(PlainSword, lastSeen: Morning, stats: [Stat("Weapon Value", 37)]),
            Item(PlainSword, lastSeen: Evening, stats: [Stat("Weapon Value", 39)]),
        };

        var row = Assert.Single(Run(items, Everything));

        Assert.Equal(2, row.Versions.Count);
        Assert.Equal(Evening, row.Item.LastSeen);
    }

    [Fact]
    public void Versions_PutAPlaceholderAfterTheVersionsWithStats()
    {
        var items = new[]
        {
            Item(PlainSword, lastSeen: Morning, stats: [Stat("Weapon Value", 37)]),
            Item(PlainSword, lastSeen: Evening) with { StatsKnown = false, Stats = [] },
        };

        var row = Assert.Single(Run(items, Everything));

        Assert.True(row.Item.StatsKnown);
    }

    [Fact]
    public void Filters_LookAtTheLatestVersion()
    {
        var items = new[]
        {
            Item(PlainSword, lastSeen: Morning, stats: [Stat("Weapon Value", 50)]),
            Item(PlainSword, lastSeen: Evening, stats: [Stat("Weapon Value", 30)]),
        };

        var filter = Everything with { Stats = [new StatFilter("Weapon Value", 40, null)] };

        Assert.Empty(Run(items, filter));
    }

    [Fact]
    public void ChangedStats_NamesStatsThatDifferOrAreMissingInAVersion()
    {
        var row = new ItemRow(
        [
            Item(PlainSword, Stat("Weapon Value", 39), Stat("Strength", 2), Stat("Agility", 1)),
            Item(PlainSword, Stat("Weapon Value", 37), Stat("Strength", 2)),
        ]);

        Assert.True(ItemQuery.ChangedStats(row).SetEquals(["Weapon Value", "Agility"]));
    }

    [Fact]
    public void ChangedStats_CountsAChangedActiveValue()
    {
        var row = new ItemRow(
        [
            Item(PlainSword, Stat("Braveness", 4, 4)),
            Item(PlainSword, Stat("Braveness", 4)),
        ]);

        Assert.Equal(new[] { "Braveness" }, ItemQuery.ChangedStats(row));
    }

    [Fact]
    public void ChangedStats_LeavesOutPlaceholders()
    {
        var row = new ItemRow(
        [
            Item(PlainSword, Stat("Weapon Value", 39)),
            Item(PlainSword) with { StatsKnown = false, Stats = [] },
        ]);

        Assert.Empty(ItemQuery.ChangedStats(row));
    }

    [Fact]
    public void StatValue_IsThePassiveValueOrNothing()
    {
        var sword = Item(PlainSword, Stat("Weapon Value", 30, 12));

        Assert.Equal(30, ItemQuery.StatValue(sword, "Weapon Value"));
        Assert.Null(ItemQuery.StatValue(sword, "Strength"));
    }

    [Fact]
    public void CanBe_ReadsTheServersModifications()
    {
        var sword = Item(PlainSword, canBe: ["CanWhetstone", "CanSoulstone"]);

        Assert.True(ItemQuery.CanBe(sword, ItemModsPossible.CanSoulstone));
        Assert.False(ItemQuery.CanBe(sword, ItemModsPossible.CanEnchant));
    }

    private static IReadOnlyList<ItemRow> Run(IReadOnlyList<SeenItem> items, ItemFilter filter) =>
        ItemQuery.Run(items, filter, ItemQuery.ByName, false);

    private static List<string> Names(IEnumerable<ItemRow> rows) => rows.Select(row => row.Item.Name).ToList();

    private static SeenStat Stat(string name, int passive, int active = 0) =>
        new(name, "Plain", passive, active, null, "");

    private static SeenItem Item(string name, params SeenStat[] statRows) => Item(name, stats: statRows);

    private static SeenItem Item(
        string name,
        DateTimeOffset? firstSeen = null,
        DateTimeOffset? lastSeen = null,
        string description = "",
        string[]? canBe = null,
        SeenStat[]? stats = null) =>
        new SeenItem(
            name,
            name,
            true,
            description,
            stats ?? [],
            [],
            [],
            canBe ?? [],
            [],
            firstSeen ?? Morning,
            lastSeen ?? Noon).WithNameParts();
}
