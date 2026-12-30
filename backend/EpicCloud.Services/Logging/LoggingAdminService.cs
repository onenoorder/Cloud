using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;

namespace EpicCloud.Services.Logging;

/// <summary>Audit log of every admin action: admin id, action, target user id and result.</summary>
public sealed class LoggingAdminService(IAdminService inner, IUseCaseLogger logger) : IAdminService
{
    public Task<IReadOnlyList<UserSummaryDto>> ListUsersAsync(ICallerContext caller, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "AdminListUsers"), () => inner.ListUsersAsync(caller, cancellationToken));

    public Task<UserSummaryDto> SetStorageAccessAsync(ICallerContext caller, SetStorageAccessDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "AdminSetStorageAccess", request.UserId), () => inner.SetStorageAccessAsync(caller, request, cancellationToken));

    public Task<UserSummaryDto> SetQuotaAsync(ICallerContext caller, SetQuotaDto request, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "AdminSetQuota", request.UserId), () => inner.SetQuotaAsync(caller, request, cancellationToken));

    public Task DeleteUserAsync(ICallerContext caller, Guid userId, CancellationToken cancellationToken) =>
        logger.RunAsync(UseCaseContext.For(caller, "AdminDeleteUser", userId), () => inner.DeleteUserAsync(caller, userId, cancellationToken));
}
