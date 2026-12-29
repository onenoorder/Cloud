using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Contracts.Repositories;

public sealed record FolderContent(Folder Folder, IReadOnlyList<Folder> Folders, IReadOnlyList<FileItem> Files);
