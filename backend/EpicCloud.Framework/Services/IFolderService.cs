using EpicCloud.Framework.Dtos;

namespace EpicCloud.Framework.Services;

public interface IFolderService
{
    Task<FolderDto> GetRootAsync(ICallerContext caller, CancellationToken cancellationToken);

    Task<FolderContentDto> ListFolderAsync(ICallerContext caller, Guid folderId, CancellationToken cancellationToken);

    Task<FolderDto> CreateFolderAsync(ICallerContext caller, CreateFolderDto request, CancellationToken cancellationToken);

    Task<FolderDto> RenameFolderAsync(ICallerContext caller, RenameFolderDto request, CancellationToken cancellationToken);

    Task<FolderDto> MoveFolderAsync(ICallerContext caller, MoveFolderDto request, CancellationToken cancellationToken);

    Task DeleteFolderAsync(ICallerContext caller, Guid folderId, CancellationToken cancellationToken);

    /// <summary>Get-or-create of a nested path below the parent; returns the deepest folder.</summary>
    Task<FolderDto> EnsureFolderPathAsync(ICallerContext caller, EnsureFolderPathDto request, CancellationToken cancellationToken);
}
