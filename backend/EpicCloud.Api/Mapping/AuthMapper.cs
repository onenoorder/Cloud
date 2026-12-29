using EpicCloud.Api.Errors;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using Google.Protobuf.WellKnownTypes;

namespace EpicCloud.Api.Mapping;

public sealed class AuthMapper
{
    public RegisterDto ToDto(RegisterRequest request) => new(request.UserName, request.Password);

    public LoginDto ToDto(LoginRequest request, string clientAddress) =>
        new(request.UserName, request.Password, clientAddress);

    public RefreshTokenDto ToDto(RefreshTokenRequest request) => new(request.RefreshToken);

    public LogoutDto ToDto(LogoutRequest request) => new(request.RefreshToken);

    public ChangePasswordDto ToDto(ChangePasswordRequest request) =>
        new(request.CurrentPassword, request.NewPassword);

    public AuthResponse ToMessage(AuthResultDto dto) => new()
    {
        AccessToken = dto.AccessToken,
        RefreshToken = dto.RefreshToken,
        AccessTokenExpiresAt = Timestamp.FromDateTimeOffset(dto.AccessTokenExpiresAt),
        UserName = dto.UserName,
    };
}
