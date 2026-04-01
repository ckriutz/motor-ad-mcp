# ActiveDirGroupSearchTool

`ActiveDirGroupSearchTool` is a simple .NET proof of concept for exposing read-only Active Directory lookups through both a REST API and an MCP server.

The project is aimed at onboarding workflows where a new employee needs access to shared drives that are governed by AD security groups. Instead of writing entitlements back to AD, this POC only answers the lookup questions an operator or AI agent needs to reason about likely access patterns.

## What it does

The shared core service exposes three read-only operations:

- direct reports for a manager
- security groups for a user
- coworkers who report to the same manager

Those operations are then surfaced through:

- `src\ActiveDirGroupSearch.Api` for HTTP access
- `src\ActiveDirGroupSearch.Mcp` for MCP tool access

## Solution layout

- `src\ActiveDirGroupSearch.Core` contains configuration, LDAP client code, and the shared query service
- `src\ActiveDirGroupSearch.Api` hosts the REST API
- `src\ActiveDirGroupSearch.Mcp` hosts the MCP server over stdio
- `tests\ActiveDirGroupSearch.Tests` contains unit and API tests

## Configuration

Both hosts read configuration from the `ActiveDirectory` section.

Example settings:

```json
{
  "ActiveDirectory": {
    "Server": "ad.contoso.local",
    "Port": 389,
    "UseSsl": false,
    "BindDn": "CN=svc-directory-reader,OU=Service Accounts,DC=contoso,DC=local",
    "BindPassword": "SET-VIA-USER-SECRETS-OR-ENVIRONMENT",
    "BaseDn": "DC=contoso,DC=local",
    "UserIdAttribute": "sAMAccountName",
    "DisplayNameAttribute": "displayName",
    "EmailAttribute": "mail",
    "TitleAttribute": "title",
    "ManagerAttribute": "manager",
    "GroupMembershipAttribute": "memberOf",
    "GroupNameAttribute": "cn"
  }
}
```

Use a read-only AD service account. Do not keep the real bind password in source control. Prefer environment variables, user secrets, or your deployment secret store.

## Expected AD attributes

The POC assumes:

- users are resolved primarily by `sAMAccountName`
- a user's manager DN is available in the `manager` attribute
- group memberships are available in `memberOf`
- group names are available in `cn`

If your directory uses different attributes, update the configuration.

## API endpoints

- `GET /api/directory/managers/{managerId}/reports`
- `GET /api/directory/users/{userId}/groups`
- `GET /api/directory/coworkers?query={userIdOrName}`

Swagger is enabled in development.

## MCP tools

The MCP server exposes:

- `GetDirectReports`
- `GetUserSecurityGroups`
- `GetCoworkers`

This lets an AI agent combine the tools. For example:

1. resolve a new employee's manager
2. list that manager's direct reports or same-manager coworkers
3. inspect the coworkers' security groups
4. propose a candidate list of groups for a human to review

## Running locally

Restore, build, and test:

```powershell
dotnet restore
dotnet build ActiveDirGroupSearchTool.slnx
dotnet test ActiveDirGroupSearchTool.slnx
```

Run the API:

```powershell
dotnet run --project .\src\ActiveDirGroupSearch.Api
```

Run the MCP server:

```powershell
dotnet run --project .\src\ActiveDirGroupSearch.Mcp
```

## Limitations

- this is a read-only POC and does not change AD memberships
- coworker lookup by display name can be ambiguous
- nested group expansion is not implemented
- authorization, auditing, and production hardening are intentionally minimal for now
