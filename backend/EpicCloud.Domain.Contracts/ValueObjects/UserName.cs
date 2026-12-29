using System.Text.RegularExpressions;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Contracts.ValueObjects;

/// <summary>Case-insensitive uniqueness is decided on <see cref="Normalized"/>.</summary>
public sealed record UserName
{
    private static readonly Regex Pattern = new("^[A-Za-z0-9._-]{3,32}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private UserName(string value) => Value = value;

    public string Value { get; }

    public string Normalized => Value.ToLowerInvariant();

    public static UserName Create(string? value) =>
        IsValid(value) ? new UserName(value!) : throw new ValidationException("User name must be 3-32 characters: letters, digits, '.', '_' or '-'.");

    private static bool IsValid(string? value) => value is not null && Pattern.IsMatch(value);
}
