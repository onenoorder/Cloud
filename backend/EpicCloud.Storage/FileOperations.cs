using EpicCloud.Domain.Contracts.Gateways;

namespace EpicCloud.Storage;

public sealed class FileOperations(SafePathResolver paths, FileSystemGuard guard, ReadStreamOpener opener)
{
    public Stream OpenRead(StorageLocation folder, string fileName)
    {
        string path = paths.ResolveChild(folder, fileName);
        guard.RequireFile(path);
        return opener.Open(path);
    }

    public void Rename(StorageLocation folder, string fileName, string newName)
    {
        string source = ExistingFile(folder, fileName);
        string target = paths.ResolveChild(folder, newName);
        guard.RequireAbsent(target);
        File.Move(source, target);
    }

    public void Move(StorageLocation folder, string fileName, StorageLocation targetFolder)
    {
        string source = ExistingFile(folder, fileName);
        guard.RequireDirectory(paths.ResolveFolder(targetFolder));
        string target = paths.ResolveChild(targetFolder, fileName);
        guard.RequireAbsent(target);
        File.Move(source, target);
    }

    public void Delete(StorageLocation folder, string fileName) => File.Delete(ExistingFile(folder, fileName));

    private string ExistingFile(StorageLocation folder, string fileName)
    {
        string path = paths.ResolveChild(folder, fileName);
        guard.RequireFile(path);
        return path;
    }
}
