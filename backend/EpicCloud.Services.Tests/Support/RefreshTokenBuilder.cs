using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Services.Tests.Support;

public sealed class RefreshTokenBuilder
{
    private DateTimeOffset expiresAt = FixedClock.Default.AddDays(1);
    private DateTimeOffset? revokedAt;

    public RefreshTokenBuilder ExpiringAt(DateTimeOffset value)
    {
        expiresAt = value;
        return this;
    }

    public RefreshTokenBuilder RevokedAt(DateTimeOffset value)
    {
        revokedAt = value;
        return this;
    }

    public RefreshToken Build() =>
        RefreshToken.Restore(Guid.NewGuid(), Guid.NewGuid(), "token-hash", expiresAt, revokedAt);
}
