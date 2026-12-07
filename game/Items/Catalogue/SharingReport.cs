using System;
using System.Globalization;

namespace TheLastGate.Items.Catalogue;

public sealed class SharingReport
{
    private DateTimeOffset checkedAt;
    private CatalogueUpload? last;
    private DateTimeOffset? sharedAt;

    public string Text => last switch
    {
        null => "Sharing your items starts within a minute.",
        { Status: not CatalogueStatus.Ok } =>
            $"Couldn't share your items at {Time(checkedAt)}, trying again in {Minutes(CatalogueUploads.UploadEvery)} minutes.",
        { Accepted: > 0 } or { Rejected: > 0 } => Shared(last),
        _ when sharedAt is { } shared => $"Checked at {Time(checkedAt)}, nothing new to share since {Time(shared)}.",
        _ => $"Checked at {Time(checkedAt)}, nothing to share yet.",
    };

    public void Restart()
    {
        last = null;
        sharedAt = null;
    }

    public void Record(CatalogueUpload upload, DateTimeOffset at)
    {
        last = upload;
        checkedAt = at;
        if (upload is { Status: CatalogueStatus.Ok } and ({ Accepted: > 0 } or { Rejected: > 0 }))
        {
            sharedAt = at;
        }
    }

    private string Shared(CatalogueUpload upload)
    {
        var shared = $"Shared {Items(upload.Accepted)} at {Time(checkedAt)}.";
        return upload.Rejected > 0 ? $"{shared} The catalogue turned down {Items(upload.Rejected)}." : shared;
    }

    private static string Items(int count) => count == 1 ? "1 item" : $"{count} items";

    private static string Minutes(TimeSpan span) => span.TotalMinutes.ToString(CultureInfo.InvariantCulture);

    private static string Time(DateTimeOffset at) => at.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
}
