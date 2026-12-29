namespace EpicCloud.Framework.Security;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
