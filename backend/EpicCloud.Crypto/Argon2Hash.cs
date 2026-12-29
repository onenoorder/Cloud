using System.Text.RegularExpressions;

namespace EpicCloud.Crypto;

/// <summary>PHC string: $argon2id$v=19$m=..,t=..,p=..$salt$hash (unpadded base64).</summary>
public sealed partial record Argon2Hash(Argon2Cost Cost, byte[] Salt, byte[] Hash)
{
    public string Encode() =>
        $"$argon2id$v=19$m={Cost.MemoryKiB},t={Cost.Iterations},p={Cost.Parallelism}${ToBase64(Salt)}${ToBase64(Hash)}";

    public static Argon2Hash? TryParse(string encoded)
    {
        Match match = Pattern().Match(encoded);
        return match.Success ? TryFromMatch(match) : null;
    }

    private static Argon2Hash? TryFromMatch(Match match)
    {
        try
        {
            return FromMatch(match);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static Argon2Hash FromMatch(Match match)
    {
        Argon2Cost cost = new Argon2Cost(Number(match, 1), Number(match, 2), Number(match, 3));
        return new Argon2Hash(cost, FromBase64(match.Groups[4].Value), FromBase64(match.Groups[5].Value));
    }

    private static int Number(Match match, int group) => int.Parse(match.Groups[group].Value);

    private static string ToBase64(byte[] data) => Convert.ToBase64String(data).TrimEnd('=');

    private static byte[] FromBase64(string text) => Convert.FromBase64String(text.PadRight((text.Length + 3) / 4 * 4, '='));

    [GeneratedRegex(@"^\$argon2id\$v=19\$m=(\d{1,6}),t=(\d{1,4}),p=(\d{1,3})\$([A-Za-z0-9+/]{2,128})\$([A-Za-z0-9+/]{2,256})$")]
    private static partial Regex Pattern();
}
