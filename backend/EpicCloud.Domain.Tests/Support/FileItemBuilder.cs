using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Tests.Support;

internal sealed class FileItemBuilder
{
    private Guid ownerId = Guid.NewGuid();
    private Guid folderId = Guid.NewGuid();
    private string name = "report.pdf";

    public FileItemBuilder InFolder(Guid owner, Guid folder)
    {
        ownerId = owner;
        folderId = folder;
        return this;
    }

    public FileItemBuilder Named(string value)
    {
        name = value;
        return this;
    }

    public FileItem Build() => FileItem.Restore(
        Guid.NewGuid(), ownerId, folderId, ItemName.Create(name), FileSize.Create(10), "application/pdf", TestHashes.Valid, TestClock.Now);
}
