using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EpicCloud.Persistence.Tests;

public static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.FromHours(2));

    public static readonly string HashHex = new('a', 64);

    public static User NewUser(string name = "alice") =>
        User.Register(UserName.Create(name), "hash", Guid.NewGuid(), 1000, Now);

    public static User NewAdmin() =>
        User.CreateAdmin(UserName.Create("admin"), "admin-hash", Now);

    public static Folder NewFolder(Guid ownerId, Guid parentId, string name = "docs") =>
        Folder.CreateChild(ownerId, parentId, ItemName.Create(name));

    public static FileItem NewFile(Guid ownerId, Guid folderId, string name = "a.txt", long size = 10) =>
        FileItem.Create(ownerId, folderId, ItemName.Create(name), FileSize.Create(size), "text/plain", ContentHash.FromHex(HashHex), Now);

    public static UploadSession NewSession(Guid ownerId, Guid folderId, string name = "up.bin") =>
        UploadSession.Start(ownerId, folderId, ItemName.Create(name), "application/octet-stream", FileSize.Create(100), Now.AddHours(1));

    public static RefreshToken NewToken(Guid userId, string hash = "token-hash") =>
        RefreshToken.Issue(userId, hash, Now.AddDays(7));
}
