using System.ComponentModel;
using ActiveDirGroupSearch.Core;
using ModelContextProtocol.Server;

namespace ActiveDirGroupSearch.Mcp;

[McpServerToolType]
public sealed class DirectoryLookupTools
{
    private readonly IActiveDirectoryQueryService _queryService;

    public DirectoryLookupTools(IActiveDirectoryQueryService queryService)
    {
        _queryService = queryService;
    }

    [McpServerTool, Description("Returns the direct reports for a manager identified by sAMAccountName or the configured user ID attribute.")]
    public Task<IReadOnlyList<DirectoryPerson>> GetDirectReports(
        [Description("The manager's unique user ID, such as bobj.")] string managerId,
        CancellationToken cancellationToken) =>
        _queryService.GetDirectReportsAsync(managerId, cancellationToken);

    [McpServerTool, Description("Returns the read-only security groups for a user.")]
    public Task<IReadOnlyList<DirectoryGroup>> GetUserSecurityGroups(
        [Description("The employee's unique user ID, such as bobj.")] string userId,
        CancellationToken cancellationToken) =>
        _queryService.GetUserSecurityGroupsAsync(userId, cancellationToken);

    [McpServerTool, Description("Returns coworkers who report to the same manager as the provided user ID or person name.")]
    public Task<IReadOnlyList<DirectoryPerson>> GetCoworkers(
        [Description("A user ID or display name to resolve before returning peers under the same manager.")] string userIdOrName,
        CancellationToken cancellationToken) =>
        _queryService.GetCoworkersAsync(userIdOrName, cancellationToken);
}
