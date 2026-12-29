using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Services;
using Grpc.AspNetCore.Server;
using Grpc.Core;

namespace EpicCloud.Api.Security;

public interface IClientAddressResolver
{
    string Resolve(ServerCallContext context);
}
