using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Admin;

public sealed class AdminSeeder(IUserRepository users, IPasswordHasher hasher, ILogger<AdminSeeder> logger) : IAdminSeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        User? admin = await users.FindAdminAsync(cancellationToken) ?? await TryCreateAsync(cancellationToken);
        WarnWhileDefaultPasswordIsActive(admin);
    }

    private async Task<User?> TryCreateAsync(CancellationToken cancellationToken)
    {
        User? created = null;
        try { created = await users.RegisterAdminAsync(UserName.Create(AdminDefaults.UserName), hasher.Hash(AdminDefaults.Password), cancellationToken); }
        catch (ConflictException) { logger.LogError("A regular user named '{UserName}' blocks the admin account; rename or remove it.", AdminDefaults.UserName); }
        return created;
    }

    private void WarnWhileDefaultPasswordIsActive(User? admin)
    {
        if (admin?.MustChangePassword == true)
        {
            logger.LogWarning("The admin account still uses the default password; sign in on localhost and change it.");
        }
    }
}
