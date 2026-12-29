using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Tests.Support;

internal sealed class UserBuilder
{
    private long quotaBytes = 1_000;
    private Guid? id;
    private Guid rootFolderId = Guid.NewGuid();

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

    public User Build() => User.Restore(
        id ?? Guid.NewGuid(), UserName.Create("alice"), "hash", rootFolderId, quotaBytes, TestClock.Now, 0, null);
}
