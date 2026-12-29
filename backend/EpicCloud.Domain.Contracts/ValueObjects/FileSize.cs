using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Contracts.ValueObjects;

public sealed record FileSize
{
    private FileSize(long bytes) => Bytes = bytes;

    public long Bytes { get; }

    public static FileSize Create(long bytes) =>
        bytes >= 0 ? new FileSize(bytes) : throw new ValidationException("File size must not be negative.");
}
