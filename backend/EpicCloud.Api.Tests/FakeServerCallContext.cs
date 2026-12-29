using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;
using Grpc.Core;
using Microsoft.AspNetCore.Http;

namespace EpicCloud.Api.Tests;

public sealed class FakeServerCallContext : ServerCallContext
{
    private FakeServerCallContext(string method, Metadata headers, HttpContext? httpContext)
    {
        MethodCore = method;
        RequestHeadersCore = headers;
        UserStateCore = new Dictionary<object, object>();
        if (httpContext is not null) UserStateCore["__HttpContext"] = httpContext;
    }

    protected override string MethodCore { get; }

    protected override string HostCore => "localhost";

    protected override string PeerCore => "ipv4:127.0.0.1:1";

    protected override DateTime DeadlineCore => DateTime.MaxValue;

    protected override Metadata RequestHeadersCore { get; }

    protected override CancellationToken CancellationTokenCore => CancellationToken.None;

    protected override Metadata ResponseTrailersCore { get; } = [];

    protected override Status StatusCore { get; set; }

    protected override WriteOptions? WriteOptionsCore { get; set; }

    protected override AuthContext AuthContextCore => new(null, []);

    protected override IDictionary<object, object> UserStateCore { get; }

    public static FakeServerCallContext Create(string method = "/epiccloud.Test/Call", Metadata? headers = null, HttpContext? httpContext = null) =>
        new(method, headers ?? [], httpContext);

    protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) =>
        throw new StorageException("Not supported by the fake call context.");

    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
}
