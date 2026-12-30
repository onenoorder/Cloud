using EpicCloud.Api.Errors;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using Google.Protobuf.WellKnownTypes;
using DomainRole = EpicCloud.Framework.Security.UserRole;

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
        Role = ToMessage(dto.Role),
        StorageApproved = dto.StorageApproved,
        MustChangePassword = dto.MustChangePassword,
    };

    public CurrentUser ToMessage(CurrentUserDto dto) => new()
    {
        UserName = dto.UserName,
        Role = ToMessage(dto.Role),
        StorageApproved = dto.StorageApproved,
        MustChangePassword = dto.MustChangePassword,
    };

    private static UserRole ToMessage(DomainRole role) =>
        role == DomainRole.Admin ? UserRole.Admin : UserRole.User;
}
