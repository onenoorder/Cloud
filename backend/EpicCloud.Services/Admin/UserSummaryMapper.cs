using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Dtos;

namespace EpicCloud.Services.Admin;

public static class UserSummaryMapper
{
    public static UserSummaryDto ToDto(UserUsage usage) =>
        new(usage.User.Id, usage.User.UserName.Value, usage.User.StorageApproved, usage.UsedBytes, usage.User.QuotaBytes, usage.User.CreatedAt);
}
