using GdUnit4;
using TheLastGate.Help;
using TheLastGate.Items;
using TheLastGate.Items.Seen;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Help;

[TestSuite]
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

    [TestCase]
    public void SortChoices_StartWithNameAndDatesThenEveryStat()
    {
        AssertThat(ItemQuery.SortChoices.Take(3)).ContainsExactly("Name", "Last seen", "First seen");
        AssertThat(ItemQuery.SortChoices.Skip(3)).ContainsExactly(ItemStatNames.All);
    }

    [TestCase]
    public void ByName_SortsAffixedItemsWithTheirBaseInTheServersOrder()
    {
        var items = new[] { Item(WizardSword), Item(BraveSword), Item(Cloak), Item(PlainSword) };

        AssertThat(Names(ItemQuery.Run(items, Everything, ItemQuery.ByName, false)))
            .ContainsExactly(Cloak, PlainSword, BraveSword, WizardSword);
    }

    [TestCase]
    public void ByName_SameSuffix_SortsByPrefixInTheServersOrder()
    {
        var items = new[] { Item("Godly Titanium Sword"), Item("Lion's Titanium Sword"), Item("Titanium Sword") };

        AssertThat(Names(ItemQuery.Run(items, Everything, ItemQuery.ByName, false)))
            .ContainsExactly("Titanium Sword", "Lion's Titanium Sword", "Godly Titanium Sword");
    }

    [TestCase]
    public void Descending_ReversesTheOrder()
    {
        var items = new[] { Item(PlainSword), Item(Cloak) };

        AssertThat(Names(ItemQuery.Run(items, Everything, ItemQuery.ByName, true)))
            .ContainsExactly(PlainSword, Cloak);
    }

    [TestCase]
    public void ByLastSeen_SortsByTheLatestVersion()
    {
        var items = new[] { Item(Cloak, lastSeen: Evening), Item(PlainSword, lastSeen: Morning) };

        AssertThat(Names(ItemQuery.Run(items, Everything, ItemQuery.ByLastSeen, false)))
            .ContainsExactly(PlainSword, Cloak);
    }

    [TestCase]
    public void ByFirstSeen_SortsByWhenItWasFirstSeen()
    {
        var items = new[] { Item(Cloak, Noon), Item(PlainSword, Morning) };

        AssertThat(Names(ItemQuery.Run(items, Everything, ItemQuery.ByFirstSeen, false)))
            .ContainsExactly(PlainSword, Cloak);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ByStat_PutsItemsWithoutTheStatLastEitherWay(bool descending)
    {
        var items = new[]
        {
            Item(Cloak),
            Item(PlainSword, Stat("Weapon Value", 30)),
            Item(WizardSword, Stat("Weapon Value", 40)),
        };

        var names = Names(ItemQuery.Run(items, Everything, "Weapon Value", descending));

        AssertThat(names[^1]).IsEqual(Cloak);
        AssertThat(names[0]).IsEqual(descending ? WizardSword : PlainSword);
    }

    [TestCase]
    public void ByStat_TiesFallBackOnTheName()
    {
        var items = new[]
        {
            Item(WizardSword, Stat("Weapon Value", 30)),
            Item(BraveSword, Stat("Weapon Value", 30)),
            Item(PlainSword, Stat("Weapon Value", 30)),
        };

        AssertThat(Names(ItemQuery.Run(items, Everything, "Weapon Value", true)))
            .ContainsExactly(PlainSword, BraveSword, WizardSword);
    }

    [TestCase]
    public void Text_MatchesTheNameIgnoringCase()
    {
        var items = new[] { Item(Cloak), Item(PlainSword) };

        AssertThat(Names(Run(items, Everything with { Text = "  cloak " }))).ContainsExactly(Cloak);
    }

    [TestCase]
    public void Text_DoesNotMatchTheDescription()
    {
        var items = new[] { Item(Cloak, description: "A cloak cut from a sword sheath.") };

        AssertThat(Run(items, Everything with { Text = "sword" })).IsEmpty();
    }

    [TestCase]
    public void Enchantable_KeepsOnlyItemsThatCanBeEnchanted()
    {
        var items = new[] { Item(Cloak, canBe: ["CanEnchant"]), Item(PlainSword, canBe: ["CanSoulstone"]) };

        AssertThat(Names(Run(items, Everything with { Enchantable = true }))).ContainsExactly(Cloak);
    }

    [TestCase]
    public void Soulstoneable_KeepsOnlyItemsThatCanBeSoulstoned()
    {
        var items = new[] { Item(Cloak, canBe: ["CanEnchant"]), Item(PlainSword, canBe: ["CanSoulstone"]) };

        AssertThat(Names(Run(items, Everything with { Soulstoneable = true }))).ContainsExactly(PlainSword);
    }

    [TestCase(null, null, new[] { PlainSword, WizardSword })]
    [TestCase(35, null, new[] { WizardSword })]
    [TestCase(null, 35, new[] { PlainSword })]
    [TestCase(30, 40, new[] { PlainSword, WizardSword })]
    [TestCase(31, 39, new string[0])]
    public void AStatFilter_KeepsItemsWithTheStatInRange(int? least, int? most, string[] expected)
    {
        var items = new[]
        {
            Item(Cloak),
            Item(PlainSword, Stat("Weapon Value", 30)),
            Item(WizardSword, Stat("Weapon Value", 40)),
        };

        var filter = Everything with { Stats = [new StatFilter("Weapon Value", least, most)] };

        AssertThat(Names(Run(items, filter))).ContainsExactly(expected);
    }

    [TestCase]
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

        AssertThat(Names(Run(items, filter))).ContainsExactly(PlainSword);
    }

    [TestCase]
    public void Versions_AreOneRowWithTheLatestFirst()
    {
        var items = new[]
        {
            Item(PlainSword, lastSeen: Morning, stats: [Stat("Weapon Value", 37)]),
            Item(PlainSword, lastSeen: Evening, stats: [Stat("Weapon Value", 39)]),
        };

        var row = AssertSingle(Run(items, Everything));

        AssertThat(row.Versions.Count).IsEqual(2);
        AssertThat(row.Item.LastSeen).IsEqual(Evening);
    }

    [TestCase]
    public void Versions_PutAPlaceholderAfterTheVersionsWithStats()
    {
        var items = new[]
        {
            Item(PlainSword, lastSeen: Morning, stats: [Stat("Weapon Value", 37)]),
            Item(PlainSword, lastSeen: Evening) with { StatsKnown = false, Stats = [] },
        };

        var row = AssertSingle(Run(items, Everything));

        AssertThat(row.Item.StatsKnown).IsTrue();
    }

    [TestCase]
    public void Filters_LookAtTheLatestVersion()
    {
        var items = new[]
        {
            Item(PlainSword, lastSeen: Morning, stats: [Stat("Weapon Value", 50)]),
            Item(PlainSword, lastSeen: Evening, stats: [Stat("Weapon Value", 30)]),
        };

        var filter = Everything with { Stats = [new StatFilter("Weapon Value", 40, null)] };

        AssertThat(Run(items, filter)).IsEmpty();
    }

    [TestCase]
    public void ChangedStats_NamesStatsThatDifferOrAreMissingInAVersion()
    {
        var row = new ItemRow(
        [
            Item(PlainSword, Stat("Weapon Value", 39), Stat("Strength", 2), Stat("Agility", 1)),
            Item(PlainSword, Stat("Weapon Value", 37), Stat("Strength", 2)),
        ]);

        AssertThat(ItemQuery.ChangedStats(row)).ContainsExactlyInAnyOrder("Weapon Value", "Agility");
    }

    [TestCase]
    public void ChangedStats_CountsAChangedActiveValue()
    {
        var row = new ItemRow(
        [
            Item(PlainSword, Stat("Braveness", 4, 4)),
            Item(PlainSword, Stat("Braveness", 4)),
        ]);

        AssertThat(ItemQuery.ChangedStats(row)).ContainsExactly("Braveness");
    }

    [TestCase]
    public void ChangedStats_LeavesOutPlaceholders()
    {
        var row = new ItemRow(
        [
            Item(PlainSword, Stat("Weapon Value", 39)),
            Item(PlainSword) with { StatsKnown = false, Stats = [] },
        ]);

        AssertThat(ItemQuery.ChangedStats(row)).IsEmpty();
    }

    [TestCase]
    public void StatValue_IsThePassiveValueOrNothing()
    {
        var sword = Item(PlainSword, Stat("Weapon Value", 30, 12));

        AssertThat(ItemQuery.StatValue(sword, "Weapon Value")).IsEqual(30);
        AssertThat(ItemQuery.StatValue(sword, "Strength")).IsNull();
    }

    [TestCase]
    public void CanBe_ReadsTheServersModifications()
    {
        var sword = Item(PlainSword, canBe: ["CanWhetstone", "CanSoulstone"]);

        AssertThat(ItemQuery.CanBe(sword, ItemModsPossible.CanSoulstone)).IsTrue();
        AssertThat(ItemQuery.CanBe(sword, ItemModsPossible.CanEnchant)).IsFalse();
    }

    private static IReadOnlyList<ItemRow> Run(IReadOnlyList<SeenItem> items, ItemFilter filter) =>
        ItemQuery.Run(items, filter, ItemQuery.ByName, false);

    private static ItemRow AssertSingle(IReadOnlyList<ItemRow> rows)
    {
        AssertThat(rows.Count).IsEqual(1);
        return rows[0];
    }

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
