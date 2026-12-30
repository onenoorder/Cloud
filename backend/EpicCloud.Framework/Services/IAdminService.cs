using EpicCloud.Framework.Dtos;

namespace EpicCloud.Framework.Services;

/// <summary>Every call requires role Admin, a local request and a changed default password.</summary>
public interface IAdminService
{
    Task<IReadOnlyList<UserSummaryDto>> ListUsersAsync(ICallerContext caller, CancellationToken cancellationToken);

    Task<UserSummaryDto> SetStorageAccessAsync(ICallerContext caller, SetStorageAccessDto request, CancellationToken cancellationToken);

    Task<UserSummaryDto> SetQuotaAsync(ICallerContext caller, SetQuotaDto request, CancellationToken cancellationToken);

    Task DeleteUserAsync(ICallerContext caller, Guid userId, CancellationToken cancellationToken);
}
