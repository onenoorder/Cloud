namespace EpicCloud.Domain.Contracts.Gateways;

/// <summary>Folder names of a folder below the user root; an empty list is the root itself.</summary>
public sealed record StorageLocation(Guid OwnerId, IReadOnlyList<string> FolderNames);
