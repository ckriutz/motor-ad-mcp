namespace ActiveDirGroupSearch.Core;

public interface IActiveDirectoryQueryService
{
    Task<IReadOnlyList<DirectoryPerson>> GetDirectReportsAsync(string managerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DirectoryGroup>> GetUserSecurityGroupsAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DirectoryPerson>> GetCoworkersAsync(string userIdOrName, CancellationToken cancellationToken = default);
}
