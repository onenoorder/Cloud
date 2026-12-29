using System.Runtime.Versioning;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Crypto;

public sealed class MasterKeyFile
{
    /// <summary>Returns the trimmed content, or null when the file is missing or blank.</summary>
    public string? ReadOrNull(string path)
    {
        string? text = Guard(() => File.Exists(path) ? File.ReadAllText(path) : null, "read", path);
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    public void WriteAtomically(string path, string content) =>
        Guard(() => WriteViaTempFile(path, content), "write", path);

    private static void WriteViaTempFile(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = $"{path}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(temp, content);
        RestrictToOwner(temp);
        File.Move(temp, path, overwrite: true);
    }

    private static void RestrictToOwner(string path)
    {
        if (!OperatingSystem.IsWindows())
            SetOwnerOnlyMode(path);
    }

    [UnsupportedOSPlatform("windows")]
    private static void SetOwnerOnlyMode(string path) =>
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);

    private static T Guard<T>(Func<T> action, string operation, string path)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new CryptoException($"Cannot {operation} master key file '{path}'.", ex);
        }
    }

    private static void Guard(Action action, string operation, string path) =>
        Guard<object?>(() => { action(); return null; }, operation, path);
}
