namespace EpicCloud.Domain.Contracts.Entities;

public sealed class RefreshToken
{
    private RefreshToken(Guid id, Guid userId, string tokenHash, DateTimeOffset expiresAt, DateTimeOffset? revokedAt)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        RevokedAt = revokedAt;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public string TokenHash { get; }

    public DateTimeOffset ExpiresAt { get; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public static RefreshToken Issue(Guid userId, string tokenHash, DateTimeOffset expiresAt) =>
        new(Guid.NewGuid(), userId, tokenHash, expiresAt, null);

    public static RefreshToken Restore(Guid id, Guid userId, string tokenHash, DateTimeOffset expiresAt, DateTimeOffset? revokedAt) =>
        new(id, userId, tokenHash, expiresAt, revokedAt);

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
