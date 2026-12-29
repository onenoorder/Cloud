using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Services.Tests.Support;

public sealed class UserBuilder
{
    private int failedLogins;
    private DateTimeOffset? lockedUntil;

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

    public User Build() =>
        User.Restore(Guid.NewGuid(), UserName.Create("alice"), "stored-hash", Guid.NewGuid(), 1024, FixedClock.Default, failedLogins, lockedUntil);
}
