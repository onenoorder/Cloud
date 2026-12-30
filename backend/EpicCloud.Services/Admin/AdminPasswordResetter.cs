using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Admin;

public sealed class AdminPasswordResetter(
    IUserRepository users,
    IPasswordHasher hasher,
    IAdminSeeder seeder,
    ILogger<AdminPasswordResetter> logger) : IAdminPasswordResetter
{
    public async Task ResetAsync(CancellationToken cancellationToken) =>
        await ResetOrSeedAsync(await users.FindAdminAsync(cancellationToken), cancellationToken);

    private Task ResetOrSeedAsync(User? admin, CancellationToken cancellationToken) =>
        admin is null ? seeder.SeedAsync(cancellationToken) : ResetExistingAsync(admin, cancellationToken);

    private async Task ResetExistingAsync(User admin, CancellationToken cancellationToken)
    {
        admin.ResetPasswordHash(hasher.Hash(AdminDefaults.Password));
        await users.UpdateAsync(admin, cancellationToken);
        await users.RevokeAllRefreshTokensAsync(admin.Id, cancellationToken);
        logger.LogWarning("The admin password was reset to the default; it must be changed at the next login.");
    }
}
