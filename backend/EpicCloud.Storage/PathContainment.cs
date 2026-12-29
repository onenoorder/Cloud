namespace EpicCloud.Storage;

/// <summary>Decides whether a full path lies inside (or equals) a root, comparing with a trailing separator.</summary>
public sealed class PathContainment
{
    private readonly StringComparison _comparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public bool IsInsideOrEqual(string root, string path) =>
        IsEqual(root, path) || IsStrictlyInside(root, path);

    public bool IsStrictlyInside(string root, string path) =>
        path.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, _comparison);

    public bool IsEqual(string left, string right) =>
        string.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right), _comparison);
}
