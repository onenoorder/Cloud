using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Auth;
using EpicCloud.Services.Security;

namespace EpicCloud.Services.Admin;

public sealed class AdminAccessGuard(IUserRepository users) : IAdminAccessGuard
{
    public async Task EnsureAsync(ICallerContext caller, CancellationToken cancellationToken)
    {
        Guid adminId = caller.RequireUserId();
        EnsureAdminRole(caller);
        EnsureLocal(caller);
        EnsurePasswordChanged(await users.GetByIdAsync(adminId, cancellationToken));
    }

    public void EnsureLocalWhenAdmin(User user, ICallerContext caller)
    {
        if (user.IsAdmin)
        {
            EnsureLocal(caller);
        }
    }

    private static void EnsureAdminRole(ICallerContext caller)
    {
        if (caller.Role != UserRole.Admin)
        {
            throw new PermissionDeniedException("Administrator rights are required.");
        }
    }

    private static void EnsureLocal(ICallerContext caller)
    {
        if (!caller.IsLocalRequest)
        {
            throw AuthFailures.InvalidCredentials();
        }
    }

    private static void EnsurePasswordChanged(User admin)
    {
        if (admin.MustChangePassword)
        {
            throw new PermissionDeniedException(PermissionDeniedException.AdminPasswordChangeRequiredCode, "The default admin password must be changed first.");
        }
    }
}
