using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TheLastGate.Help;
using TheLastGate.Items.Seen;
using TheLastGate.Net;
using TheLastGate.Saves;

namespace TheLastGate.Items.Catalogue;

public enum CatalogueStatus
{
    Ok,
    Unavailable,
    RateLimited,
    Cancelled,
}

public sealed record CatalogueRow(string Name, bool MoreVersions, IReadOnlyList<SeenItem> Versions);

public sealed record CatalogueSearch(CatalogueStatus Status, IReadOnlyList<CatalogueRow> Rows, int Total)
{
    public static CatalogueSearch Failed(CatalogueStatus status) => new(status, [], 0);
}

public sealed record CatalogueUpload(CatalogueStatus Status, int Accepted, int Rejected);

public sealed class CatalogueClient : IItemCatalogue, ICatalogueUploader, IDisposable
{
    public const int PageSize = 200;
    public const int MostResponseBytes = 4 * 1024 * 1024;
    public const int MostSearchText = 100;
    public const int MostStatFilters = 16;
    private const int UploadVersion = 1;
    public static readonly Uri LiveService = new("https://tlg.deploy.perpetualgamer.com/");
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly TimeProvider clock;
    private readonly HttpClient http;
    private readonly string serverPath;

    public CatalogueClient(HttpMessageHandler handler, Uri service, ServerAddress server, TimeProvider clock)
    {
        this.clock = clock;
        http = new HttpClient(handler) { BaseAddress = service, Timeout = Timeout };
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("TheLastGateClient", "1"));
        serverPath = $"v1/servers/{Uri.EscapeDataString(ServerId(server))}/";
    }

    public async Task<CatalogueUpload> Upload(IReadOnlyList<SeenItem> items, CancellationToken token)
    {
        var content = new ByteArrayContent(Gzipped(JsonSave.Write(UploadVersion, new UploadModel(items))));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        content.Headers.ContentEncoding.Add("gzip");
        var request = new HttpRequestMessage(HttpMethod.Post, $"{serverPath}seen-items") { Content = content };
        var (status, body) = await Send(request, token).ConfigureAwait(false);
        if (status != CatalogueStatus.Ok)
        {
            return new CatalogueUpload(status, 0, 0);
        }

        return Parse<UploadResultModel>(body) is { } result
            ? new CatalogueUpload(CatalogueStatus.Ok, result.Accepted, result.Rejected?.Count ?? 0)
            : new CatalogueUpload(CatalogueStatus.Unavailable, 0, 0);
    }

    public void Dispose() => http.Dispose();

    public async Task<CatalogueSearch> Search(
        ItemFilter filter,
        string sortBy,
        bool descending,
        CancellationToken token)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{serverPath}items?{SearchQuery(filter, sortBy, descending)}");
        var (status, body) = await Send(request, token).ConfigureAwait(false);
        if (status != CatalogueStatus.Ok)
        {
            return CatalogueSearch.Failed(status);
        }

        return Parse<SearchModel>(body) is { Rows: { } rows } model
            ? new CatalogueSearch(
                CatalogueStatus.Ok,
                rows.Select(row => Row(row, clock.GetUtcNow())).OfType<CatalogueRow>().ToList(),
                model.Total)
            : CatalogueSearch.Failed(CatalogueStatus.Unavailable);
    }

    public static string ServerId(ServerAddress server) =>
        string.Create(CultureInfo.InvariantCulture, $"{server.Host}_{server.Port}");

    public static string SearchQuery(ItemFilter filter, string sortBy, bool descending)
    {
        var parameters = new List<(string Name, string Value)>();
        var text = filter.Text.Trim();
        if (text.Length > 0)
        {
            parameters.Add(("q", text[..Math.Min(text.Length, MostSearchText)]));
        }

        parameters.AddRange(filter.Stats.Take(MostStatFilters).Select(stat => ("stat", StatParameter(stat))));
        if (filter.Enchantable)
        {
            parameters.Add(("enchantable", "true"));
        }

        if (filter.Soulstoneable)
        {
            parameters.Add(("soulstoneable", "true"));
        }

        parameters.Add(("sort", sortBy));
        parameters.Add(("order", descending ? "desc" : "asc"));
        parameters.Add(("pageSize", PageSize.ToString(CultureInfo.InvariantCulture)));
        return string.Join(
            "&",
            parameters.Select(each => $"{each.Name}={Uri.EscapeDataString(each.Value)}"));
    }

    // Whatever goes wrong with the service (DNS, TLS, a timeout, a reset, a body too big), the game carries on
    // without it, so every failure ends as a status rather than an exception.
    private async Task<(CatalogueStatus Status, byte[] Body)> Send(HttpRequestMessage request, CancellationToken token)
    {
        try
        {
            using (request)
            using (var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token)
                .ConfigureAwait(false))
            {
                return response.StatusCode switch
                {
                    HttpStatusCode.OK => (CatalogueStatus.Ok,
                        await ReadCapped(response.Content, token).ConfigureAwait(false)),
                    HttpStatusCode.TooManyRequests => (CatalogueStatus.RateLimited, []),
                    _ => (CatalogueStatus.Unavailable, []),
                };
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return (CatalogueStatus.Cancelled, []);
        }
        catch (Exception)
        {
            return (CatalogueStatus.Unavailable, []);
        }
    }

    private static async Task<byte[]> ReadCapped(HttpContent content, CancellationToken token)
    {
        if (content.Headers.ContentLength > MostResponseBytes)
        {
            throw new InvalidDataException("The catalogue's response is too big.");
        }

        using var stream = await content.ReadAsStreamAsync(token).ConfigureAwait(false);
        using var body = new MemoryStream();
        var chunk = new byte[81920];
        int readBytes;
        while ((readBytes = await stream.ReadAsync(chunk, token).ConfigureAwait(false)) > 0)
        {
            if (body.Length + readBytes > MostResponseBytes)
            {
                throw new InvalidDataException("The catalogue's response is too big.");
            }

            body.Write(chunk, 0, readBytes);
        }

        return body.ToArray();
    }

    private static TModel? Parse<TModel>(byte[] body) where TModel : class
    {
        try
        {
            return JsonSerializer.Deserialize<TModel>(body, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static CatalogueRow? Row(RowModel? row, DateTimeOffset now)
    {
        if (row is not { Name: { } name, Versions: { } versions })
        {
            return null;
        }

        var safe = versions
            .Select(version => CatalogueRecordCheck.Checked(version, now))
            .OfType<SeenItem>()
            .Where(version => version.Name == name)
            .ToList();
        return safe.Count > 0 ? new CatalogueRow(name, row.MoreVersions, safe) : null;
    }

    private static string StatParameter(StatFilter stat) =>
        stat.Most is { } most
            ? string.Create(CultureInfo.InvariantCulture, $"{stat.Stat}:{stat.Least}:{most}")
            : stat.Least is { } least
                ? string.Create(CultureInfo.InvariantCulture, $"{stat.Stat}:{least}")
                : stat.Stat;

    private static byte[] Gzipped(byte[] json)
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal))
        {
            gzip.Write(json);
        }

        return compressed.ToArray();
    }

    private sealed record UploadModel(IReadOnlyList<SeenItem> Items);

    private sealed record SearchModel(IReadOnlyList<RowModel?>? Rows, int Total);

    private sealed record RowModel(string? Name, bool MoreVersions, IReadOnlyList<SeenItem?>? Versions);

    private sealed record UploadResultModel(int Accepted, IReadOnlyList<JsonElement>? Rejected);
}
