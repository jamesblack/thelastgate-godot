using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TheLastGate.Items.Seen;

namespace TheLastGate.Items.Catalogue;

public interface ICatalogueUploader
{
    Task<CatalogueUpload> Upload(IReadOnlyList<SeenItem> items, CancellationToken token);
}

public sealed class CatalogueUploads(ICatalogueUploader uploader, Func<IReadOnlyList<SeenItem>> seenItems) : IDisposable
{
    public const int BatchSize = 2000;
    public static readonly TimeSpan FirstUploadAfter = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan UploadEvery = TimeSpan.FromMinutes(5);
    private readonly Dictionary<string, string> sent = [];

    private readonly CancellationTokenSource stopping = new();
    private bool enabled;
    private Task<TurnResult>? turn;
    private TimeSpan untilNextTurn = FirstUploadAfter;

    public bool Enabled
    {
        get => enabled;
        set
        {
            if (value && !enabled)
            {
                untilNextTurn = FirstUploadAfter;
            }

            enabled = value;
        }
    }

    public Task Pending => turn is { } running ? Task.WhenAny(running) : Task.CompletedTask;

    public void Dispose()
    {
        stopping.Cancel();
        stopping.Dispose();
    }

    public event Action<CatalogueUpload>? Uploaded;

    public void Advance(TimeSpan elapsed)
    {
        if (turn is { IsCompleted: true } finished)
        {
            turn = null;
            Finish(
                finished.IsCompletedSuccessfully
                    ? finished.Result
                    : new TurnResult([], new CatalogueUpload(CatalogueStatus.Unavailable, 0, 0)));
        }

        if (!enabled || turn != null)
        {
            return;
        }

        untilNextTurn -= elapsed;
        if (untilNextTurn > TimeSpan.Zero)
        {
            return;
        }

        untilNextTurn = UploadEvery;
        var snapshot = seenItems();
        var token = stopping.Token;
        turn = Task.Run(() => Send(snapshot, token), token);
    }

    // Records the service has answered for, accepted or rejected, aren't sent again until they change. Only Finish
    // writes to sent, on the main thread, and never while a turn is reading it.
    private async Task<TurnResult> Send(IReadOnlyList<SeenItem> snapshot, CancellationToken token)
    {
        var changed = snapshot.Where(item => sent.GetValueOrDefault(item.Key) != Fingerprint(item)).ToList();
        if (changed.Count == 0)
        {
            return new TurnResult([], new CatalogueUpload(CatalogueStatus.Ok, 0, 0));
        }

        var answered = new List<SeenItem>();
        var accepted = 0;
        var rejected = 0;
        var status = CatalogueStatus.Ok;
        foreach (var batch in changed.Chunk(BatchSize))
        {
            var result = await uploader.Upload(batch, token).ConfigureAwait(false);
            status = result.Status;
            if (status != CatalogueStatus.Ok)
            {
                break;
            }

            answered.AddRange(batch);
            accepted += result.Accepted;
            rejected += result.Rejected;
        }

        return new TurnResult(answered, new CatalogueUpload(status, accepted, rejected));
    }

    private void Finish(TurnResult result)
    {
        foreach (var item in result.Answered)
        {
            sent[item.Key] = Fingerprint(item);
        }

        Uploaded?.Invoke(result.Upload);
    }

    // The key covers what the item is; these are the parts of a record that change as it is seen again.
    private static string Fingerprint(SeenItem item) =>
        string.Join(
            "|",
            item.FirstSeen.UtcTicks.ToString(CultureInfo.InvariantCulture),
            item.LastSeen.UtcTicks.ToString(CultureInfo.InvariantCulture),
            item.Sprite?.ToString(CultureInfo.InvariantCulture) ?? "",
            string.Join(",", item.Blessings));

    private sealed record TurnResult(IReadOnlyList<SeenItem> Answered, CatalogueUpload Upload);
}
