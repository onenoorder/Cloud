using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Contracts.ValueObjects;

/// <summary>A file or folder name. Uniqueness inside a folder is decided on <see cref="Normalized"/>.</summary>
public sealed record ItemName
{
    public const int MaxLength = 255;

    private static readonly char[] ForbiddenCharacters = "/\\:*?\"<>|".ToCharArray();

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    private static readonly IReadOnlyList<Func<string, string?>> Rules =
    [
        name => name.Length is 0 or > MaxLength ? $"Name must be 1-{MaxLength} characters." : null,
        name => name is "." or ".." ? "Name must not be '.' or '..'." : null,
        name => name.IndexOfAny(ForbiddenCharacters) >= 0 ? "Name contains a forbidden character." : null,
        name => name.Any(char.IsControl) ? "Name contains a control character." : null,
        name => name.EndsWith(' ') || name.EndsWith('.') ? "Name must not end with a space or a dot." : null,
        name => ReservedNames.Contains(WithoutExtension(name)) ? "Name is reserved." : null,
    ];

    private ItemName(string value) => Value = value;

    public string Value { get; }

    public string Normalized => Value.ToLowerInvariant();

    public static ItemName Create(string? value) => new(Validated(value ?? string.Empty));

    private static string Validated(string value) =>
        FirstViolation(value) is { } message ? throw new ValidationException(message) : value;

    private static string? FirstViolation(string value) => Rules.Select(rule => rule(value)).FirstOrDefault(message => message is not null);

    private static string WithoutExtension(string name) => name.Split('.')[0];
}
