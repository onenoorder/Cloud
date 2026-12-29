namespace EpicCloud.IntegrationTests.Support;

/// <summary>Captures every file and directory below a root (relative path, size) to prove nothing changed.</summary>
public static class DiskSnapshot
{
    public static List<string> Take(string root) =>
        Directory.EnumerateFileSystemEntries(root, "*", SearchOption.AllDirectories)
            .Select(path => Describe(root, path))
            .Order(StringComparer.Ordinal)
            .ToList();

    private static string Describe(string root, string path) =>
        $"{Path.GetRelativePath(root, path)}|{SizeOf(path)}";

    private static long SizeOf(string path) => File.Exists(path) ? new FileInfo(path).Length : -1;
}
