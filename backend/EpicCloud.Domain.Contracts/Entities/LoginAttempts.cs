namespace EpicCloud.Domain.Contracts.Entities;

public sealed record LoginAttempts(int FailedLoginCount, DateTimeOffset? LockedUntil)
{
    public static LoginAttempts None { get; } = new(0, null);
}
