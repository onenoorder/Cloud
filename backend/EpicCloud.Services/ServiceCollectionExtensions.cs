using EpicCloud.Framework.Services;
using EpicCloud.Services.Admin;
using EpicCloud.Services.Auth;
using EpicCloud.Services.Files;
using EpicCloud.Services.Folders;
using EpicCloud.Services.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Requires IPasswordHasher, ITokenService, IClock, DomainOptions, IPasswordPolicy and the repositories to be registered by the host.</summary>
    public static IServiceCollection AddServices(this IServiceCollection services) =>
        services
            .AddSingleton<ILoginTimingEqualizer, LoginTimingEqualizer>()
            .AddScoped<IAuthTokenIssuer, AuthTokenIssuer>()
            .AddScoped<ILoginAuthenticator, LoginAuthenticator>()
            .AddScoped<IAdminAccessGuard, AdminAccessGuard>()
            .AddScoped<IAdminSeeder, AdminSeeder>()
            .AddScoped<IAdminPasswordResetter, AdminPasswordResetter>()
            .AddLogged<IAdminService, AdminService, LoggingAdminService>()
            .AddLogged<IAuthService, AuthService, LoggingAuthService>()
            .AddLogged<IFolderService, FolderService, LoggingFolderService>()
            .AddLogged<IFileService, FileService, LoggingFileService>();

    private static IServiceCollection AddLogged<TService, TImplementation, TDecorator>(this IServiceCollection services)
        where TService : class
        where TImplementation : class, TService
        where TDecorator : class, TService =>
        services
            .AddScoped<TImplementation>()
            .AddScoped<TService>(provider => CreateDecorator<TImplementation, TDecorator>(provider));

    private static TDecorator CreateDecorator<TImplementation, TDecorator>(IServiceProvider provider)
        where TImplementation : notnull
        where TDecorator : class =>
        ActivatorUtilities.CreateInstance<TDecorator>(
            provider,
            provider.GetRequiredService<TImplementation>(),
            new UseCaseLogger(provider.GetRequiredService<ILogger<TDecorator>>()));
}
