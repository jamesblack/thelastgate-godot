using GdUnit4;
using TheLastGate.Items.Catalogue;
using TheLastGate.Items.Seen;
using static GdUnit4.Assertions;
using static TheLastGate.GodotTests.Items.Catalogue.CatalogueRecords;

namespace TheLastGate.GodotTests.Items.Catalogue;

[TestSuite]
public class CatalogueRecordCheckTests
{
    private static readonly SeenStat Agility = new("Agility", "Plain", 1, 1, null, "");

    [TestCase]
    public void Checked_KeepsAnItemWithStats() => AssertThat(Passes(PickAxe)).IsTrue();

    [TestCase]
    public void Checked_KeepsAPlaceholder() => AssertThat(Passes(Ramsay)).IsTrue();

    [TestCase]
    public void Checked_WorksOutTheNamePartsItself()
    {
        var item = Keyed(PickAxe with { Prefix = "Evil", BaseName = "Something else", Suffix = "of Lies" });

        var checkedItem = CatalogueRecordCheck.Checked(item, Now)!;

        AssertThat(checkedItem.BaseName).IsEqual("Pick-Axe");
        AssertThat(checkedItem.Prefix).IsEqual("");
        AssertThat(checkedItem.Suffix).IsEqual("");
    }

    [TestCase]
    public void Checked_DropsNothing() => AssertThat(CatalogueRecordCheck.Checked(null, Now)).IsNull();

    [TestCase]
    public void Checked_DropsAnItemChangedAfterItWasKeyed() =>
        AssertThat(CatalogueRecordCheck.Checked(PickAxe with { Description = "Changed." }, Now)).IsNull();

    [TestCase]
    public void Checked_DropsAKeyThatIsNotLowercaseHex() =>
        AssertThat(CatalogueRecordCheck.Checked(PickAxe with { Key = PickAxe.Key.ToUpperInvariant() }, Now)).IsNull();

    [TestCase]
    public void Checked_DropsAMissingList() => AssertThat(Passes(PickAxe with { Effects = null! })).IsFalse();

    [TestCase]
    public void Checked_DropsAMissingLine() => AssertThat(Passes(PickAxe with { OtherLines = [null!] })).IsFalse();

    [TestCase]
    public void Checked_DropsAStatWithAMissingName() =>
        AssertThat(Passes(PickAxe with { Stats = [Agility with { Name = null! }] })).IsFalse();

    [TestCase("Line\nbreak")]
    [TestCase("Zero​width")]
    [TestCase("Privateuse")]
    [TestCase("Unassigned ͸")]
    public void Checked_DropsTextThatIsNotPlain(string text) =>
        AssertThat(Passes(PickAxe with { Effects = [text] })).IsFalse();

    // Kept out of the test cases above, which reach the test as UTF-8 and so can't carry a lone surrogate.
    [TestCase]
    public void Checked_DropsALoneSurrogate() =>
        AssertThat(Passes(PickAxe with { Effects = ["Lone \uD800 surrogate"] })).IsFalse();

    [TestCase]
    public void Checked_KeepsTextOutsideTheBasicPlane() =>
        AssertThat(Passes(PickAxe with { Effects = ["Sword \U0001F5E1"] })).IsTrue();

    [TestCase]
    public void Checked_DropsANameLongerThanTheServerSends() =>
        AssertThat(Passes(PickAxe with { Name = new string('a', SeenItemNames.ServerNameLength + 1) })).IsFalse();

    [TestCase]
    public void Checked_DropsAnEmptyName() => AssertThat(Passes(PickAxe with { Name = "" })).IsFalse();

    [TestCase]
    public void Checked_DropsALongDescription() =>
        AssertThat(Passes(PickAxe with { Description = new string('a', 501) })).IsFalse();

    [TestCase]
    public void Checked_DropsTooManyStats() =>
        AssertThat(Passes(PickAxe with { Stats = Enumerable.Repeat(Agility, 65).ToList() })).IsFalse();

    [TestCase]
    public void Checked_DropsAnUnknownStatKind() =>
        AssertThat(Passes(PickAxe with { Stats = [Agility with { Kind = "Script" }] })).IsFalse();

    [TestCase]
    public void Checked_DropsCanBeValuesOutOfOrder() =>
        AssertThat(Passes(PickAxe with { CanBe = ["CanEnchant", "CanWhetstone"] })).IsFalse();

    [TestCase]
    public void Checked_DropsARepeatedBlessing() =>
        AssertThat(Passes(Ramsay with { Blessings = ["Osiris", "Osiris"] })).IsFalse();

    [TestCase]
    public void Checked_DropsAnUnknownBlessing() =>
        AssertThat(Passes(Ramsay with { Blessings = ["Zeus"] })).IsFalse();

    [TestCase]
    public void Checked_DropsAPlaceholderWithContent() =>
        AssertThat(Passes(Ramsay with { Description = "Something." })).IsFalse();

    [TestCase]
    public void Checked_DropsAPlaceholderWithoutABlessing() =>
        AssertThat(Passes(Ramsay with { Blessings = [] })).IsFalse();

    [TestCase]
    public void Checked_DropsAnItemWithStatsKnownButNone() =>
        AssertThat(Passes(PickAxe with { Stats = [] })).IsFalse();

    [TestCase]
    public void Checked_DropsAFirstSeenAfterTheLastSeen() =>
        AssertThat(Passes(PickAxe with { FirstSeen = Seen.AddDays(1) })).IsFalse();

    [TestCase]
    public void Checked_DropsATimeBefore2000() =>
        AssertThat(Passes(PickAxe with { FirstSeen = new DateTimeOffset(1999, 12, 31, 0, 0, 0, TimeSpan.Zero) }))
            .IsFalse();

    [TestCase]
    public void Checked_DropsATimeInTheFuture() =>
        AssertThat(Passes(PickAxe with { LastSeen = Now.AddMinutes(6) })).IsFalse();

    [TestCase(-1)]
    [TestCase(CatalogueRecordCheck.SpriteLimit)]
    public void Checked_DropsASpriteOutOfRange(int sprite) =>
        AssertThat(Passes(PickAxe with { Sprite = sprite })).IsFalse();

    private static bool Passes(SeenItem item) => CatalogueRecordCheck.Checked(Rekeyed(item), Now) != null;

    // A record missing a list can't be keyed, so it keeps the key it had.
    private static SeenItem Rekeyed(SeenItem item)
    {
        try
        {
            return Keyed(item);
        }
        catch (NullReferenceException)
        {
            return item;
        }
        catch (ArgumentNullException)
        {
            return item;
        }
    }
}
