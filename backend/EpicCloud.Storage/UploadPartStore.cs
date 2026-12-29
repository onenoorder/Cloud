using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Storage;

/// <summary>Manages temporary upload part files in .uploads and their atomic commit.</summary>
public sealed class UploadPartStore(
    SafePathResolver paths,
    FileSystemGuard guard,
    ReadStreamOpener opener,
    IContentHasher hasher)
{
    public async Task WriteChunkAsync(Guid sessionId, long offset, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        string path = PreparePartForAppend(sessionId, offset);
        await using FileStream stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous);
        await stream.WriteAsync(data, cancellationToken);
    }

    public async Task<string> ComputeHashAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await using FileStream stream = opener.Open(RequirePart(sessionId));
        byte[] hash = await hasher.Sha3_256Async(stream, cancellationToken);
        return Convert.ToHexStringLower(hash);
    }

    public void Commit(Guid sessionId, StorageLocation folder, string fileName)
    {
        string part = RequirePart(sessionId);
        File.Move(part, FreeTarget(folder, fileName));
    }

    private string FreeTarget(StorageLocation folder, string fileName)
    {
        guard.RequireDirectory(paths.ResolveFolder(folder));
        string target = paths.ResolveChild(folder, fileName);
        guard.RequireAbsent(target);
        return target;
    }

    public void Discard(Guid sessionId)
    {
        string path = paths.PartPath(sessionId);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string PreparePartForAppend(Guid sessionId, long offset)
    {
        string path = paths.PartPath(sessionId);
        Directory.CreateDirectory(paths.UploadsDirectory);
        RequireOffset(path, offset);
        return path;
    }

    private string RequirePart(Guid sessionId)
    {
        string path = paths.PartPath(sessionId);
        guard.RequireFile(path);
        return path;
    }

    private static void RequireOffset(string path, long offset)
    {
        if (CurrentLength(path) != offset)
        {
            throw new ConflictException("offset does not match upload length");
        }
    }

    private static long CurrentLength(string path) => File.Exists(path) ? new FileInfo(path).Length : 0;
}

