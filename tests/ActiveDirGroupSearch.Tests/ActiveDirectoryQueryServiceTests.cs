using ActiveDirGroupSearch.Core;

namespace ActiveDirGroupSearch.Tests;

public sealed class ActiveDirectoryQueryServiceTests
{
    private static readonly ActiveDirectoryOptions Options = new()
    {
        Server = "ad.contoso.local",
        BindDn = "CN=test",
        BindPassword = "secret",
        BaseDn = "DC=contoso,DC=local",
    };

    [Fact]
    public async Task GetDirectReportsAsync_returns_sorted_direct_reports()
    {
        var searchClient = new FakeSearchClient((filter, _) =>
        {
            if (filter.Contains("(sAMAccountName=bobj)", StringComparison.Ordinal))
            {
                return
                [
                    User("CN=Bob Jones,OU=Users,DC=contoso,DC=local", "bobj", "Bob Jones", managerDn: null),
                ];
            }

            if (filter.Contains("(manager=CN=Bob Jones,OU=Users,DC=contoso,DC=local)", StringComparison.Ordinal))
            {
                return
                [
                    User("CN=Zoe Adams,OU=Users,DC=contoso,DC=local", "zadam", "Zoe Adams", "CN=Bob Jones,OU=Users,DC=contoso,DC=local"),
                    User("CN=Alice Smith,OU=Users,DC=contoso,DC=local", "asmith", "Alice Smith", "CN=Bob Jones,OU=Users,DC=contoso,DC=local"),
                ];
            }

            return [];
        });

        var service = new ActiveDirectoryQueryService(searchClient, Options);

        var reports = await service.GetDirectReportsAsync("bobj");

        Assert.Collection(
            reports,
            report => Assert.Equal("Alice Smith", report.DisplayName),
            report => Assert.Equal("Zoe Adams", report.DisplayName));
    }

    [Fact]
    public async Task GetUserSecurityGroupsAsync_returns_only_security_groups_from_member_of()
    {
        var searchClient = new FakeSearchClient((filter, _) =>
        {
            if (filter.Contains("(sAMAccountName=asmith)", StringComparison.Ordinal))
            {
                return
                [
                    new ActiveDirectoryEntry(
                        "CN=Alice Smith,OU=Users,DC=contoso,DC=local",
                        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["sAMAccountName"] = ["asmith"],
                            ["displayName"] = ["Alice Smith"],
                            ["memberOf"] =
                            [
                                "CN=Finance-Share,OU=Groups,DC=contoso,DC=local",
                                "CN=HR-Shared,OU=Groups,DC=contoso,DC=local",
                            ],
                        }),
                ];
            }

            if (filter.Contains("(objectCategory=group)", StringComparison.Ordinal))
            {
                return
                [
                    Group("CN=Finance-Share,OU=Groups,DC=contoso,DC=local", "Finance-Share"),
                    Group("CN=HR-Shared,OU=Groups,DC=contoso,DC=local", "HR-Shared"),
                ];
            }

            return [];
        });

        var service = new ActiveDirectoryQueryService(searchClient, Options);

        var groups = await service.GetUserSecurityGroupsAsync("asmith");

        Assert.Collection(
            groups,
            group => Assert.Equal("Finance-Share", group.Name),
            group => Assert.Equal("HR-Shared", group.Name));
    }

    [Fact]
    public async Task GetCoworkersAsync_resolves_by_display_name_and_excludes_subject_user()
    {
        var searchClient = new FakeSearchClient((filter, _) =>
        {
            if (filter.Contains("(sAMAccountName=Alice Smith)", StringComparison.Ordinal))
            {
                return [];
            }

            if (filter.Contains("(displayName=Alice Smith)", StringComparison.Ordinal))
            {
                return
                [
                    User("CN=Alice Smith,OU=Users,DC=contoso,DC=local", "asmith", "Alice Smith", "CN=Bob Jones,OU=Users,DC=contoso,DC=local"),
                ];
            }

            if (filter.Contains("(!(distinguishedName=CN=Alice Smith,OU=Users,DC=contoso,DC=local))", StringComparison.Ordinal))
            {
                return
                [
                    User("CN=Zoe Adams,OU=Users,DC=contoso,DC=local", "zadam", "Zoe Adams", "CN=Bob Jones,OU=Users,DC=contoso,DC=local"),
                ];
            }

            return [];
        });

        var service = new ActiveDirectoryQueryService(searchClient, Options);

        var coworkers = await service.GetCoworkersAsync("Alice Smith");

        var coworker = Assert.Single(coworkers);
        Assert.Equal("zadam", coworker.Id);
    }

    [Fact]
    public async Task GetCoworkersAsync_throws_when_name_is_ambiguous()
    {
        var searchClient = new FakeSearchClient((filter, _) =>
        {
            if (filter.Contains("(displayName=Alex Lee)", StringComparison.Ordinal))
            {
                return
                [
                    User("CN=Alex Lee,OU=Sales,DC=contoso,DC=local", "alee1", "Alex Lee", "CN=Mgr,DC=contoso,DC=local"),
                    User("CN=Alex Lee,OU=Finance,DC=contoso,DC=local", "alee2", "Alex Lee", "CN=Mgr,DC=contoso,DC=local"),
                ];
            }

            return [];
        });

        var service = new ActiveDirectoryQueryService(searchClient, Options);

        await Assert.ThrowsAsync<DirectoryEntryAmbiguousException>(() => service.GetCoworkersAsync("Alex Lee"));
    }

    private static ActiveDirectoryEntry User(string dn, string id, string displayName, string? managerDn) =>
        new(
            dn,
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["sAMAccountName"] = [id],
                ["displayName"] = [displayName],
                ["mail"] = [$"{id}@contoso.local"],
                ["title"] = ["Analyst"],
                ["manager"] = managerDn is null ? [] : [managerDn],
            });

    private static ActiveDirectoryEntry Group(string dn, string name) =>
        new(
            dn,
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["cn"] = [name],
                ["sAMAccountName"] = [name],
                ["description"] = [$"{name} description"],
            });

    private sealed class FakeSearchClient : IActiveDirectorySearchClient
    {
        private readonly Func<string, IReadOnlyCollection<string>, IReadOnlyList<ActiveDirectoryEntry>> _handler;

        public FakeSearchClient(Func<string, IReadOnlyCollection<string>, IReadOnlyList<ActiveDirectoryEntry>> handler)
        {
            _handler = handler;
        }

        public Task<IReadOnlyList<ActiveDirectoryEntry>> SearchAsync(
            string ldapFilter,
            IReadOnlyCollection<string> attributes,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_handler(ldapFilter, attributes));
    }
}
