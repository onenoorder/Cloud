using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.RateLimiting;

public interface ILoginRateLimiter
{
    /// <summary>Counts an attempt for the key and returns false once the window limit is exceeded.</summary>
    bool TryAcquire(string key);

    /// <summary>Same as <see cref="TryAcquire(string)"/> with an explicit limit per window.</summary>
    bool TryAcquire(string key, int limit);
}
