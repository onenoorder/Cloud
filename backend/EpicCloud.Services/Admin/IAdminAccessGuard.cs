using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Framework.Services;

namespace EpicCloud.Services.Admin;

public interface IAdminAccessGuard
{
    /// <summary>Requires role Admin, a local request and a changed default password.</summary>
    Task EnsureAsync(ICallerContext caller, CancellationToken cancellationToken);

    /// <summary>An admin is only served for local requests; remote calls look like an invalid token.</summary>
    void EnsureLocalWhenAdmin(User user, ICallerContext caller);
}
