using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Contracts.ValueObjects;

/// <summary>SHA3-256 digest, stored as lowercase hex.</summary>
public sealed record ContentHash
{
    public const int ByteLength = 32;

    private ContentHash(string hex) => Hex = hex;

    public string Hex { get; }

    public static ContentHash FromBytes(byte[] bytes) =>
        bytes.Length == ByteLength ? new ContentHash(Convert.ToHexStringLower(bytes)) : throw Invalid();

    public static ContentHash FromHex(string? hex) => FromBytes(Decode(hex ?? string.Empty));

    private static byte[] Decode(string hex) =>
        Convert.FromHexString(IsHex(hex) ? hex : throw Invalid());

    private static bool IsHex(string hex) => hex.Length == ByteLength * 2 && hex.All(char.IsAsciiHexDigit);

    private static ValidationException Invalid() => new("Content hash must be a SHA3-256 digest (64 hex characters).");
}
