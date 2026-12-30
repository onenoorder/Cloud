using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace EpicCloud.Api;

public static class ApiEndpointRouteBuilderExtensions
{
    /// <summary>Maps the gRPC services with gRPC-Web support. The host must also call app.UseGrpcWeb().</summary>
    public static IEndpointRouteBuilder MapApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGrpcService<AuthGrpcService>().EnableGrpcWeb();
        endpoints.MapGrpcService<FolderGrpcService>().EnableGrpcWeb();
        endpoints.MapGrpcService<FileGrpcService>().EnableGrpcWeb();
        endpoints.MapGrpcService<AdminGrpcService>().EnableGrpcWeb();
        return endpoints;
    }
}
