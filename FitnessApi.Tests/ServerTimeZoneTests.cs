using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FitnessApi.Tests;

// The server time zone is process-wide, so these tests must not run alongside any others.
[CollectionDefinition(Name, DisableParallelization = true)]
public class ServerTimeZoneCollection
{
    public const string Name = "Server time zone";
}

[Collection(ServerTimeZoneCollection.Name)]
public sealed class ServerTimeZoneTests : IDisposable
{
    private readonly string? _originalTimeZone = Environment.GetEnvironmentVariable("TZ");

    public void Dispose() => SetServerTimeZone(_originalTimeZone);

    [TimeZoneTheory]
    [InlineData("UTC")]
    [InlineData("America/New_York")]
    [InlineData("Europe/Stockholm")]
    [InlineData("Asia/Tokyo")]
    public async Task EquivalentTimestamps_ProduceTheSameUtcResult(string serverTimeZone)
    {
        SetServerTimeZone(serverTimeZone);
        // Guards against the test silently running in the machine's own time zone.
        Assert.Equal(TimeZoneInfo.FindSystemTimeZoneById(serverTimeZone).BaseUtcOffset, TimeZoneInfo.Local.BaseUtcOffset);

        // Local clocks show 01:30 twice in New York, one hour apart, when daylight saving time ends.
        await AssertAllBecome("2025-11-02T05:30:00Z",
            "2025-11-02T05:30:00Z", "2025-11-02T01:30:00-04:00", "2025-11-02T06:30:00+01:00");
        await AssertAllBecome("2025-11-02T06:30:00Z",
            "2025-11-02T06:30:00Z", "2025-11-02T01:30:00-05:00", "2025-11-02T07:30:00+01:00");

        // The same happens at 02:30 in Stockholm.
        await AssertAllBecome("2025-10-26T00:30:00Z",
            "2025-10-26T00:30:00Z", "2025-10-26T02:30:00+02:00", "2025-10-25T20:30:00-04:00");
        await AssertAllBecome("2025-10-26T01:30:00Z",
            "2025-10-26T01:30:00Z", "2025-10-26T02:30:00+01:00", "2025-10-25T21:30:00-04:00");
    }

    private static async Task AssertAllBecome(string expectedUtc, params string[] equivalentTimestamps)
    {
        using var factory = new FitnessApiFactory();
        using var client = factory.CreateClient();

        foreach (var recordedAt in equivalentTimestamps)
        {
            var response = await client.PostAsJsonAsync("/api/WeightEntries", new { weight = 80, recordedAt });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var entries = await client.GetFromJsonAsync<JsonElement>("/api/WeightEntries");
        var expected = equivalentTimestamps.Select(_ => expectedUtc);
        Assert.Equal(expected, entries.EnumerateArray().Select(e => e.GetProperty("recordedAt").GetString()));

        var expectedStored = equivalentTimestamps.Select(_ => expectedUtc.Replace('T', ' ').TrimEnd('Z'));
        Assert.Equal(expectedStored, factory.ReadStoredRecordedAt());
    }

    private static void SetServerTimeZone(string? id)
    {
        Environment.SetEnvironmentVariable("TZ", id);
        TimeZoneInfo.ClearCachedData();
    }
}

/// <summary>
/// A theory that changes the process time zone through the TZ variable, which .NET ignores on Windows.
/// </summary>
public sealed class TimeZoneTheoryAttribute : TheoryAttribute
{
    public TimeZoneTheoryAttribute()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip = "The process time zone cannot be changed on Windows. Run on Linux, macOS or WSL.";
        }
    }
}
