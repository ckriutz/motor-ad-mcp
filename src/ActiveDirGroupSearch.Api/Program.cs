using ActiveDirGroupSearch.Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

builder.Services
    .AddOptions<ActiveDirectoryOptions>()
    .Bind(builder.Configuration.GetSection(ActiveDirectoryOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(
        options => !string.Equals(options.BindPassword, "SET-VIA-USER-SECRETS-OR-ENVIRONMENT", StringComparison.Ordinal),
        "Set ActiveDirectory:BindPassword with a real secret or environment override before running the API.")
    .ValidateOnStart();

builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<ActiveDirectoryOptions>>().Value);
builder.Services.AddScoped<IActiveDirectorySearchClient, LdapActiveDirectorySearchClient>();
builder.Services.AddScoped<IActiveDirectoryQueryService, ActiveDirectoryQueryService>();

var app = builder.Build();

app.UseExceptionHandler(handlerApp =>
{
    handlerApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var (statusCode, title) = exception switch
        {
            DirectoryEntryNotFoundException => (StatusCodes.Status404NotFound, "Directory entry not found"),
            DirectoryEntryAmbiguousException => (StatusCodes.Status400BadRequest, "Directory query was ambiguous"),
            ActiveDirectoryConfigurationException => (StatusCodes.Status500InternalServerError, "Directory configuration is invalid"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            _ => (StatusCodes.Status500InternalServerError, "Directory query failed"),
        };

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception?.Message,
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new
{
    service = "ActiveDirGroupSearch.Api",
    endpoints = new[]
    {
        "/api/directory/managers/{managerId}/reports",
        "/api/directory/users/{userId}/groups",
        "/api/directory/coworkers?query={nameOrUserId}",
    },
}));
app.MapControllers();

app.Run();

public partial class Program;
