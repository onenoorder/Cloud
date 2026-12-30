using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Folders;

/// <summary>State of one get-or-create run; <see cref="Created"/> collects the directories made on disk, top-most first.</summary>
internal sealed record PathWalk(Guid OwnerId, FolderPath Path, List<StorageLocation> Created);
