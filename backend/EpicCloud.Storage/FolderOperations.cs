using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage;

public sealed class FolderOperations(SafePathResolver paths, FileSystemGuard guard, PathContainment containment)
{
    public void CreateUserRoot(Guid ownerId) => Directory.CreateDirectory(paths.Resolve(ownerId, []));

    public void Create(StorageLocation location)
    {
        RequireNotRoot(location);
        guard.RequireDirectory(paths.ResolveParent(location));
        string path = paths.ResolveFolder(location);
        guard.RequireAbsent(path);
        Directory.CreateDirectory(path);
    }

    public void Rename(StorageLocation location, string newName)
    {
        string source = ExistingFolder(location);
        string target = paths.ResolveSibling(location, newName);
        guard.RequireAbsent(target);
        Directory.Move(source, target);
    }

    public void Move(StorageLocation source, StorageLocation targetParent)
    {
        string sourcePath = ExistingFolder(source);
        RequireValidTargetParent(source, targetParent, sourcePath);
        string target = paths.ResolveChild(targetParent, source.FolderNames[^1]);
        guard.RequireAbsent(target);
        Directory.Move(sourcePath, target);
    }

    public void Delete(StorageLocation location) => Directory.Delete(ExistingFolder(location), true);

    private string ExistingFolder(StorageLocation location)
    {
        RequireNotRoot(location);
        string path = paths.ResolveFolder(location);
        guard.RequireDirectory(path);
        return path;
    }

    private void RequireValidTargetParent(StorageLocation source, StorageLocation targetParent, string sourcePath)
    {
        RequireSameOwner(source, targetParent);
        string parentPath = paths.ResolveFolder(targetParent);
        guard.RequireDirectory(parentPath);
        RequireNotInsideItself(sourcePath, parentPath);
    }

    private void RequireNotInsideItself(string sourcePath, string parentPath)
    {
        if (containment.IsInsideOrEqual(sourcePath, parentPath))
        {
            throw new ValidationException("cannot move a folder into itself");
        }
    }

    private static void RequireSameOwner(StorageLocation source, StorageLocation target)
    {
        if (source.OwnerId != target.OwnerId)
        {
            throw new ValidationException(SafePathResolver.InvalidPath);
        }
    }

    private static void RequireNotRoot(StorageLocation location)
    {
        if (location.FolderNames.Count == 0)
        {
            throw new ValidationException(SafePathResolver.InvalidPath);
        }
    }
}

