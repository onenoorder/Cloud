using System.Buffers.Binary;
using System.Buffers.Text;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Crypto;

/// <summary>Binary payload: 16 bytes user id + 8 bytes big-endian expiry (unix seconds) + 1 byte role, base64url encoded.</summary>
public sealed class TokenPayloadCodec
{
    private const int GuidLength = 16;
    private const int ExpiryLength = sizeof(long);
    private const int PayloadLength = GuidLength + ExpiryLength + 1;

    public string Encode(TokenClaims claims)
    {
        byte[] payload = new byte[PayloadLength];
        claims.UserId.TryWriteBytes(payload);
        BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(GuidLength), claims.ExpiresAt.ToUnixTimeSeconds());
        payload[^1] = (byte)claims.Role;
        return Base64Url.EncodeToString(payload);
    }

    public TokenClaims Decode(string text)
    {
        byte[] payload = TryDecodeBase64(text);
        return payload.Length == PayloadLength ? ToClaims(payload) : throw Malformed(null);
    }

    private static TokenClaims ToClaims(byte[] payload) => new(
        new Guid(payload.AsSpan(0, GuidLength)),
        ToRole(payload[^1]),
        DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(GuidLength))));

    private static UserRole ToRole(byte value) =>
        Enum.IsDefined((UserRole)value) ? (UserRole)value : throw Malformed(null);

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
