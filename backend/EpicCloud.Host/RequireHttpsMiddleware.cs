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

/// <summary>
/// Rejects requests that did not arrive over HTTPS at the reverse proxy (X-Forwarded-Proto).
/// Local requests (plan.md §10.2, e.g. http://localhost:8080 on the docker host) never passed a proxy and are exempt.
/// </summary>
public sealed class RequireHttpsMiddleware(RequestDelegate next, TransportOptions options, ILocalRequestDetector localRequests)
{
    private static readonly PathString HealthPath = new("/health");

    public Task InvokeAsync(HttpContext context) =>
        IsAllowed(context) ? next(context) : Reject(context);

    private bool IsAllowed(HttpContext context) =>
        !options.RequireHttps || IsHealthProbe(context) || IsForwardedAsHttps(context) || localRequests.IsLocal(context);

    private static bool IsHealthProbe(HttpContext context) => context.Request.Path.StartsWithSegments(HealthPath);

    private static bool IsForwardedAsHttps(HttpContext context) =>
        string.Equals(context.Request.Headers["X-Forwarded-Proto"].FirstOrDefault(), "https", StringComparison.OrdinalIgnoreCase);

    private static Task Reject(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return Task.CompletedTask;
    }
}
