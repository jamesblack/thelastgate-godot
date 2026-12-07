using System.Collections.Concurrent;
using GdUnit4;
using TheLastGate.Items.Catalogue;
using TheLastGate.Items.Seen;
using static GdUnit4.Assertions;
using static TheLastGate.GodotTests.Items.Catalogue.CatalogueRecords;

namespace TheLastGate.GodotTests.Items.Catalogue;

[TestSuite]
public class CatalogueUploadsTests
{
    private readonly List<CatalogueUpload> reported = [];
    private List<SeenItem> log = [];
    private SharedRecords records = null!;
    private FakeUploader uploader = null!;
    private CatalogueUploads uploads = null!;

    [BeforeTest]
    public void Setup()
    {
        reported.Clear();
        log = [PickAxe, Ramsay];
        uploader = new FakeUploader();
        records = SharedRecords.Empty();
        uploads = new CatalogueUploads(uploader, () => log, records) { Enabled = true };
        uploads.Uploaded += reported.Add;
    }

    [AfterTest]
    public void TearDown() => uploads.Dispose();

    [TestCase]
    public async Task Advance_WaitsAMinuteBeforeTheFirstUpload()
    {
        await Turn(CatalogueUploads.FirstUploadAfter - TimeSpan.FromSeconds(1));

        AssertThat(uploader.Batches).IsEmpty();
    }

    [TestCase]
    public async Task Advance_SendsTheWholeLogFirst()
    {
        await Turn(CatalogueUploads.FirstUploadAfter);

        AssertThat(Sent(0)).ContainsExactly(PickAxe.Key, Ramsay.Key);
        AssertThat(reported).ContainsExactly(new CatalogueUpload(CatalogueStatus.Ok, 2, 0));
    }

    [TestCase]
    public async Task Advance_WaitsFiveMinutesBetweenUploads()
    {
        await Turn(CatalogueUploads.FirstUploadAfter);
        log.Add(Keyed(PickAxe with { Description = "Another pick." }));

        await Turn(CatalogueUploads.UploadEvery - TimeSpan.FromSeconds(1));

        AssertThat(uploader.Batches).HasSize(1);
    }

    [TestCase]
    public async Task Advance_ThenSendsOnlyWhatChanged()
    {
        await Turn(CatalogueUploads.FirstUploadAfter);
        log[1] = Ramsay with { LastSeen = Now };
        var newer = Keyed(PickAxe with { Description = "Another pick." });
        log.Add(newer);

        await Turn(CatalogueUploads.UploadEvery);

        AssertThat(Sent(1)).ContainsExactly(Ramsay.Key, newer.Key);
    }

    [TestCase]
    public async Task Advance_SendsNothingWhenNothingChanged()
    {
        await Turn(CatalogueUploads.FirstUploadAfter);

        await Turn(CatalogueUploads.UploadEvery);

        AssertThat(uploader.Batches).HasSize(1);
    }

    [TestCase]
    public async Task ANewSession_SendsNothingAlreadyShared()
    {
        await Turn(CatalogueUploads.FirstUploadAfter);
        var newer = Keyed(PickAxe with { Description = "Another pick." });
        log.Add(newer);
        uploads.Dispose();
        uploads = new CatalogueUploads(uploader, () => log, SharedRecords.FromBytes(records.ToBytes())!)
        {
            Enabled = true,
        };

        await Turn(CatalogueUploads.FirstUploadAfter);

        AssertThat(Sent(1)).ContainsExactly(newer.Key);
    }

    [TestCase]
    public async Task ASharedTurn_MarksTheRecordsChangedSoTheyAreSaved()
    {
        await Turn(CatalogueUploads.FirstUploadAfter);

        AssertThat(records.Changed).IsTrue();
    }

    [TestCase]
    public async Task AFailedTurn_RemembersNothing()
    {
        uploader.Answer = CatalogueStatus.Unavailable;

        await Turn(CatalogueUploads.FirstUploadAfter);

        AssertThat(records.Changed).IsFalse();
        AssertThat(records.Fingerprint(PickAxe.Key)).IsNull();
    }

    [TestCase]
    public async Task Advance_SendsAFailedUploadAgainNextTime()
    {
        uploader.Answer = CatalogueStatus.RateLimited;
        await Turn(CatalogueUploads.FirstUploadAfter);
        uploader.Answer = CatalogueStatus.Ok;

        await Turn(CatalogueUploads.UploadEvery);

        AssertThat(Sent(1)).ContainsExactly(PickAxe.Key, Ramsay.Key);
        AssertThat(reported[0].Status).IsEqual(CatalogueStatus.RateLimited);
    }

    [TestCase]
    public async Task Advance_ReportsAnUploaderThatThrowsAsUnavailable()
    {
        uploader.Throws = true;

        await Turn(CatalogueUploads.FirstUploadAfter);

        AssertThat(reported).ContainsExactly(new CatalogueUpload(CatalogueStatus.Unavailable, 0, 0));
    }

    [TestCase]
    public async Task Advance_SplitsALargeLogIntoBatches()
    {
        log = Enumerable.Range(0, CatalogueUploads.BatchSize + 1)
            .Select(index => Keyed(PickAxe with { Description = $"Pick {index}." }))
            .ToList();

        await Turn(CatalogueUploads.FirstUploadAfter);

        AssertThat(uploader.Batches.Select(batch => batch.Count).ToList())
            .ContainsExactly(CatalogueUploads.BatchSize, 1);
    }

    [TestCase]
    public async Task Advance_SendsNothingWhileOff()
    {
        uploads.Enabled = false;

        await Turn(CatalogueUploads.FirstUploadAfter + CatalogueUploads.UploadEvery);

        AssertThat(uploader.Batches).IsEmpty();
    }

    [TestCase]
    public async Task TurningItOnAgain_WaitsAMinuteFirst()
    {
        await Turn(CatalogueUploads.FirstUploadAfter - TimeSpan.FromSeconds(10));
        uploads.Enabled = false;
        uploads.Enabled = true;

        await Turn(TimeSpan.FromSeconds(20));

        AssertThat(uploader.Batches).IsEmpty();
    }

    [TestCase]
    public async Task Advance_UploadsOffTheCallersThread()
    {
        var caller = Environment.CurrentManagedThreadId;

        await Turn(CatalogueUploads.FirstUploadAfter);

        AssertThat(uploader.Threads.Single()).IsNotEqual(caller);
    }

    private async Task Turn(TimeSpan elapsed)
    {
        uploads.Advance(elapsed);
        await uploads.Pending;
        uploads.Advance(TimeSpan.Zero);
    }

    private List<string> Sent(int batch) => uploader.Batches[batch].Select(item => item.Key).ToList();

    private sealed class FakeUploader : ICatalogueUploader
    {
        public List<IReadOnlyList<SeenItem>> Batches { get; } = [];

        public ConcurrentQueue<int> Threads { get; } = [];

        public CatalogueStatus Answer { get; set; } = CatalogueStatus.Ok;

        public bool Throws { get; set; }

        public Task<CatalogueUpload> Upload(IReadOnlyList<SeenItem> items, CancellationToken token)
        {
            Threads.Enqueue(Environment.CurrentManagedThreadId);
            if (Throws)
            {
                throw new InvalidOperationException("The uploader broke.");
            }

            Batches.Add(items);
            return Task.FromResult(
                Answer == CatalogueStatus.Ok
                    ? new CatalogueUpload(CatalogueStatus.Ok, items.Count, 0)
                    : new CatalogueUpload(Answer, 0, 0));
        }
    }
}
