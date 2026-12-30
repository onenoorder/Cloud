namespace EpicCloud.Services.Admin;

public interface IAdminSeeder
{
    /// <summary>Creates the admin with the default password when no admin exists; warns while the default is active.</summary>
    Task SeedAsync(CancellationToken cancellationToken);
}
