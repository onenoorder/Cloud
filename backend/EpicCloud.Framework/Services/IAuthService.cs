using EpicCloud.Framework.Dtos;

namespace EpicCloud.Framework.Services;

public interface IAuthService
{
    Task<AuthResultDto> RegisterAsync(RegisterDto request, CancellationToken cancellationToken);

    Task<AuthResultDto> LoginAsync(ICallerContext caller, LoginDto request, CancellationToken cancellationToken);

    Task<AuthResultDto> RefreshTokenAsync(ICallerContext caller, RefreshTokenDto request, CancellationToken cancellationToken);

    Task LogoutAsync(LogoutDto request, CancellationToken cancellationToken);

    Task ChangePasswordAsync(ICallerContext caller, ChangePasswordDto request, CancellationToken cancellationToken);

    Task<CurrentUserDto> GetCurrentUserAsync(ICallerContext caller, CancellationToken cancellationToken);
}
