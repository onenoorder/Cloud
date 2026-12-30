using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Contracts.Entities;

public sealed class User
{
    public const int LockoutThreshold = 5;
    public const int MaxLockoutMinutes = 15;

    private User(UserProfile profile, string passwordHash, DateTimeOffset createdAt, UserAccess access, LoginAttempts attempts)
    {
        (Id, UserName, RootFolderId, QuotaBytes) = (profile.Id, profile.UserName, profile.RootFolderId, profile.QuotaBytes);
        (PasswordHash, CreatedAt, Role) = (passwordHash, createdAt, profile.Role);
        (StorageApproved, MustChangePassword) = (access.StorageApproved, access.MustChangePassword);
        (FailedLoginCount, LockedUntil) = (attempts.FailedLoginCount, attempts.LockedUntil);
    }

    public Guid Id { get; }

    public UserName UserName { get; }

    public string PasswordHash { get; private set; }

    /// <summary>Null for the admin account, which has no files.</summary>
    public Guid? RootFolderId { get; }

    public long QuotaBytes { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public UserRole Role { get; }

    public bool StorageApproved { get; private set; }

    public bool MustChangePassword { get; private set; }

    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public bool IsAdmin => Role == UserRole.Admin;

    public static User Register(UserName userName, string passwordHash, Guid rootFolderId, long quotaBytes, DateTimeOffset now) =>
        new(new UserProfile(Guid.NewGuid(), userName, rootFolderId, quotaBytes, UserRole.User), passwordHash, now, new UserAccess(false, false), LoginAttempts.None);

    /// <summary>The built-in admin: no root folder, no quota, must change the password at the first login.</summary>
    public static User CreateAdmin(UserName userName, string passwordHash, DateTimeOffset now) =>
        new(new UserProfile(Guid.NewGuid(), userName, null, 0, UserRole.Admin), passwordHash, now, new UserAccess(false, true), LoginAttempts.None);

    public static User Restore(UserProfile profile, string passwordHash, DateTimeOffset createdAt, UserAccess access, LoginAttempts attempts) =>
        new(profile, passwordHash, createdAt, access, attempts);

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

    public void ChangePasswordHash(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
        MustChangePassword = false;
    }

    /// <summary>Used by the admin password reset: forces a new password change and clears the lockout.</summary>
    public void ResetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
        MustChangePassword = true;
        RegisterSuccessfulLogin();
    }

    public void SetStorageApproved(bool approved)
    {
        EnsureNotAdmin();
        StorageApproved = approved;
    }

    public void SetQuota(long quotaBytes)
    {
        EnsureNotAdmin();
        QuotaBytes = FileSize.Create(quotaBytes).Bytes;
    }

    public void EnsureCanStore()
    {
        if (!StorageApproved)
        {
            throw new PermissionDeniedException(PermissionDeniedException.StorageNotApprovedCode, "Storage access has not been approved by the administrator.");
        }
    }

    public void EnsureDeletable() => EnsureNotAdmin();

    public Guid RequireRootFolderId() => RootFolderId ?? throw new NotFoundException("Folder not found.");

    private void EnsureNotAdmin()
    {
        if (IsAdmin)
        {
            throw new PermissionDeniedException("The admin account cannot be changed or removed.");
        }
    }

    private TimeSpan LockoutDuration() =>
        TimeSpan.FromMinutes(Math.Min(MaxLockoutMinutes, Math.Pow(2, Math.Min(FailedLoginCount - LockoutThreshold, 4))));
}
