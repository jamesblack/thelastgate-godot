using System.Globalization;
using TheLastGate.Items;
using TheLastGate.Items.Seen;
using TheLastGate.State;

namespace TheLastGate.Tests;

// Reply lines are built the way the server's look writes them.
public class SeenItemLogTests
{
    private const string TableHeader = "Stat              Passiv   Active   Requi";
    private const string SwordDescription = "A sword made of titanium.";
    private const string OsirisBlessing = " It has been blessed by the god Osiris.";
    private const int SwordSprite = 1234;
    private const int GornSwordSprite = 3727;

    private static readonly DateTimeOffset Morning = new(2026, 12, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Noon = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Evening = new(2026, 12, 5, 21, 0, 0, TimeSpan.Zero);

    private readonly SeenItemLog log = new();

    [Fact]
    public void Record_PlainIdentifiedItem_AddsOneRecordWithItsStats()
    {
        Assert.True(Record(Sword(), Morning));

        var item = Assert.Single(log.Items);
        Assert.Equal("Titanium Sword", item.Name);
        Assert.True(item.StatsKnown);
        Assert.Equal(SwordDescription, item.Description);
        Assert.Equal(
            [
                new SeenStat("Strength", "Plain", 2, 4, 30, ""),
                new SeenStat("Weapon Value", "Plain", 30, 30, null, ""),
            ],
            item.Stats);
        Assert.Equal(["CanWhetstone", "CanSoulstone"], item.CanBe);
        Assert.Empty(item.Blessings);
        Assert.Equal(Morning, item.FirstSeen);
        Assert.Equal(Morning, item.LastSeen);
        Assert.Equal(SeenItemKey.For(item), item.Key);
    }

    [Fact]
    public void Record_NoStatRows_RecordsNothing()
    {
        var potion = Reply(
            Line(LogFont.Lime, "Healing Potion:"),
            Line(LogFont.Yellow, "A small red potion."),
            Line(LogFont.Orange, TableHeader));

        Assert.False(Record(potion, Morning));
        Assert.Empty(log.Items);
    }

    [Fact]
    public void Record_SoulstoneTable_RecordsNothing()
    {
        var soulstone = Reply(
            Line(LogFont.Lime, "Soulstone:"),
            Line(LogFont.Yellow, "A glowing stone."),
            Line(LogFont.Orange, "Stat               Adds"),
            Line(LogFont.Yellow, $"{Name("Sword")}    {Signed(3, 2)}"));

        Assert.False(Record(soulstone, Morning));
        Assert.Empty(log.Items);
    }

    [Theory]
    [InlineData("Has been Whetstoned.")]
    [InlineData("Has been Soulstoned.")]
    [InlineData("Has been Catalyzed.")]
    [InlineData("Has been Enchanted.")]
    [InlineData("Has been Focused.")]
    [InlineData("Has been Augmented.")]
    [InlineData("Has been made easier to use.")]
    [InlineData("Has been Corrupted.")]
    [InlineData("Legacy item.")]
    public void Record_AnyModApplied_RecordsNothing(string modLine)
    {
        Assert.False(Record(Sword(extra: [Line(LogFont.Purple, modLine)]), Morning));
        Assert.Empty(log.Items);
    }

    [Fact]
    public void Record_SameItemAgain_KeepsFirstSeenAndMovesLastSeen()
    {
        Record(Sword(), Morning);

        Assert.True(Record(Sword(), Evening));

        var item = Assert.Single(log.Items);
        Assert.Equal(Morning, item.FirstSeen);
        Assert.Equal(Evening, item.LastSeen);
    }

    [Fact]
    public void Record_LeavesOutConditionLevelKillsAndSellPrice()
    {
        Record(Sword(extra: [Line(LogFont.Yellow, "It's in perfect condition.")]), Morning);
        Record(
            Sword(
                extra:
                [
                    Line(LogFont.Yellow, "It is old."),
                    Line(LogFont.Green, "Level 3. Next level in 120 kills."),
                    Line(LogFont.Lime, "You estimate this could sell for 12G 34S."),
                ]),
            Evening);

        Assert.Single(log.Items);
    }

    [Fact]
    public void Record_DropsTheSeasonLine()
    {
        Record(Sword(extra: [Line(LogFont.Blue, "Season 3 item.")]), Morning);
        var plain = new SeenItemLog();
        var (details, lines) = Sword();
        plain.Record(details, lines, SwordSprite, Morning);

        var item = Assert.Single(log.Items);
        Assert.Empty(item.OtherLines);
        Assert.Equal(Assert.Single(plain.Items).Key, item.Key);
    }

    [Fact]
    public void Record_EngravedOwner_IsLeftOut()
    {
        Record(Sword(description: SwordDescription + " Engraved in it are the letters \"Alice\"."), Morning);
        Record(Sword(description: SwordDescription + " Engraved in it are the letters \"Bob\"."), Evening);

        Assert.Equal(SwordDescription, Assert.Single(log.Items).Description);
    }

    [Fact]
    public void Record_SeyanSwordOwner_IsLeftOut()
    {
        const string generic = "A huge two-handed sword, engraved with runes and magic symbols.";

        Record(Sword("Seyan'du Sword", generic + " It bears the name Alice."), Morning);
        Record(Sword("Seyan'du Sword", generic + " It bears the name Bob."), Evening);

        Assert.Equal(generic, Assert.Single(log.Items).Description);
    }

    [Fact]
    public void Record_EngravedOsirisWeapon_IsStillABlessing()
    {
        Record(Sword(), Morning);

        Record(
            Sword(
                description: SwordDescription + OsirisBlessing + " Engraved in it are the letters \"Alice\".",
                weaponValue: 36),
            Evening);

        Assert.Equal(["Osiris"], Assert.Single(log.Items).Blessings);
    }

    [Fact]
    public void Record_PlainItem_KeepsItsSprite()
    {
        Record(Sword(), Morning);

        Assert.Equal(SwordSprite, Assert.Single(log.Items).Sprite);
    }

    [Fact]
    public void Record_SameItemWithAnotherSprite_KeepsTheLatestAndTheKey()
    {
        Record(Sword(), Morning);
        var key = Assert.Single(log.Items).Key;

        Record(Sword(), Evening, 1235);

        var item = Assert.Single(log.Items);
        Assert.Equal(1235, item.Sprite);
        Assert.Equal(key, item.Key);
    }

    [Fact]
    public void Record_GodWeapon_LeavesThePlainSpriteAlone()
    {
        Record(Sword(), Morning);

        Record(Sword("Gorn's Titanium Sword", weaponValue: 34), Evening, GornSwordSprite);

        Assert.Equal(SwordSprite, Assert.Single(log.Items).Sprite);
    }

    [Fact]
    public void Record_Placeholder_HasNoSpriteUntilAPlainCopy()
    {
        Record(Sword("Gorn's Titanium Sword", weaponValue: 34), Morning, GornSwordSprite);
        Assert.Null(Assert.Single(log.Items).Sprite);

        Record(Sword(), Evening);

        Assert.Equal(SwordSprite, Assert.Single(log.Items).Sprite);
    }

    [Theory]
    [InlineData("Skua")]
    [InlineData("Kwai")]
    [InlineData("Gorn")]
    [InlineData("Purple One")]
    public void Record_GodWeaponBeforeAnyPlain_AddsAPlaceholder(string god)
    {
        Assert.True(Record(Sword($"{god}'s Titanium Sword", weaponValue: 34), Morning));

        var item = Assert.Single(log.Items);
        Assert.Equal("Titanium Sword", item.Name);
        Assert.False(item.StatsKnown);
        Assert.Empty(item.Stats);
        Assert.Equal("", item.Description);
        Assert.Equal([god], item.Blessings);
        Assert.Equal(SeenItemKey.For(item), item.Key);
    }

    [Fact]
    public void Record_GodWeaponAfterPlain_AddsTheBlessingToTheRecord()
    {
        Record(Sword(), Morning);

        Record(Sword("Gorn's Titanium Sword", weaponValue: 34), Evening);

        var item = Assert.Single(log.Items);
        Assert.True(item.StatsKnown);
        Assert.Equal(30, item.Stats[1].Passive);
        Assert.Equal(["Gorn"], item.Blessings);
        Assert.Equal(Morning, item.LastSeen);
    }

    [Fact]
    public void Record_PlainAfterPlaceholder_FoldsThePlaceholderIn()
    {
        Record(Sword("Gorn's Titanium Sword", weaponValue: 34), Morning);

        Record(Sword(), Evening);

        var item = Assert.Single(log.Items);
        Assert.True(item.StatsKnown);
        Assert.Equal(["Gorn"], item.Blessings);
        Assert.Equal(Morning, item.FirstSeen);
        Assert.Equal(Evening, item.LastSeen);
    }

    [Fact]
    public void Record_TwoVersions_KeepsBothAndBlessesEach()
    {
        Record(Sword(), Morning);
        Record(Sword(weaponValue: 32), Morning);

        Record(Sword("Kwai's Titanium Sword", weaponValue: 34), Noon);
        Record(Sword(weaponValue: 33), Evening);

        Assert.Equal(3, log.Items.Count);
        Assert.All(log.Items, item => Assert.Equal(["Kwai"], item.Blessings));
    }

    [Fact]
    public void Record_OsirisDescription_BlessesThePlainName()
    {
        Record(Sword(), Morning);

        Record(Sword(description: SwordDescription + OsirisBlessing, weaponValue: 36), Evening);

        var item = Assert.Single(log.Items);
        Assert.Equal(30, item.Stats[1].Passive);
        Assert.Equal(["Osiris"], item.Blessings);
    }

    [Fact]
    public void Record_OsirisWithBlessingsSpent_RecordsNothing()
    {
        var spent = Sword(
            description: SwordDescription + OsirisBlessing,
            extra: [Line(LogFont.Blue, "Has been Soulstoned.")]);

        Assert.False(Record(spent, Morning));
        Assert.Empty(log.Items);
    }

    [Fact]
    public void Record_NameIsOnlyAGodPrefix_IsPlain()
    {
        Record(Sword("Gorn's"), Morning);

        var item = Assert.Single(log.Items);
        Assert.Equal("Gorn's", item.Name);
        Assert.True(item.StatsKnown);
        Assert.Empty(item.Blessings);
    }

    [Fact]
    public void Record_LineReferencesPastTheEnd_DoesNotThrow()
    {
        var details = new ItemDetails
        {
            Name = "Titanium Sword",
            DescriptionLine = 9,
            Stats = [new ItemStat("Weapon Value", ItemStatKind.Plain, 30, 30)],
            EffectLines = [7],
            OtherLines = [8],
        };

        log.Record(
            details,
            [Line(LogFont.Lime, "Titanium Sword:"), Line(LogFont.Yellow, "A sword.")],
            SwordSprite,
            Morning);

        var item = Assert.Single(log.Items);
        Assert.Equal("", item.Description);
        Assert.Empty(item.Effects);
        Assert.Empty(item.OtherLines);
    }

    [Fact]
    public void Blessings_AreSortedWithoutRepeats()
    {
        Record(Sword(), Morning);

        Record(Sword("Skua's Titanium Sword"), Noon);
        Record(Sword("Gorn's Titanium Sword"), Noon);
        Record(Sword("Skua's Titanium Sword"), Evening);

        Assert.Equal(["Gorn", "Skua"], Assert.Single(log.Items).Blessings);
    }

    [Fact]
    public void Changed_IsSetByARecordAndClearedByClearChanged()
    {
        Assert.False(log.Changed);

        Record(Sword(), Morning);
        Assert.True(log.Changed);

        log.ClearChanged();
        Assert.False(log.Changed);
    }

    [Fact]
    public void Constructor_KeepsTheGivenRecords()
    {
        Record(Sword(), Morning);

        var reloaded = new SeenItemLog(log.Items);

        Assert.Equal(log.Items, reloaded.Items);
        Assert.False(reloaded.Changed);
    }

    [Fact]
    public void Record_GeneratedWeapon_KeepsItsPrefixBaseNameAndSuffix()
    {
        Record(Sword("Bear's Damascus Dual-Sword of Braveness"), Morning);

        var sword = Assert.Single(log.Items);
        Assert.Equal("Bear's", sword.Prefix);
        Assert.Equal("Damascus Dual-Sword", sword.BaseName);
        Assert.Equal("of Braveness", sword.Suffix);
    }

    [Fact]
    public void Record_PlainItem_HasItsWholeNameAsTheBase()
    {
        Record(Sword(), Morning);

        var sword = Assert.Single(log.Items);
        Assert.Equal("", sword.Prefix);
        Assert.Equal("Titanium Sword", sword.BaseName);
        Assert.Equal("", sword.Suffix);
    }

    [Fact]
    public void Record_GodWeaponBeforeAnyPlain_GivesThePlaceholderItsBaseName()
    {
        Record(Sword("Gorn's Titanium Sword", weaponValue: 34), Morning);

        Assert.Equal("Titanium Sword", Assert.Single(log.Items).BaseName);
    }

    [Fact]
    public void Constructor_RecordSavedWithoutNameParts_SplitsItsName()
    {
        Record(Sword("Bear's Damascus Dual-Sword of Braveness"), Morning);
        var saved = log.Items.Select(item => item with { Prefix = null, BaseName = null, Suffix = null }).ToList();

        var reloaded = new SeenItemLog(saved);

        var sword = Assert.Single(reloaded.Items);
        Assert.Equal("Bear's", sword.Prefix);
        Assert.Equal("Damascus Dual-Sword", sword.BaseName);
        Assert.Equal("of Braveness", sword.Suffix);
        Assert.Equal(log.Items[0].Key, sword.Key);
    }

    private bool Record(
        (ItemDetails Details, IReadOnlyList<LogLine> Lines) look,
        DateTimeOffset now,
        int sprite = SwordSprite) =>
        log.Record(look.Details, look.Lines, sprite, now);

    private static (ItemDetails Details, IReadOnlyList<LogLine> Lines) Sword(
        string name = "Titanium Sword",
        string description = SwordDescription,
        int weaponValue = 30,
        LogLine[]? extra = null) =>
        Reply(
        [
            Line(LogFont.Lime, name + ":"),
            Line(LogFont.Yellow, description),
            Line(LogFont.Orange, TableHeader),
            Line(LogFont.Yellow, $"{Name("Strength")}   {Signed(2, 4)}     {Signed(4, 4)}     {Whole(30).PadLeft(3)}"),
            Line(LogFont.Yellow, $"{Name("Weapon Value")}   {Signed(weaponValue, 4)}     {Signed(weaponValue, 4)}"),
            Line(LogFont.Orange, "Can be Whetstoned."),
            Line(LogFont.Orange, "Can be Soulstoned."),
            .. extra ?? [],
        ]);

    private static (ItemDetails Details, IReadOnlyList<LogLine> Lines) Reply(params LogLine[] lines) =>
        (ItemDetailsParser.Parse(lines), lines);

    private static LogLine Line(LogFont font, string text) => new(text, (int)font);

    private static string Name(string name) => name.PadRight(16)[..16];

    private static string Signed(int value, int width) =>
        (value >= 0 ? "+" + Whole(value) : Whole(value)).PadLeft(width);

    private static string Whole(int value) => value.ToString(CultureInfo.InvariantCulture);
}
