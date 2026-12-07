using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using GdUnit4;
using TheLastGate.Items.Catalogue;
using TheLastGate.Items.Seen;
using TheLastGate.Net;
using static GdUnit4.Assertions;
using static TheLastGate.GodotTests.Items.Catalogue.CatalogueRecords;

namespace TheLastGate.GodotTests.Items.Catalogue;

[TestSuite]
public class CatalogueClientTests
{
    private static readonly ServerAddress Live = ServerAddress.Live;
    private static readonly ItemFilter Everything = new("", [], false, false);

    [TestCase]
    public void ServerId_JoinsTheHostAndPort() =>
        AssertThat(CatalogueClient.ServerId(Live)).IsEqual("tlg.abyss.codes_5555");

    [TestCase]
    public void SearchQuery_SendsTheFilterAndSort()
    {
        var filter = new ItemFilter(
            " pick axe ",
            [
                new StatFilter("Weapon Value", 5, null), new StatFilter("Armor Value", null, 9),
                new StatFilter("Agility", 1, 3),
            ],
            true,
            true);

        AssertThat(CatalogueClient.SearchQuery(filter, ItemQuery.ByLastSeen, true))
            .IsEqual(
                "q=pick%20axe&stat=Weapon%20Value%3A5&stat=Armor%20Value%3A%3A9&stat=Agility%3A1%3A3"
                + "&enchantable=true&soulstoneable=true&sort=Last%20seen&order=desc&pageSize=200");
    }

    [TestCase]
    public void SearchQuery_LeavesOutAnEmptyNameAndUncheckedFilters() =>
        AssertThat(CatalogueClient.SearchQuery(Everything, ItemQuery.ByName, false))
            .IsEqual("sort=Name&order=asc&pageSize=200");

    [TestCase]
    public void SearchQuery_CutsTheNameAndStatFiltersToTheServiceLimits()
    {
        var filter = new ItemFilter(
            new string('a', 150),
            Enumerable.Repeat(new StatFilter("Agility", null, null), 20).ToList(),
            false,
            false);

        var query = CatalogueClient.SearchQuery(filter, ItemQuery.ByName, false);

        AssertThat(query).StartsWith($"q={new string('a', CatalogueClient.MostSearchText)}&");
        AssertThat(query.Split('&').Count(part => part.StartsWith("stat=", StringComparison.Ordinal)))
            .IsEqual(CatalogueClient.MostStatFilters);
    }

    [TestCase]
    public async Task Search_AsksTheServersItemsAndReadsTheRows()
    {
        var handler = new FakeHandler(_ => Json(RowsJson(PickAxe)));
        using var client = Client(handler);

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(handler.Requests[0].RequestUri!.AbsolutePath)
            .IsEqual("/v1/servers/tlg.abyss.codes_5555/items");
        AssertThat(result.Status).IsEqual(CatalogueStatus.Ok);
        AssertThat(result.Total).IsEqual(1);
        AssertThat(result.Rows[0].Name).IsEqual("Pick-Axe");
        AssertThat(result.Rows[0].Versions[0].Stats[0].Passive).IsEqual(5);
    }

