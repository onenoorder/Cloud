namespace EpicCloud.Framework.Dtos;

public sealed record SetQuotaDto(Guid UserId, long QuotaBytes);
