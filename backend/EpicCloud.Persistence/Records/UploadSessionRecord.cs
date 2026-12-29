using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
namespace EpicCloud.Persistence.Records;

public sealed class UploadSessionRecord
{
    public Guid Id { get; set; }

    public Guid OwnerId { get; set; }

    public Guid TargetFolderId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long ExpectedSize { get; set; }

    public long ReceivedBytes { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}
