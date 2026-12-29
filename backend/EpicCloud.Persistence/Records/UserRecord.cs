using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
namespace EpicCloud.Persistence.Records;

public sealed class UserRecord
{
    public Guid Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string UserNameNormalized { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public Guid RootFolderId { get; set; }

    public long QuotaBytes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int FailedLoginCount { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }
}
