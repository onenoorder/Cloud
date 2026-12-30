using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;

namespace EpicCloud.Domain.Folders;

internal sealed record PathCursor(Folder Folder, StorageLocation Location);
