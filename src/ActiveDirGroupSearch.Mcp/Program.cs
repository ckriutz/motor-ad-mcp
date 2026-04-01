using ActiveDirGroupSearch.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "HH:mm:ss ";
});

builder.Services
    .AddOptions<ActiveDirectoryOptions>()
    .Bind(builder.Configuration.GetSection(ActiveDirectoryOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(
        options => !string.Equals(options.BindPassword, "SET-VIA-USER-SECRETS-OR-ENVIRONMENT", StringComparison.Ordinal),
        "Set ActiveDirectory:BindPassword with a real secret or environment override before running the MCP server.")
    .ValidateOnStart();

builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<ActiveDirectoryOptions>>().Value);
builder.Services.AddSingleton<IActiveDirectorySearchClient, LdapActiveDirectorySearchClient>();
builder.Services.AddSingleton<IActiveDirectoryQueryService, ActiveDirectoryQueryService>();

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

app.MapMcp();

await app.RunAsync();
