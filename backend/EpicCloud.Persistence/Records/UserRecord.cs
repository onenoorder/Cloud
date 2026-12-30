using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Framework.Security;
namespace EpicCloud.Persistence.Records;

public sealed class UserRecord
{
    public Guid Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string UserNameNormalized { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public Guid? RootFolderId { get; set; }

    public long QuotaBytes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int FailedLoginCount { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    public UserRole Role { get; set; }

    public bool StorageApproved { get; set; }

    public bool MustChangePassword { get; set; }
}
