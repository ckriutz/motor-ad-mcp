using System.Net;
using System.Net.Http.Json;
using ActiveDirGroupSearch.Core;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ActiveDirGroupSearch.Tests;

public sealed class DirectoryApiTests : IClassFixture<DirectoryApiTests.DirectoryApiFactory>
{
    private readonly DirectoryApiFactory _factory;

    public DirectoryApiTests(DirectoryApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Coworkers_endpoint_returns_expected_people()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/directory/coworkers?query=asmith");

        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<List<DirectoryPerson>>();

        var coworker = Assert.Single(payload!);
        Assert.Equal("zadam", coworker.Id);
    }

    [Fact]
    public async Task Direct_reports_endpoint_returns_not_found_for_unknown_manager()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/directory/managers/missing/reports");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public sealed class DirectoryApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, configBuilder) =>
            {
                configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [$"{ActiveDirectoryOptions.SectionName}:Server"] = "ad.contoso.local",
                    [$"{ActiveDirectoryOptions.SectionName}:BindDn"] = "CN=test",
                    [$"{ActiveDirectoryOptions.SectionName}:BindPassword"] = "secret",
                    [$"{ActiveDirectoryOptions.SectionName}:BaseDn"] = "DC=contoso,DC=local",
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IActiveDirectorySearchClient>();
                services.RemoveAll<IActiveDirectoryQueryService>();
                services.AddSingleton<IActiveDirectoryQueryService>(new StubQueryService());
            });
        }
    }

    private sealed class StubQueryService : IActiveDirectoryQueryService
    {
        public Task<IReadOnlyList<DirectoryPerson>> GetDirectReportsAsync(string managerId, CancellationToken cancellationToken = default)
        {
            if (string.Equals(managerId, "missing", StringComparison.OrdinalIgnoreCase))
            {
                throw new DirectoryEntryNotFoundException(managerId);
            }

            return Task.FromResult<IReadOnlyList<DirectoryPerson>>(
            [
                new DirectoryPerson("asmith", "Alice Smith", "CN=Alice Smith,DC=contoso,DC=local", "asmith@contoso.local", "Analyst", "CN=Bob Jones,DC=contoso,DC=local"),
            ]);
        }

        public Task<IReadOnlyList<DirectoryGroup>> GetUserSecurityGroupsAsync(string userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryGroup>>(
            [
                new DirectoryGroup("Finance-Share", "CN=Finance-Share,DC=contoso,DC=local", "Finance-Share", "Finance share access"),
            ]);

        public Task<IReadOnlyList<DirectoryPerson>> GetCoworkersAsync(string userIdOrName, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DirectoryPerson>>(
            [
                new DirectoryPerson("zadam", "Zoe Adams", "CN=Zoe Adams,DC=contoso,DC=local", "zadam@contoso.local", "Analyst", "CN=Bob Jones,DC=contoso,DC=local"),
            ]);
    }
}
