using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
namespace EpicCloud.Api;

public sealed class ApiOptions
{
    public const string SectionName = "Api";

    public int MaxReceiveMessageSize { get; set; } = 10 * 1024 * 1024;

    public int DownloadChunkSize { get; set; } = 64 * 1024;

    public RateLimitOptions RateLimit { get; set; } = new();
}
