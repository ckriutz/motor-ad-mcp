namespace ActiveDirGroupSearch.Core;

public interface IActiveDirectorySearchClient
{
    Task<IReadOnlyList<ActiveDirectoryEntry>> SearchAsync(
        string ldapFilter,
        IReadOnlyCollection<string> attributes,
        CancellationToken cancellationToken = default);
}
