using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;

namespace EpicCloud.Services.Logging;

public sealed class LoggingAuthService(IAuthService inner, IUseCaseLogger logger) : IAuthService
{
    public Task<AuthResultDto> RegisterAsync(RegisterDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.Anonymous("Register"), () => inner.RegisterAsync(request, cancellationToken));

    public Task<AuthResultDto> LoginAsync(ICallerContext caller, LoginDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.Anonymous("Login"), () => inner.LoginAsync(caller, request, cancellationToken));

    public Task<AuthResultDto> RefreshTokenAsync(ICallerContext caller, RefreshTokenDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.Anonymous("RefreshToken"), () => inner.RefreshTokenAsync(caller, request, cancellationToken));

    public Task LogoutAsync(LogoutDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.Anonymous("Logout"), () => inner.LogoutAsync(request, cancellationToken));

    public Task ChangePasswordAsync(ICallerContext caller, ChangePasswordDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "ChangePassword"), () => inner.ChangePasswordAsync(caller, request, cancellationToken));

    public Task<CurrentUserDto> GetCurrentUserAsync(ICallerContext caller, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "GetCurrentUser"), () => inner.GetCurrentUserAsync(caller, cancellationToken));
}
