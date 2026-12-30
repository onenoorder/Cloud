using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.Security;

/// <summary>
/// A request is local when the Host header is a configured local host, every X-Forwarded-For address is a loopback
/// address and X-Forwarded-Host (if present) is a local host as well.
/// </summary>
public sealed class LocalRequestDetector(IOptions<AdminOptions> options) : ILocalRequestDetector
{
    private const string ForwardedForHeader = "X-Forwarded-For";
    private const string ForwardedHostHeader = "X-Forwarded-Host";

    public bool IsLocal(HttpContext context) =>
        IsLocalHost(context.Request.Host.Value ?? string.Empty) && AreLoopbackAddresses(context) && AreLocalForwardedHosts(context);

    private bool AreLocalForwardedHosts(HttpContext context) =>
        Values(context, ForwardedHostHeader).All(IsLocalHost);

    private static bool AreLoopbackAddresses(HttpContext context) =>
        Values(context, ForwardedForHeader).All(IsLoopbackAddress);

    private bool IsLocalHost(string value) =>
        options.Value.EffectiveLocalHosts.Contains(new HostString(value).Host, StringComparer.OrdinalIgnoreCase);

    private static bool IsLoopbackAddress(string value) =>
        IPAddress.TryParse(value, out IPAddress? address) && IPAddress.IsLoopback(address);

    private static IEnumerable<string> Values(HttpContext context, string header) =>
        context.Request.Headers[header].SelectMany(value => (value ?? string.Empty).Split(',')).Select(part => part.Trim());
}
