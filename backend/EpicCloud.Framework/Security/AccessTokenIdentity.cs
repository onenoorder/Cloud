namespace EpicCloud.Framework.Security;

public sealed record AccessTokenIdentity(Guid UserId, UserRole Role);
