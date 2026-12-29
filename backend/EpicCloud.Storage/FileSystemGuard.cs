using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Storage;

/// <summary>Existence preconditions; messages never contain paths or names.</summary>
public sealed class FileSystemGuard
{
    public void RequireDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            throw new NotFoundException("folder not found");
        }
    }

    public void RequireFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new NotFoundException("file not found");
        }
    }

    public void RequireAbsent(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
        {
            throw new ConflictException("target already exists");
        }
    }
}
