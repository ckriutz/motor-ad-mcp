using System.ComponentModel.DataAnnotations;

namespace ActiveDirGroupSearch.Core;

public sealed class ActiveDirectoryOptions
{
    public const string SectionName = "ActiveDirectory";

    [Required]
    public string Server { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 389;

    public bool UseSsl { get; init; }

    [Required]
    public string BindDn { get; init; } = string.Empty;

    [Required]
    public string BindPassword { get; init; } = string.Empty;

    [Required]
    public string BaseDn { get; init; } = string.Empty;

    [Required]
    public string UserIdAttribute { get; init; } = "sAMAccountName";

    [Required]
    public string DisplayNameAttribute { get; init; } = "displayName";

    [Required]
    public string EmailAttribute { get; init; } = "mail";

    [Required]
    public string TitleAttribute { get; init; } = "title";

    [Required]
    public string ManagerAttribute { get; init; } = "manager";

    [Required]
    public string GroupMembershipAttribute { get; init; } = "memberOf";

    [Required]
    public string GroupNameAttribute { get; init; } = "cn";

    [Range(1, 300)]
    public int SearchTimeoutSeconds { get; init; } = 15;

    [Range(1, 300)]
    public int ConnectTimeoutSeconds { get; init; } = 5;
}
