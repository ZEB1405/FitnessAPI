using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FitnessApi.Tests;

// xUnit creates a new instance per test, so every test starts with an empty database.
public sealed class WeightEntriesTests : IDisposable
{
    private const string Url = "/api/WeightEntries";

    private readonly FitnessApiFactory _factory = new();
    private readonly HttpClient _client;

    public WeightEntriesTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetAll_WhenEmpty_ReturnsEmptyList()
    {
        var entries = await GetJson(Url);

        Assert.Equal(0, entries.GetArrayLength());
    }

    [Fact]
    public async Task Create_ReturnsEntryThatCanBeRetrievedFromLocation()
    {
        var response = await Post(new { weight = 93.4, recordedAt = "2026-09-19T08:00:00Z", notes = "Morning" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var entry = await GetJson(response.Headers.Location!.ToString());
        Assert.Equal(93.4m, entry.GetProperty("weight").GetDecimal());
        Assert.Equal("Morning", entry.GetProperty("notes").GetString());
    }

    [Fact]
    public async Task Create_IgnoresClientSuppliedId()
    {
        var body = new { id = 50, weight = 80, recordedAt = "2026-09-19T08:00:00Z" };

        var first = await Post(body);
        var second = await Post(body);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(1, (await ReadJson(first)).GetProperty("id").GetInt32());
        Assert.Equal(2, (await ReadJson(second)).GetProperty("id").GetInt32());
    }

    [Theory]
    [InlineData("2026-09-19T08:00:00Z", "2026-09-19T08:00:00Z")]
    [InlineData("2026-09-19T08:00:00+02:00", "2026-09-19T06:00:00Z")]
    [InlineData("2026-09-19T20:00:00-05:00", "2026-09-20T01:00:00Z")]
    public async Task RecordedAt_IsReturnedInUtcOnCreateAndRead(string sent, string expected)
    {
        var response = await Post(new { weight = 80, recordedAt = sent });

        var created = await ReadJson(response);
        var read = await GetJson(response.Headers.Location!.ToString());
        Assert.Equal(expected, created.GetProperty("recordedAt").GetString());
        Assert.Equal(expected, read.GetProperty("recordedAt").GetString());
    }

    [Theory]
    [InlineData(14)]
    [InlineData(1)]
    [InlineData(-5)]
    public async Task Create_ComparesWithCurrentTimeUsingTheOffset(int offsetHours)
    {
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(offsetHours));

        var past = await Post(new { weight = 80, recordedAt = Format(now.AddMinutes(-5)) });
        var future = await Post(new { weight = 80, recordedAt = Format(now.AddMinutes(5)) });

        Assert.Equal(HttpStatusCode.Created, past.StatusCode);
        await AssertValidationError(future, "RecordedAt");
    }

    [Theory]
    [InlineData("2026-09-19T08:00:00Z", "2026-09-19 08:00:00")]
    [InlineData("2026-09-19T08:00:00+02:00", "2026-09-19 06:00:00")]
    [InlineData("2026-09-19T20:00:00-05:00", "2026-09-20 01:00:00")]
    public async Task Create_StoresRecordedAtInUtc(string sent, string expectedStored)
    {
        await Post(new { weight = 80, recordedAt = sent });

        Assert.Equal(expectedStored, Assert.Single(_factory.ReadStoredRecordedAt()));
    }

    [Theory]
    [InlineData("2026-09-19T08:00:00")]
    [InlineData("2026-09-19")]
    public async Task Create_WithoutOffset_ReturnsBadRequest(string recordedAt)
    {
        var response = await Post(new { weight = 80, recordedAt });

        await AssertValidationError(response, "RecordedAt");
    }

    [Fact]
    public async Task Create_WithoutRecordedAt_ReturnsBadRequest()
    {
        var response = await Post(new { weight = 80 });

        await AssertValidationError(response, "RecordedAt");
    }

    [Fact]
    public async Task Create_WithNullRecordedAt_ReturnsBadRequest()
    {
        var response = await Post(new { weight = 80, recordedAt = (string?)null });

        await AssertValidationError(response, "RecordedAt");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(601)]
    public async Task Create_WithWeightOutOfRange_ReturnsBadRequest(int weight)
    {
        var response = await Post(new { weight, recordedAt = "2026-09-19T08:00:00Z" });

        await AssertValidationError(response, "Weight");
    }

    [Fact]
    public async Task Update_ReplacesAllFieldsOfOnlyThatEntry()
    {
        await Post(new { weight = 80, recordedAt = "2026-09-19T08:00:00Z", notes = "First" });
        await Post(new { weight = 90, recordedAt = "2026-09-20T08:00:00Z", notes = "Second" });
        var other = (await GetJson($"{Url}/2")).GetRawText();

        var response = await Put(1, new { weight = 81.5, recordedAt = "2026-09-18T08:00:00Z", notes = "Corrected" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        foreach (var entry in new[] { await ReadJson(response), await GetJson($"{Url}/1") })
        {
            Assert.Equal(1, entry.GetProperty("id").GetInt32());
            Assert.Equal(81.5m, entry.GetProperty("weight").GetDecimal());
            Assert.Equal("2026-09-18T08:00:00Z", entry.GetProperty("recordedAt").GetString());
            Assert.Equal("Corrected", entry.GetProperty("notes").GetString());
        }
        Assert.Equal(other, (await GetJson($"{Url}/2")).GetRawText());
    }

    [Theory]
    [InlineData(2)] // Another entry's ID.
    [InlineData(50)] // An unused ID.
    public async Task Update_IgnoresClientSuppliedId(int bodyId)
    {
        await Post(new { weight = 80, recordedAt = "2026-09-19T08:00:00Z" });
        await Post(new { weight = 90, recordedAt = "2026-09-19T08:00:00Z" });

        var response = await Put(1, new { id = bodyId, weight = 81, recordedAt = "2026-09-19T08:00:00Z" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, (await ReadJson(response)).GetProperty("id").GetInt32());
        var entries = (await GetJson(Url)).EnumerateArray()
            .Select(e => (e.GetProperty("id").GetInt32(), e.GetProperty("weight").GetDecimal()))
            .Order();
        Assert.Equal([(1, 81m), (2, 90m)], entries);
    }

    [Fact]
    public async Task Update_WithoutNotes_ClearsThem()
    {
        await Post(new { weight = 80, recordedAt = "2026-09-19T08:00:00Z", notes = "Morning" });

        await Put(1, new { weight = 80, recordedAt = "2026-09-19T08:00:00Z" });

        Assert.Equal(JsonValueKind.Null, (await GetJson($"{Url}/1")).GetProperty("notes").ValueKind);
    }

    [Fact]
    public async Task Update_WhenMissing_ReturnsNotFoundAndCreatesNothing()
    {
        var response = await Put(999, new { id = 999, weight = 80, recordedAt = "2026-09-19T08:00:00Z" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, (await GetJson(Url)).GetArrayLength());
    }

    [Fact]
    public async Task Update_StoresAndReturnsRecordedAtInUtc()
    {
        await Post(new { weight = 80, recordedAt = "2026-09-19T08:00:00Z" });

        var response = await Put(1, new { weight = 80, recordedAt = "2026-09-19T20:00:00-05:00" });

        Assert.Equal("2026-09-20T01:00:00Z", (await ReadJson(response)).GetProperty("recordedAt").GetString());
        Assert.Equal("2026-09-20 01:00:00", Assert.Single(_factory.ReadStoredRecordedAt()));
    }

    [Theory]
    [InlineData(80, "2026-09-19T08:00:00", "RecordedAt")]
    [InlineData(80, "9999-01-01T00:00:00Z", "RecordedAt")]
    [InlineData(80, null, "RecordedAt")]
    [InlineData(0, "2026-09-19T08:00:00Z", "Weight")]
    [InlineData(601, "2026-09-19T08:00:00Z", "Weight")]
    public async Task Update_WithInvalidInput_ReturnsBadRequestAndChangesNothing(int weight, string? recordedAt, string field)
    {
        await Post(new { weight = 80, recordedAt = "2026-09-19T08:00:00Z", notes = "Morning" });
        var before = (await GetJson($"{Url}/1")).GetRawText();

        var response = await Put(1, new { weight, recordedAt });

        await AssertValidationError(response, field);
        Assert.Equal(before, (await GetJson($"{Url}/1")).GetRawText());
    }

    [Theory]
    [InlineData("asc", new[] { 1, 2, 3 })]
    [InlineData("DESC", new[] { 3, 2, 1 })]
    public async Task GetAll_SortsByInstantRegardlessOfOffset(string sort, int[] expectedWeights)
    {
        await Post(new { weight = 2, recordedAt = "2026-09-19T08:00:00Z" });
        await Post(new { weight = 3, recordedAt = "2026-09-19T07:00:00-05:00" });
        await Post(new { weight = 1, recordedAt = "2026-09-19T09:00:00+05:00" });

        var entries = await GetJson($"{Url}?sort={sort}");

        Assert.Equal(expectedWeights, entries.EnumerateArray().Select(e => (int)e.GetProperty("weight").GetDecimal()));
    }

    [Fact]
    public async Task GetAll_WithInvalidSort_ReturnsBadRequest()
    {
        var response = await _client.GetAsync($"{Url}?sort=sideways");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesEntry()
    {
        var location = (await Post(new { weight = 80, recordedAt = "2026-09-19T08:00:00Z" })).Headers.Location;

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(location)).StatusCode);
    }

    [Fact]
    public async Task GetAndDelete_WhenMissing_ReturnNotFound()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync($"{Url}/999")).StatusCode);
    }

    private Task<HttpResponseMessage> Post(object body) => _client.PostAsJsonAsync(Url, body);

    private Task<HttpResponseMessage> Put(int id, object body) => _client.PutAsJsonAsync($"{Url}/{id}", body);

    private Task<JsonElement> GetJson(string url) => _client.GetFromJsonAsync<JsonElement>(url);

    private static Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>();

    private static string Format(DateTimeOffset value) =>
        value.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);

    private static async Task AssertValidationError(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadJson(response);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }
}
