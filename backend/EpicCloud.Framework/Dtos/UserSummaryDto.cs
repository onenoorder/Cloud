namespace EpicCloud.Framework.Dtos;

public sealed record UserSummaryDto(Guid Id, string UserName, bool StorageApproved, long UsedBytes, long QuotaBytes, DateTimeOffset CreatedAt);
