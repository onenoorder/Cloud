using EpicCloud.Api.Grpc;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.Security;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Services;
using Grpc.Core;

namespace EpicCloud.Api.Services;

public sealed class AdminGrpcService(
    IAdminService admin,
    AdminMapper mapper,
    ICallerContextAccessor callers) : AdminService.AdminServiceBase
{
    public override async Task<UserList> ListUsers(Empty request, ServerCallContext context) =>
        mapper.ToMessage(await admin.ListUsersAsync(callers.Get(context), context.CancellationToken));

    public override async Task<UserSummary> SetStorageAccess(SetStorageAccessRequest request, ServerCallContext context)
    {
        UserSummaryDto dto = await admin.SetStorageAccessAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<UserSummary> SetQuota(SetQuotaRequest request, ServerCallContext context)
    {
        UserSummaryDto dto = await admin.SetQuotaAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<Empty> DeleteUser(DeleteUserRequest request, ServerCallContext context)
    {
        await admin.DeleteUserAsync(callers.Get(context), mapper.ToUserId(request), context.CancellationToken);
        return new Empty();
    }
}
