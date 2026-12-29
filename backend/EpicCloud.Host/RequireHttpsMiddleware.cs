using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
namespace EpicCloud.Host;

/// <summary>Rejects requests that did not arrive over HTTPS at the reverse proxy (X-Forwarded-Proto).</summary>
public sealed class RequireHttpsMiddleware(RequestDelegate next, TransportOptions options)
{
    private const string HealthPath = "/health";

    public Task InvokeAsync(HttpContext context) =>
        IsAllowed(context) ? next(context) : Reject(context);

    private bool IsAllowed(HttpContext context) =>
        !options.RequireHttps || context.Request.Path == HealthPath || IsForwardedAsHttps(context);

    private static bool IsForwardedAsHttps(HttpContext context) =>
        string.Equals(context.Request.Headers["X-Forwarded-Proto"].FirstOrDefault(), "https", StringComparison.OrdinalIgnoreCase);

    private static Task Reject(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return Task.CompletedTask;
    }
}
