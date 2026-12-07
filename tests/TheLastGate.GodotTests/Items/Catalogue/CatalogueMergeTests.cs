using GdUnit4;
using TheLastGate.Items.Catalogue;
using TheLastGate.Items.Seen;
using static GdUnit4.Assertions;
using static TheLastGate.GodotTests.Items.Catalogue.CatalogueRecords;

namespace TheLastGate.GodotTests.Items.Catalogue;

[TestSuite]
public class CatalogueMergeTests
{
    [TestCase]
    public void With_KeepsYourOwnCopyOfARecordBothHave()
    {
        var yours = PickAxe with { LastSeen = Now };
        var theirs = PickAxe;

        var merged = CatalogueMerge.With([yours], [Row(theirs)]);

        AssertThat(merged.Items).HasSize(1);
        AssertThat(merged.Items[0].LastSeen).IsEqual(Now);
        AssertThat(merged.SharedNames).IsEqual(0);
    }

    [TestCase]
    public void With_AddsTheCatalogueRecordsYouHaveNotSeen()
    {
        var merged = CatalogueMerge.With([Ramsay], [Row(PickAxe)]);

        AssertThat(merged.Items.Select(item => item.Name).ToList()).ContainsExactlyInAnyOrder("The Ramsay", "Pick-Axe");
        AssertThat(merged.SharedNames).IsEqual(1);
    }

    [TestCase]
    public void With_CountsANewVersionOfANameYouHaveAsYours()
    {
        var newer = Keyed(PickAxe with { Description = "A sharper pick." });

        var merged = CatalogueMerge.With([PickAxe], [Row(newer)]);

        AssertThat(merged.Items).HasSize(2);
        AssertThat(merged.SharedNames).IsEqual(0);
    }

    [TestCase]
    public void With_DropsAPlaceholderOnceTheNameHasStats()
    {
        var blessed = Keyed(Ramsay with { Name = PickAxe.Name, Blessings = ["Skua"] });

        var merged = CatalogueMerge.With([blessed], [Row(PickAxe)]);

        AssertThat(merged.Items).HasSize(1);
        AssertThat(merged.Items[0].StatsKnown).IsTrue();
    }

    [TestCase]
    public void With_GivesEveryVersionAllOfItsNamesBlessings()
    {
        var blessed = Keyed(Ramsay with { Name = PickAxe.Name, Blessings = ["Skua"] });
        var gornBlessed = Keyed(PickAxe with { Description = "Another.", Blessings = ["Gorn"] });

        var merged = CatalogueMerge.With([blessed, PickAxe], [Row(gornBlessed)]);

        AssertThat(merged.Items.Select(item => string.Join(",", item.Blessings)).Distinct().ToList())
            .ContainsExactly("Gorn,Skua");
    }

    private static CatalogueRow Row(params SeenItem[] versions) => new(versions[0].Name, false, versions);
}
