using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Entities;

public sealed class User
{
    public const int LockoutThreshold = 5;
    public const int MaxLockoutMinutes = 15;

    private User(Guid id, UserName userName, string passwordHash, Guid rootFolderId, long quotaBytes, DateTimeOffset createdAt, int failedLoginCount, DateTimeOffset? lockedUntil)
    {
        Id = id;
        UserName = userName;
        PasswordHash = passwordHash;
        RootFolderId = rootFolderId;
        QuotaBytes = quotaBytes;
        CreatedAt = createdAt;
        FailedLoginCount = failedLoginCount;
        LockedUntil = lockedUntil;
    }

    public Guid Id { get; }

    public UserName UserName { get; }

    public string PasswordHash { get; private set; }

    public Guid RootFolderId { get; }

    public long QuotaBytes { get; }

    public DateTimeOffset CreatedAt { get; }

    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public static User Register(UserName userName, string passwordHash, Guid rootFolderId, long quotaBytes, DateTimeOffset now) =>
        new(Guid.NewGuid(), userName, passwordHash, rootFolderId, quotaBytes, now, 0, null);

    public static User Restore(Guid id, UserName userName, string passwordHash, Guid rootFolderId, long quotaBytes, DateTimeOffset createdAt, int failedLoginCount, DateTimeOffset? lockedUntil) =>
        new(id, userName, passwordHash, rootFolderId, quotaBytes, createdAt, failedLoginCount, lockedUntil);

    public bool IsLockedOut(DateTimeOffset now) => LockedUntil is { } until && until > now;

    public void RegisterFailedLogin(DateTimeOffset now)
    {
        FailedLoginCount++;
        LockedUntil = FailedLoginCount >= LockoutThreshold ? now.Add(LockoutDuration()) : LockedUntil;
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LockedUntil = null;
    }

    public void ChangePasswordHash(string newPasswordHash) => PasswordHash = newPasswordHash;

    private TimeSpan LockoutDuration() =>
        TimeSpan.FromMinutes(Math.Min(MaxLockoutMinutes, Math.Pow(2, Math.Min(FailedLoginCount - LockoutThreshold, 4))));
}
