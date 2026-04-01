namespace ActiveDirGroupSearch.Core;

public sealed class ActiveDirectoryQueryService : IActiveDirectoryQueryService
{
    private const string UserObjectFilter = "(&(objectCategory=person)(objectClass=user)";
    private const string SecurityGroupBitMask = "2147483648";
    private readonly IActiveDirectorySearchClient _searchClient;
    private readonly ActiveDirectoryOptions _options;

    public ActiveDirectoryQueryService(IActiveDirectorySearchClient searchClient, ActiveDirectoryOptions options)
    {
        _searchClient = searchClient;
        _options = options;
    }

    public async Task<IReadOnlyList<DirectoryPerson>> GetDirectReportsAsync(string managerId, CancellationToken cancellationToken = default)
    {
        var manager = await ResolveByUserIdAsync(managerId, cancellationToken);
        var filter =
            $"{UserObjectFilter}({_options.ManagerAttribute}={LdapFilter.Escape(manager.DistinguishedName)}))";

        var reports = await _searchClient.SearchAsync(filter, GetUserAttributes(), cancellationToken);
        return reports
            .Select(MapPerson)
            .OrderBy(person => person.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<IReadOnlyList<DirectoryGroup>> GetUserSecurityGroupsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await ResolveByUserIdAsync(userId, cancellationToken);
        var groupDns = user
            .GetValues(_options.GroupMembershipAttribute)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (groupDns.Length == 0)
        {
            return [];
        }

        var distinguishedNameFilter = string.Concat(
            groupDns.Select(dn => $"(distinguishedName={LdapFilter.Escape(dn)})"));
        var filter =
            $"(&(objectCategory=group)(objectClass=group)(|{distinguishedNameFilter})(groupType:1.2.840.113556.1.4.803:={SecurityGroupBitMask}))";

        var groups = await _searchClient.SearchAsync(
            filter,
            ["distinguishedName", _options.GroupNameAttribute, "sAMAccountName", "description"],
            cancellationToken);

        return groups
            .Select(MapGroup)
            .OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<IReadOnlyList<DirectoryPerson>> GetCoworkersAsync(string userIdOrName, CancellationToken cancellationToken = default)
    {
        var user = await ResolveByUserIdOrNameAsync(userIdOrName, cancellationToken);

        if (string.IsNullOrWhiteSpace(user.GetSingleValue(_options.ManagerAttribute)))
        {
            return [];
        }

        var managerDistinguishedName = user.GetSingleValue(_options.ManagerAttribute)!;
        var filter =
            $"{UserObjectFilter}({_options.ManagerAttribute}={LdapFilter.Escape(managerDistinguishedName)})(!(distinguishedName={LdapFilter.Escape(user.DistinguishedName)})))";

        var coworkers = await _searchClient.SearchAsync(filter, GetUserAttributes(), cancellationToken);
        return coworkers
            .Select(MapPerson)
            .OrderBy(person => person.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private async Task<ActiveDirectoryEntry> ResolveByUserIdAsync(string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("A user ID is required.", nameof(userId));
        }

        var results = await _searchClient.SearchAsync(
            $"{UserObjectFilter}({_options.UserIdAttribute}={LdapFilter.Escape(userId)}))",
            GetUserAttributes(),
            cancellationToken);

        return EnsureSingleMatch(userId, results);
    }

    private async Task<ActiveDirectoryEntry> ResolveByUserIdOrNameAsync(string userIdOrName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userIdOrName))
        {
            throw new ArgumentException("A user name or user ID is required.", nameof(userIdOrName));
        }

        var exactIdMatches = await _searchClient.SearchAsync(
            $"{UserObjectFilter}({_options.UserIdAttribute}={LdapFilter.Escape(userIdOrName)}))",
            GetUserAttributes(),
            cancellationToken);

        if (exactIdMatches.Count == 1)
        {
            return exactIdMatches[0];
        }

        if (exactIdMatches.Count > 1)
        {
            return EnsureSingleMatch(userIdOrName, exactIdMatches);
        }

        var escapedQuery = LdapFilter.Escape(userIdOrName);
        var displayNameMatches = await _searchClient.SearchAsync(
            $"{UserObjectFilter}(|({_options.DisplayNameAttribute}={escapedQuery})(name={escapedQuery})({_options.DisplayNameAttribute}=*{escapedQuery}*)(name=*{escapedQuery}*)))",
            GetUserAttributes(),
            cancellationToken);

        return EnsureSingleMatch(userIdOrName, displayNameMatches);
    }

    private ActiveDirectoryEntry EnsureSingleMatch(string query, IReadOnlyList<ActiveDirectoryEntry> entries)
    {
        return entries.Count switch
        {
            0 => throw new DirectoryEntryNotFoundException(query),
            1 => entries[0],
            _ => throw new DirectoryEntryAmbiguousException(query, entries.Select(entry => entry.DistinguishedName).ToArray()),
        };
    }

    private string[] GetUserAttributes() =>
    [
        "distinguishedName",
        _options.UserIdAttribute,
        _options.DisplayNameAttribute,
        _options.EmailAttribute,
        _options.TitleAttribute,
        _options.ManagerAttribute,
        _options.GroupMembershipAttribute,
    ];

    private DirectoryPerson MapPerson(ActiveDirectoryEntry entry)
    {
        var id = entry.GetSingleValue(_options.UserIdAttribute) ?? entry.DistinguishedName;
        var displayName = entry.GetSingleValue(_options.DisplayNameAttribute) ?? id;
        return new DirectoryPerson(
            id,
            displayName,
            entry.DistinguishedName,
            entry.GetSingleValue(_options.EmailAttribute),
            entry.GetSingleValue(_options.TitleAttribute),
            entry.GetSingleValue(_options.ManagerAttribute));
    }

    private DirectoryGroup MapGroup(ActiveDirectoryEntry entry)
    {
        var name = entry.GetSingleValue(_options.GroupNameAttribute) ?? entry.DistinguishedName;
        return new DirectoryGroup(
            name,
            entry.DistinguishedName,
            entry.GetSingleValue("sAMAccountName"),
            entry.GetSingleValue("description"));
    }
}
