using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;

namespace EpicCloud.Services.Admin;

public sealed class AdminService(IAdminAccessGuard access, IUserRepository users) : IAdminService
{
    public async Task<IReadOnlyList<UserSummaryDto>> ListUsersAsync(ICallerContext caller, CancellationToken cancellationToken)
    {
        await access.EnsureAsync(caller, cancellationToken);
        return (await users.ListAsync(cancellationToken)).Select(UserSummaryMapper.ToDto).ToList();
    }

    public async Task<UserSummaryDto> SetStorageAccessAsync(ICallerContext caller, SetStorageAccessDto request, CancellationToken cancellationToken)
    {
        await access.EnsureAsync(caller, cancellationToken);
        return UserSummaryMapper.ToDto(await users.SetStorageAccessAsync(request.UserId, request.Approved, cancellationToken));
    }

    public async Task<UserSummaryDto> SetQuotaAsync(ICallerContext caller, SetQuotaDto request, CancellationToken cancellationToken)
    {
        await access.EnsureAsync(caller, cancellationToken);
        return UserSummaryMapper.ToDto(await users.SetQuotaAsync(request.UserId, request.QuotaBytes, cancellationToken));
    }

    public async Task DeleteUserAsync(ICallerContext caller, Guid userId, CancellationToken cancellationToken)
    {
        await access.EnsureAsync(caller, cancellationToken);
        await users.DeleteAsync(userId, cancellationToken);
    }
}
