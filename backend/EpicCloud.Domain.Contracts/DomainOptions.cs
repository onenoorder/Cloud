namespace EpicCloud.Domain.Contracts;

/// <summary>Configurable domain settings; bound from configuration by the Host.</summary>
public sealed record DomainOptions
{
    public long DefaultQuotaBytes { get; init; } = 10L * 1024 * 1024 * 1024;

    public int ChunkSizeBytes { get; init; } = 8 * 1024 * 1024;

    public TimeSpan UploadSessionLifetime { get; init; } = TimeSpan.FromHours(24);

    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(30);

    public int MaxPathSegments { get; init; } = 32;

    public int MaxFolderDepth { get; init; } = 64;
}