    [TestCase]
    public async Task Search_DropsRowsWithNoSafeVersionLeft()
    {
        using var client = Client(
            new FakeHandler(_ => Json("""{"rows":[null,{"name":"A","versions":[null]}],"total":2}""")));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Rows).IsEmpty();
    }

    [TestCase]
    public async Task Search_KeepsTheSafeVersionsOfARow()
    {
        var forged = PickAxe with { Description = "Changed after keying." };
        using var client = Client(new FakeHandler(_ => Json(RowsJson(PickAxe, forged))));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Rows[0].Versions.Select(version => version.Key).ToList()).ContainsExactly(PickAxe.Key);
    }

    [TestCase]
    public async Task Search_DropsVersionsFiledUnderAnotherName()
    {
        var json = RowsJson(PickAxe)
            .Replace("\"name\":\"Pick-Axe\",\"moreVersions\"", "\"name\":\"Axe\",\"moreVersions\"");
        using var client = Client(new FakeHandler(_ => Json(json)));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Rows).IsEmpty();
    }

    [TestCase]
    public async Task Search_IsRateLimitedOnA429()
    {
        using var client = Client(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests)));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Status).IsEqual(CatalogueStatus.RateLimited);
    }

    [TestCase]
    public async Task Search_IsUnavailableWhenTheServiceErrors()
    {
        using var client = Client(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Status).IsEqual(CatalogueStatus.Unavailable);
        AssertThat(result.Rows).IsEmpty();
    }

    [TestCase]
    public async Task Search_IsUnavailableWhenTheConnectionFails()
    {
        using var client = Client(new FakeHandler(_ => throw new HttpRequestException("no route")));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Status).IsEqual(CatalogueStatus.Unavailable);
    }

    [TestCase]
    public async Task Search_IsUnavailableWhenTheServiceTimesOut()
    {
        using var client = Client(new FakeHandler(_ => throw new TaskCanceledException("timed out")));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Status).IsEqual(CatalogueStatus.Unavailable);
    }

    [TestCase]
    public async Task Search_IsUnavailableForJsonItCannotRead()
    {
        using var client = Client(new FakeHandler(_ => Json("""{"rows":"not a list""")));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Status).IsEqual(CatalogueStatus.Unavailable);
    }

    [TestCase]
    public async Task Search_IsUnavailableForAResponseOverTheSizeLimit()
    {
        var tooBig = new string(' ', CatalogueClient.MostResponseBytes) + RowsJson(PickAxe);
        using var client = Client(
            new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes(tooBig))) }));

        var result = await client.Search(Everything, ItemQuery.ByName, false, CancellationToken.None);

        AssertThat(result.Status).IsEqual(CatalogueStatus.Unavailable);
    }

    [TestCase]
    public async Task Search_IsCancelledWhenTheCallerCancels()
    {
        using var cancel = new CancellationTokenSource();
        using var client = Client(
            new FakeHandler(_ =>
            {
                cancel.Cancel();
                throw new TaskCanceledException();
            }));

        var result = await client.Search(Everything, ItemQuery.ByName, false, cancel.Token);

        AssertThat(result.Status).IsEqual(CatalogueStatus.Cancelled);
    }

    [TestCase]
    public async Task Upload_PostsTheRecordsGzippedInTheSaveFormat()
    {
        var handler = new FakeHandler(_ => Json("""{"accepted":1,"rejected":[{"key":null,"reason":"malformed"}]}"""));
        using var client = Client(handler);

        var result = await client.Upload([Ramsay], CancellationToken.None);

        var request = handler.Requests[0];
        AssertThat(request.Method).IsEqual(HttpMethod.Post);
        AssertThat(request.RequestUri!.AbsolutePath).IsEqual("/v1/servers/tlg.abyss.codes_5555/seen-items");
        AssertThat(handler.Encodings[0]).ContainsExactly("gzip");
        var body = JsonNode.Parse(Gunzipped(handler.Bodies[0]))!;
        AssertThat(body["version"]!.GetValue<int>()).IsEqual(1);
        AssertThat(body["data"]!["items"]![0]!["name"]!.GetValue<string>()).IsEqual("The Ramsay");
        AssertThat(result).IsEqual(new CatalogueUpload(CatalogueStatus.Ok, 1, 1));
    }

    [TestCase]
    public async Task Upload_SendsNothingAboutThePlayer()
    {
        var handler = new FakeHandler(_ => Json("""{"accepted":1,"rejected":[]}"""));
        using var client = Client(handler);

        await client.Upload([Ramsay], CancellationToken.None);

        AssertThat(handler.Requests[0].Headers.Select(header => header.Key).ToList())
            .ContainsExactlyInAnyOrder("User-Agent");
        AssertThat(handler.Requests[0].Headers.UserAgent.ToString()).IsEqual("TheLastGateClient/1");
    }

    [TestCase]
    public async Task Upload_IsUnavailableWhenTheConnectionFails()
    {
        using var client = Client(new FakeHandler(_ => throw new HttpRequestException("no route")));

        var result = await client.Upload([Ramsay], CancellationToken.None);

        AssertThat(result).IsEqual(new CatalogueUpload(CatalogueStatus.Unavailable, 0, 0));
    }

    private static CatalogueClient Client(FakeHandler handler) =>
        new(handler, CatalogueClient.LiveService, Live, new FixedClock(Now));

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static string Gunzipped(byte[] bytes)
    {
        using var gzip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        public List<byte[]> Bodies { get; } = [];

        public List<List<string>> Encodings { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Encodings.Add(request.Content?.Headers.ContentEncoding.ToList() ?? []);
            Bodies.Add(request.Content is { } content ? await content.ReadAsByteArrayAsync(cancellationToken) : []);
            return respond(request);
        }
    }
}
