using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage;

/// <summary>Rejects symlinks and junctions on the way from a path up to a root; links are never followed.</summary>
public sealed class ReparsePointGuard(PathContainment containment)
{
    public void Reject(string root, string path)
    {
        for (string? current = path; IsWithin(root, current); current = Path.GetDirectoryName(current))
        {
            RejectIfLink(current!);
        }
    }

    private bool IsWithin(string root, string? current) =>
        current is not null && containment.IsInsideOrEqual(root, current);

    private static void RejectIfLink(string path)
    {
        if (IsLink(path))
        {
            throw new ValidationException(SafePathResolver.InvalidPath);
        }
    }

    private static bool IsLink(string path) =>
        (File.Exists(path) || Directory.Exists(path)) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
}

