using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Security;

namespace EpicCloud.Services.Tests.Support;

public sealed class UserBuilder
{
    private int failedLogins;
    private DateTimeOffset? lockedUntil;
    private UserRole role = UserRole.User;
    private bool storageApproved = true;
    private bool mustChangePassword;
    private string name = "alice";

    public UserBuilder WithFailedLogins(int count)
    {
        failedLogins = count;
        return this;
    }

    public UserBuilder LockedUntil(DateTimeOffset until)
    {
        lockedUntil = until;
        return this;
    }

    public UserBuilder Named(string value)
    {
        name = value;
        return this;
    }

    public UserBuilder Admin()
    {
        role = UserRole.Admin;
        return this;
    }

    public UserBuilder Unapproved()
    {
        storageApproved = false;
        return this;
    }

    public UserBuilder MustChangePassword()
    {
        mustChangePassword = true;
        return this;
    }

    public User Build() =>
        User.Restore(
            new UserProfile(Guid.NewGuid(), UserName.Create(name), role == UserRole.Admin ? null : Guid.NewGuid(), 1024, role),
            "stored-hash",
            FixedClock.Default,
            new UserAccess(storageApproved, mustChangePassword),
            new LoginAttempts(failedLogins, lockedUntil));
}
