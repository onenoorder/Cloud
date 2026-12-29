using System.Buffers.Binary;
using System.Buffers.Text;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Crypto;

/// <summary>Binary payload: 16 bytes user id + 8 bytes big-endian expiry (unix seconds), base64url encoded.</summary>
public sealed class TokenPayloadCodec
{
    private const int GuidLength = 16;
    private const int PayloadLength = GuidLength + sizeof(long);

    public string Encode(TokenClaims claims)
    {
        byte[] payload = new byte[PayloadLength];
        claims.UserId.TryWriteBytes(payload);
        BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(GuidLength), claims.ExpiresAt.ToUnixTimeSeconds());
        return Base64Url.EncodeToString(payload);
    }

    public TokenClaims Decode(string text)
    {
        byte[] payload = TryDecodeBase64(text);
        return payload.Length == PayloadLength ? ToClaims(payload) : throw Malformed(null);
    }

    private static TokenClaims ToClaims(byte[] payload) => new(
        new Guid(payload.AsSpan(0, GuidLength)),
        DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(GuidLength))));

    private static byte[] TryDecodeBase64(string text)
    {
        try
        {
            return Base64Url.DecodeFromChars(text);
        }
        catch (FormatException ex)
        {
            throw Malformed(ex);
        }
    }

    private static UnauthenticatedException Malformed(Exception? inner) => new("Invalid access token.", inner);
}
