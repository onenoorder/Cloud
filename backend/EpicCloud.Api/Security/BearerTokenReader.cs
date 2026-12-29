using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using Grpc.Core;

namespace EpicCloud.Api.Security;

public sealed class BearerTokenReader : IBearerTokenReader
{
    private const string HeaderName = "authorization";
    private const string Prefix = "Bearer ";

    public string? Read(Metadata headers)
    {
        string? header = headers.GetValue(HeaderName);
        return header is null ? null : ExtractToken(header);
    }

    private static string ExtractToken(string header) =>
        header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? header[Prefix.Length..].Trim() : string.Empty;
}
