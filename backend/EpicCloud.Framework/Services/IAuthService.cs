using EpicCloud.Framework.Dtos;

namespace EpicCloud.Framework.Services;

public interface IAuthService
{
    Task<AuthResultDto> RegisterAsync(RegisterDto request, CancellationToken cancellationToken);

    Task<AuthResultDto> LoginAsync(LoginDto request, CancellationToken cancellationToken);

    Task<AuthResultDto> RefreshTokenAsync(RefreshTokenDto request, CancellationToken cancellationToken);

    Task LogoutAsync(LogoutDto request, CancellationToken cancellationToken);

    Task ChangePasswordAsync(ICallerContext caller, ChangePasswordDto request, CancellationToken cancellationToken);
}
