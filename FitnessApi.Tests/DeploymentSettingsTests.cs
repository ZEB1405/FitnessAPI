using System.Net;
using FitnessApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessApi.Tests;

public class DeploymentSettingsTests
{
    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Staging", HttpStatusCode.NotFound)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task Swagger_IsOnlyAvailableInDevelopment(string environment, HttpStatusCode expected)
    {
        using var root = new FitnessApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = factory.CreateClient();

        Assert.Equal(expected, (await client.GetAsync("/swagger/index.html")).StatusCode);
        Assert.Equal(expected, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/WeightEntries")).StatusCode);
    }

    [Theory]
    [InlineData("", "Data Source=weighttracker.db")]
    [InlineData("Data Source=/data/custom.db", "Data Source=/data/custom.db")]
    public void ConnectionString_ComesFromConfigurationWithADefault(string configured, string expected)
    {
        // Uses the app's own database registration. The connection is never opened, so no file is created.
        using var root = new WebApplicationFactory<Program>();
        using var factory = root.WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:WeightTracker", configured));
        using var scope = factory.Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<WeightTrackerContext>();

        Assert.Equal(expected, context.Database.GetConnectionString());
    }
}
