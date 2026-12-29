namespace EpicCloud.Storage;

public sealed class ReadStreamOpener
{
    public FileStream Open(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
}
