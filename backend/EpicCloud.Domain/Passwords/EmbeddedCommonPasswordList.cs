using System.Reflection;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Passwords;

/// <summary>Case-insensitive list of common passwords, embedded in the assembly.</summary>
public sealed class EmbeddedCommonPasswordList : ICommonPasswordList
{
    private const string ResourceName = "EpicCloud.Domain.common-passwords.txt";

    private readonly HashSet<string> passwords = Load();

    public bool Contains(string password) => passwords.Contains(password);

    private static HashSet<string> Load() => new(ReadLines(), StringComparer.OrdinalIgnoreCase);

    private static string[] ReadLines() =>
        ReadAll(Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string ReadAll(Stream? stream) =>
        new StreamReader(stream ?? throw new StorageException("The common password list is missing.")).ReadToEnd();
}
