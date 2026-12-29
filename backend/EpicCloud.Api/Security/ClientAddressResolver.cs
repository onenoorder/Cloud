using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using Grpc.AspNetCore.Server;
using Grpc.Core;

namespace EpicCloud.Api.Security;

/// <summary>Uses the first X-Forwarded-For value (set by the reverse proxy), else the connection address.</summary>
public sealed class ClientAddressResolver : IClientAddressResolver
{
    private const string ForwardedHeader = "x-forwarded-for";
    private const string UnknownAddress = "unknown";

    public string Resolve(ServerCallContext context)
    {
        string forwarded = FirstForwardedAddress(context.RequestHeaders.GetValue(ForwardedHeader));
        return string.IsNullOrEmpty(forwarded) ? RemoteAddress(context) : forwarded;
    }

    private static string FirstForwardedAddress(string? header) =>
        header?.Split(',', 2)[0].Trim() ?? string.Empty;

    private static string RemoteAddress(ServerCallContext context) =>
        context.GetHttpContext().Connection.RemoteIpAddress?.ToString() ?? UnknownAddress;
}
