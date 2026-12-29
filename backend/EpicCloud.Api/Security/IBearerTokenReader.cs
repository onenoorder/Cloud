using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using Grpc.Core;

namespace EpicCloud.Api.Security;

public interface IBearerTokenReader
{
    /// <summary>Returns null when no authorization header exists, an empty string when it is not a bearer header.</summary>
    string? Read(Metadata headers);
}
