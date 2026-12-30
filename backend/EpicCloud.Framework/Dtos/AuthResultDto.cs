using EpicCloud.Framework.Security;

namespace EpicCloud.Framework.Dtos;

public sealed record AuthResultDto(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    string UserName,
    UserRole Role,
    bool StorageApproved,
    bool MustChangePassword);
