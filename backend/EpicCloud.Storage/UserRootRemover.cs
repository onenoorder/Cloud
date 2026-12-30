namespace EpicCloud.Storage;

/// <summary>Removes a user's directory and pending part files; the path guard allows only a direct child of the storage root.</summary>
public sealed class UserRootRemover(SafePathResolver paths, UploadPartStore uploads)
{
    public void Remove(Guid ownerId, IReadOnlyCollection<Guid> pendingSessionIds)
    {
        DeleteDirectory(paths.ResolveUserRoot(ownerId));
        foreach (Guid sessionId in pendingSessionIds)
        {
            uploads.Discard(sessionId);
        }
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, true);
        }
    }
}
