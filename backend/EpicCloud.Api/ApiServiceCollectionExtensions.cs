using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Grpc.AspNetCore.Server;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api;

public static class ApiServiceCollectionExtensions
{
    /// <summary>Registers gRPC, interceptors (exception mapping, rate limit, auth), options and mappers.</summary>
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ApiOptions>(configuration.GetSection(ApiOptions.SectionName));
        services.Configure<AdminOptions>(configuration.GetSection(AdminOptions.SectionName));
        services.AddGrpc(options => AddInterceptors(options.Interceptors));
        services.AddSingleton<IConfigureOptions<GrpcServiceOptions>, GrpcServiceOptionsSetup>();
        return services.AddApiComponents();
    }

    private static void AddInterceptors(InterceptorCollection interceptors)
    {
        interceptors.Add<ExceptionMappingInterceptor>();
        interceptors.Add<LoginRateLimitInterceptor>();
        interceptors.Add<AuthInterceptor>();
    }

    private static IServiceCollection AddApiComponents(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ILoginRateLimiter, FixedWindowLoginRateLimiter>();
        services.AddSingleton<ICallerContextAccessor, CallerContextAccessor>();
        return services.AddApiHelpers();
    }

    private static IServiceCollection AddApiHelpers(this IServiceCollection services)
    {
        services.AddSingleton<IExceptionStatusMapper, ExceptionStatusMapper>();
        services.AddSingleton<IBearerTokenReader, BearerTokenReader>();
        services.AddSingleton<IClientAddressResolver, ClientAddressResolver>();
        services.AddSingleton<ILocalRequestDetector, LocalRequestDetector>();
        return services.AddApiMappers();
    }

    private static IServiceCollection AddApiMappers(this IServiceCollection services)
    {
        services.AddSingleton<IdParser>();
        services.AddSingleton<AuthMapper>();
        services.AddSingleton<FileMapper>();
        services.AddSingleton<FolderMapper>();
        services.AddSingleton<AdminMapper>();
        return services.AddSingleton<FileChunkStreamer>();
    }
}
