using GdUnit4;
using TheLastGate.Items.Catalogue;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Items.Catalogue;

[TestSuite]
public class SharingReportTests
{
    private static readonly DateTimeOffset Early = new(new DateTime(2026, 12, 6, 18, 17, 0, DateTimeKind.Local));
    private static readonly DateTimeOffset Later = new(new DateTime(2026, 12, 6, 18, 22, 0, DateTimeKind.Local));

    private SharingReport report = null!;

    [BeforeTest]
    public void Setup() => report = new SharingReport();

    [TestCase]
    public void Text_SaysSharingStartsSoonBeforeTheFirstTurn() =>
        AssertThat(report.Text).IsEqual("Sharing your items starts within a minute.");

    [TestCase]
    public void Text_SaysHowManyWereSharedAndWhen()
    {
        report.Record(new CatalogueUpload(CatalogueStatus.Ok, 52, 0), Early);

        AssertThat(report.Text).IsEqual("Shared 52 items at 18:17.");
    }

    [TestCase]
    public void Text_SaysHowManyTheCatalogueTurnedDown()
    {
        report.Record(new CatalogueUpload(CatalogueStatus.Ok, 1, 2), Early);

        AssertThat(report.Text).IsEqual("Shared 1 item at 18:17. The catalogue turned down 2 items.");
    }

    [TestCase]
    public void Text_SaysWhenNothingNewWasShared()
    {
        report.Record(new CatalogueUpload(CatalogueStatus.Ok, 52, 0), Early);
        report.Record(new CatalogueUpload(CatalogueStatus.Ok, 0, 0), Later);

        AssertThat(report.Text).IsEqual("Checked at 18:22, nothing new to share since 18:17.");
    }

    [TestCase]
    public void Text_SaysWhenThereHasBeenNothingToShare()
    {
        report.Record(new CatalogueUpload(CatalogueStatus.Ok, 0, 0), Later);

        AssertThat(report.Text).IsEqual("Checked at 18:22, nothing to share yet.");
    }

    [TestCase(CatalogueStatus.Unavailable)]
    [TestCase(CatalogueStatus.RateLimited)]
    public void Text_SaysWhenSharingFailedAndWhenItTriesAgain(CatalogueStatus status)
    {
        report.Record(new CatalogueUpload(status, 0, 0), Later);

        AssertThat(report.Text).IsEqual("Couldn't share your items at 18:22, trying again in 5 minutes.");
    }

    [TestCase]
    public void Restart_GoesBackToWaiting()
    {
        report.Record(new CatalogueUpload(CatalogueStatus.Ok, 52, 0), Early);

        report.Restart();

        AssertThat(report.Text).IsEqual("Sharing your items starts within a minute.");
    }
}
