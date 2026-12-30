using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
namespace EpicCloud.Api;

public sealed class RateLimitOptions
{
    public const string SectionName = "Api:RateLimit";

    public int LoginAttempts { get; set; } = 10;

    public int AdminCalls { get; set; } = 60;

    public int WindowSeconds { get; set; } = 60;

    public TimeSpan Window => TimeSpan.FromSeconds(WindowSeconds);
}
