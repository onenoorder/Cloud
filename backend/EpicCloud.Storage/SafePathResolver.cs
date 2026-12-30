using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;
using Microsoft.Extensions.Options;

namespace EpicCloud.Storage;

/// <summary>The only place that turns user-controlled names into physical paths (path traversal guard).</summary>
public sealed class SafePathResolver(
    IOptions<StorageOptions> options,
    PathContainment containment,
    ReparsePointGuard reparseGuard)
{
    public const string InvalidPath = "invalid path";

    private static readonly char[] ForbiddenChars = [.. Path.GetInvalidFileNameChars(), '/', '\\', ':'];

    private readonly string _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.Value.RootPath));

    public string RootPath => _root;

    public string UploadsDirectory => Path.Combine(_root, ".uploads");

    public string Resolve(Guid ownerId, IEnumerable<string> names)
    {
        string userRoot = Path.Combine(_root, RequireGuid(ownerId));
        string full = Path.GetFullPath(Path.Combine([userRoot, .. names.Select(ValidateName)]));
        RequireInside(userRoot, full);
        reparseGuard.Reject(userRoot, full);
        return full;
    }

    public string ResolveFolder(StorageLocation location) => Resolve(location.OwnerId, location.FolderNames);

    /// <summary>The user's root directory; it must be exactly a direct child of the storage root.</summary>
    public string ResolveUserRoot(Guid ownerId)
    {
        string root = Resolve(ownerId, []);
        RequireDirectChildOfStorageRoot(root);
        return root;
    }

    public string ResolveChild(StorageLocation folder, string name) =>
        Resolve(folder.OwnerId, folder.FolderNames.Append(name));

    public string ResolveParent(StorageLocation location) =>
        Resolve(location.OwnerId, location.FolderNames.SkipLast(1));

    public string ResolveSibling(StorageLocation location, string newName) =>
        Resolve(location.OwnerId, location.FolderNames.SkipLast(1).Append(newName));

    public string PartPath(Guid sessionId)
    {
        string part = Path.Combine(UploadsDirectory, RequireGuid(sessionId) + ".part");
        reparseGuard.Reject(_root, UploadsDirectory);
        return part;
    }

    private void RequireDirectChildOfStorageRoot(string path)
    {
        if (!containment.IsEqual(Path.GetDirectoryName(path) ?? string.Empty, _root))
        {
            throw new ValidationException(InvalidPath);
        }
    }

    private void RequireInside(string userRoot, string full)
    {
        if (!containment.IsInsideOrEqual(userRoot, full))
        {
            throw new ValidationException(InvalidPath);
        }
    }

    private static string RequireGuid(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ValidationException(InvalidPath);
        }

        return id.ToString("D");
    }

    private static string ValidateName(string? name)
    {
        if (IsInvalidName(name))
        {
            throw new ValidationException(InvalidPath);
        }

        return name!;
    }

    private static bool IsInvalidName(string? name) =>
        string.IsNullOrWhiteSpace(name) || IsDotName(name) || HasForbiddenShape(name);

    private static bool IsDotName(string name) => name is "." or "..";

    private static bool HasForbiddenShape(string name) =>
        name.IndexOfAny(ForbiddenChars) >= 0 || name.Length > 255 || name.EndsWith('.') || name.EndsWith(' ');
}
