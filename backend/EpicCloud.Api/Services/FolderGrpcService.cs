using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Services;
using Grpc.Core;
using EpicCloud.Framework.Dtos;

namespace EpicCloud.Api.Services;

public sealed class FolderGrpcService(
    IFolderService folders,
    FolderMapper mapper,
    ICallerContextAccessor callers) : FolderService.FolderServiceBase
{
    public override async Task<Folder> GetRoot(Empty request, ServerCallContext context) =>
        mapper.ToMessage(await folders.GetRootAsync(callers.Get(context), context.CancellationToken));

    public override async Task<FolderContent> ListFolder(ListFolderRequest request, ServerCallContext context)
    {
        FolderContentDto dto = await folders.ListFolderAsync(callers.Get(context), mapper.ToFolderId(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<Folder> CreateFolder(CreateFolderRequest request, ServerCallContext context)
    {
        FolderDto dto = await folders.CreateFolderAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<Folder> RenameFolder(RenameFolderRequest request, ServerCallContext context)
    {
        FolderDto dto = await folders.RenameFolderAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<Folder> MoveFolder(MoveFolderRequest request, ServerCallContext context)
    {
        FolderDto dto = await folders.MoveFolderAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }

    public override async Task<Empty> DeleteFolder(DeleteFolderRequest request, ServerCallContext context)
    {
        await folders.DeleteFolderAsync(callers.Get(context), mapper.ToFolderId(request), context.CancellationToken);
        return new Empty();
    }

    public override async Task<Folder> EnsureFolderPath(EnsureFolderPathRequest request, ServerCallContext context)
    {
        FolderDto dto = await folders.EnsureFolderPathAsync(callers.Get(context), mapper.ToDto(request), context.CancellationToken);
        return mapper.ToMessage(dto);
    }
}
