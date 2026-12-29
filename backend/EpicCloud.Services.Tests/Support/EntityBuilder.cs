using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Services.Tests.Support;

public static class EntityBuilder
{
    public const string HashHex = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    public static Folder Root() => Folder.CreateRoot(Guid.NewGuid());

    public static Folder Child() => Folder.CreateChild(Guid.NewGuid(), Guid.NewGuid(), ItemName.Create("docs"));

    public static FileItem File() =>
        FileItem.Create(Guid.NewGuid(), Guid.NewGuid(), ItemName.Create("a.txt"), FileSize.Create(42), "text/plain", ContentHash.FromHex(HashHex), FixedClock.Default);

    public static UploadSession Session(long received = 0)
    {
        FileSize size = FileSize.Create(100);
        return UploadSession.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ItemName.Create("a.txt"), "text/plain", size, received, FixedClock.Default.AddDays(1));
    }
}
