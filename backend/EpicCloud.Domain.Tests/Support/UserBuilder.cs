using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Tests.Support;

internal sealed class UserBuilder
{
    private long quotaBytes = 1_000;
    private Guid? id;
    private Guid rootFolderId = Guid.NewGuid();
    private UserRole role = UserRole.User;
    private bool storageApproved = true;

    public UserBuilder WithId(Guid value)
    {
        id = value;
        return this;
    }

    public UserBuilder WithQuota(long value)
    {
        quotaBytes = value;
        return this;
    }

    public UserBuilder WithRootFolder(Guid value)
    {
        rootFolderId = value;
        return this;
    }

    public UserBuilder AsAdmin()
    {
        role = UserRole.Admin;
        return this;
    }

    public UserBuilder Unapproved()
    {
        storageApproved = false;
        return this;
    }

    public User Build() => User.Restore(
        new UserProfile(id ?? Guid.NewGuid(), UserName.Create("alice"), role == UserRole.Admin ? null : rootFolderId, quotaBytes, role),
        "hash",
        TestClock.Now,
        new UserAccess(storageApproved, false),
        LoginAttempts.None);
}
