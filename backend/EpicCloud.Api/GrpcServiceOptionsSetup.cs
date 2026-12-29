using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Grpc.AspNetCore.Server;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api;

public sealed class GrpcServiceOptionsSetup(IOptions<ApiOptions> options) : IConfigureOptions<GrpcServiceOptions>
{
    public void Configure(GrpcServiceOptions grpcOptions) =>
        grpcOptions.MaxReceiveMessageSize = options.Value.MaxReceiveMessageSize;
}
