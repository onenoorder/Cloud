using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;

namespace EpicCloud.Domain.Folders;

internal sealed record FolderMove(Folder Folder, StorageLocation Source, StorageLocation TargetParent);
