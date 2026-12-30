using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Contracts.ValueObjects;

/// <summary>Relative folder path below a parent folder; every segment is a valid <see cref="ItemName"/>.</summary>
public sealed class FolderPath
{
    private FolderPath(IReadOnlyList<ItemName> segments) => Segments = segments;

    public IReadOnlyList<ItemName> Segments { get; }

    public static FolderPath Create(IReadOnlyList<string> segments, int maxSegments)
    {
        EnsureCount(segments.Count, maxSegments);
        return new FolderPath(segments.Select(ToName).ToList());
    }

    /// <summary>A percent-encoded traversal such as "%2e%2e" is rejected as well, in case a client decodes names later.</summary>
    private static ItemName ToName(string segment)
    {
        ItemName.Create(Uri.UnescapeDataString(segment ?? string.Empty));
        return ItemName.Create(segment);
    }

    private static void EnsureCount(int count, int maxSegments)
    {
        if (count == 0 || count > maxSegments)
        {
            throw new ValidationException($"A folder path needs 1-{maxSegments} segments.");
        }
    }
}
