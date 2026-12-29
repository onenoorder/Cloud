namespace EpicCloud.Framework.Dtos;

public sealed record AuthResultDto(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt, string UserName);
