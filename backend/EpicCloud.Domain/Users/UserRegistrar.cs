using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Users;

/// <summary>Creates the user, its root folder record and the physical root directory together.</summary>
internal sealed class UserRegistrar(
    IUserGateway users,
    IFolderGateway folders,
    IFileStorageGateway storage,
    IClock clock,
    DomainOptions options,
    DomainTransactionRunner transactions)
{
    public async Task<User> RegisterAsync(UserName userName, string passwordHash, CancellationToken cancellationToken)
    {
        await EnsureUserNameFreeAsync(userName, cancellationToken);
        User user = User.Register(userName, passwordHash, Guid.NewGuid(), options.DefaultQuotaBytes, clock.UtcNow);
        await transactions.ExecuteAsync(() => PersistAsync(user, cancellationToken), cancellationToken);
        return user;
    }

    public async Task<User> RegisterAdminAsync(UserName userName, string passwordHash, CancellationToken cancellationToken)
    {
        await EnsureUserNameFreeAsync(userName, cancellationToken);
        User admin = User.CreateAdmin(userName, passwordHash, clock.UtcNow);
        await users.AddAsync(admin, cancellationToken);
        return admin;
    }

    private async Task EnsureUserNameFreeAsync(UserName userName, CancellationToken cancellationToken) =>
        EnsureNotTaken(await users.FindByUserNameAsync(userName, cancellationToken));

    private static void EnsureNotTaken(User? existing)
    {
        if (existing is not null)
        {
            throw new ConflictException("The user name is already taken.");
        }
    }

    private async Task PersistAsync(User user, CancellationToken cancellationToken)
    {
        await users.AddAsync(user, cancellationToken);
        await folders.AddAsync(Folder.Restore(user.RequireRootFolderId(), user.Id, null, ItemName.Create("root")), cancellationToken);
        await storage.CreateUserRootAsync(user.Id, cancellationToken);
    }
}
