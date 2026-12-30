namespace EpicCloud.Services.Admin;

public interface IAdminPasswordResetter
{
    /// <summary>Resets the admin password to the default, forces a change and revokes the admin's refresh tokens.</summary>
    Task ResetAsync(CancellationToken cancellationToken);
}
