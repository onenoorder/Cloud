using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Options;

namespace EpicCloud.Crypto;

public sealed class HmacTokenService : ITokenService
{
    private const int RefreshTokenBytes = 32;
    private readonly TimeSpan _lifetime;
    private readonly IClock _clock;
    private readonly HmacTokenSigner _signer;
    private readonly TokenPayloadCodec _codec;
    private readonly IContentHasher _hasher;

    public HmacTokenService(
        IOptions<CryptoOptions> options, IClock clock, HmacTokenSigner signer, TokenPayloadCodec codec, IContentHasher hasher) =>
        (_lifetime, _clock, _signer, _codec, _hasher) = (options.Value.AccessTokenLifetime, clock, signer, codec, hasher);

    public AccessToken CreateAccessToken(Guid userId, UserRole role)
    {
        DateTimeOffset expiresAt = _clock.UtcNow + _lifetime;
        string payload = _codec.Encode(new TokenClaims(userId, role, expiresAt));
        return new AccessToken($"{payload}.{_signer.Sign(payload)}", expiresAt);
    }

    public AccessTokenIdentity ValidateAccessToken(string token)
    {
        TokenClaims claims = EnsureNotExpired(ReadVerifiedClaims(token));
        return new AccessTokenIdentity(claims.UserId, claims.Role);
    }

    public RefreshTokenPair CreateRefreshToken()
    {
        string token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        return new RefreshTokenPair(token, HashRefreshToken(token));
    }

    public string HashRefreshToken(string token) =>
        Convert.ToHexStringLower(_hasher.Sha3_256(Encoding.UTF8.GetBytes(token)));

    private TokenClaims ReadVerifiedClaims(string token)
    {
        string[] parts = token.Split('.');
        return IsSigned(parts) ? _codec.Decode(parts[0]) : throw Invalid();
    }

    private bool IsSigned(string[] parts) => parts.Length == 2 && _signer.IsValid(parts[0], parts[1]);

    private TokenClaims EnsureNotExpired(TokenClaims claims) =>
        claims.ExpiresAt > _clock.UtcNow ? claims : throw Invalid();

    private static UnauthenticatedException Invalid() => new("Invalid access token.");
}
