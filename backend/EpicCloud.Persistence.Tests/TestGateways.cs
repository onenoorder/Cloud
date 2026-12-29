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

public sealed class TestGateways
{
    public TestGateways(EpicCloudDbContext context)
    {
        Context = context;
        DatabaseGuard guard = new DatabaseGuard(context);
        Users = new UserGateway(context, guard, new UserMapper());
        Tokens = new RefreshTokenGateway(context, guard, new RefreshTokenMapper());
        Folders = new FolderGateway(context, guard, new FolderMapper());
        Files = new FileGateway(context, guard, new FileMapper());
        Sessions = new SessionGateway(context, guard, new UploadSessionMapper());
        Transactions = new TransactionGateway(context, guard);
    }

    public EpicCloudDbContext Context { get; }

    public UserGateway Users { get; }

    public RefreshTokenGateway Tokens { get; }

    public FolderGateway Folders { get; }

    public FileGateway Files { get; }

    public SessionGateway Sessions { get; }

    public TransactionGateway Transactions { get; }

    public async Task<(User User, Folder Root)> SeedOwnerAsync(string name = "alice")
    {
        Folder root = Folder.CreateRoot(Guid.NewGuid());
        User user = User.Register(UserName.Create(name), "hash", root.Id, 1000, TestData.Now);
        await Users.AddAsync(user, default);
        Folder ownedRoot = Folder.Restore(root.Id, user.Id, null, root.Name);
        await Folders.AddAsync(ownedRoot, default);
        return (user, ownedRoot);
    }
}
