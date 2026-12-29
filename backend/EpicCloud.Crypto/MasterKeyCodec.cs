using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Crypto;

public sealed class MasterKeyCodec
{
    public const int KeyLength = 32;

    public string Encode(byte[] key) => Convert.ToBase64String(key);

    public byte[] Decode(string text, string source)
    {
        byte[]? key = TryDecode(text);
        return IsValid(key) ? key! : throw new CryptoException($"The master key from {source} must be {KeyLength} bytes of base64.");
    }

    private static bool IsValid(byte[]? key) => key?.Length == KeyLength;

    private static byte[]? TryDecode(string text)
    {
        byte[] buffer = new byte[text.Length];
        return Convert.TryFromBase64String(text.Trim(), buffer, out int written) ? buffer[..written] : null;
    }
}
