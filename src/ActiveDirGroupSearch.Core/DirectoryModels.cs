namespace ActiveDirGroupSearch.Core;

public sealed record DirectoryPerson(
    string Id,
    string DisplayName,
    string DistinguishedName,
    string? Email,
    string? Title,
    string? ManagerDistinguishedName);

public sealed record DirectoryGroup(
    string Name,
    string DistinguishedName,
    string? SamAccountName,
    string? Description);
