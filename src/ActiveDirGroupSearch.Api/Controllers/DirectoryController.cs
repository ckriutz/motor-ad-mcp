using ActiveDirGroupSearch.Core;
using Microsoft.AspNetCore.Mvc;

namespace ActiveDirGroupSearch.Api.Controllers;

[ApiController]
[Route("api/directory")]
public sealed class DirectoryController : ControllerBase
{
    private readonly IActiveDirectoryQueryService _queryService;

    public DirectoryController(IActiveDirectoryQueryService queryService)
    {
        _queryService = queryService;
    }

    [HttpGet("managers/{managerId}/reports")]
    [ProducesResponseType(typeof(IReadOnlyList<DirectoryPerson>), StatusCodes.Status200OK)]
    public Task<IReadOnlyList<DirectoryPerson>> GetDirectReports(string managerId, CancellationToken cancellationToken) =>
        _queryService.GetDirectReportsAsync(managerId, cancellationToken);

    [HttpGet("users/{userId}/groups")]
    [ProducesResponseType(typeof(IReadOnlyList<DirectoryGroup>), StatusCodes.Status200OK)]
    public Task<IReadOnlyList<DirectoryGroup>> GetUserGroups(string userId, CancellationToken cancellationToken) =>
        _queryService.GetUserSecurityGroupsAsync(userId, cancellationToken);

    [HttpGet("coworkers")]
    [ProducesResponseType(typeof(IReadOnlyList<DirectoryPerson>), StatusCodes.Status200OK)]
    public Task<IReadOnlyList<DirectoryPerson>> GetCoworkers([FromQuery] string query, CancellationToken cancellationToken) =>
        _queryService.GetCoworkersAsync(query, cancellationToken);
}
