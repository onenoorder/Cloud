using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Options;

namespace EpicCloud.Crypto.Tests;

public sealed class HmacTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly IClock _clock = Substitute.For<IClock>();

    public HmacTokenServiceTests() => _clock.UtcNow.Returns(Now);

    private HmacTokenService CreateService(byte keyFill = 7)
    {
        IMasterKeyProvider masterKey = Substitute.For<IMasterKeyProvider>();
        masterKey.GetMasterKey().Returns(Enumerable.Repeat(keyFill, 32).ToArray());
        return new HmacTokenService(Options.Create(new CryptoOptions()), _clock,
            new HmacTokenSigner(masterKey, new HkdfSha3KeyDeriver()), new TokenPayloadCodec(), new Sha3ContentHasher());
    }

    [Fact]
    public void ValidateAccessToken_FreshToken_ReturnsUserId()
    {
        // Arrange
        HmacTokenService service = CreateService();
        Guid userId = Guid.NewGuid();
        AccessToken token = service.CreateAccessToken(userId, UserRole.User);

        // Act
        AccessTokenIdentity result = service.ValidateAccessToken(token.Value);

        // Assert
        result.Should().Be(new AccessTokenIdentity(userId, UserRole.User));
        token.ExpiresAt.Should().Be(Now.AddMinutes(15));
    }

    [Fact]
    public void ValidateAccessToken_AfterExpiry_ThrowsUnauthenticated()
    {
        // Arrange
        HmacTokenService service = CreateService();
        AccessToken token = service.CreateAccessToken(Guid.NewGuid(), UserRole.User);
        _clock.UtcNow.Returns(Now.AddMinutes(15));

        // Act
        Func<AccessTokenIdentity> act = () => service.ValidateAccessToken(token.Value);

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }

    [Fact]
    public void ValidateAccessToken_TamperedPayload_ThrowsUnauthenticated()
    {
        // Arrange
        HmacTokenService service = CreateService();
        string other = service.CreateAccessToken(Guid.NewGuid(), UserRole.User).Value.Split('.')[0];
        string token = service.CreateAccessToken(Guid.NewGuid(), UserRole.User).Value.Split('.')[1];

        // Act
        Func<AccessTokenIdentity> act = () => service.ValidateAccessToken($"{other}.{token}");

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }

    [Fact]
    public void ValidateAccessToken_SignedWithOtherKey_ThrowsUnauthenticated()
    {
        // Arrange
        AccessToken token = CreateService(1).CreateAccessToken(Guid.NewGuid(), UserRole.User);
        HmacTokenService verifier = CreateService(2);

        // Act
        Func<AccessTokenIdentity> act = () => verifier.ValidateAccessToken(token.Value);

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("a.b.c")]
    [InlineData("a.b")]
    public void ValidateAccessToken_MalformedToken_ThrowsUnauthenticated(string token)
    {
        // Arrange
        HmacTokenService service = CreateService();

        // Act
        Func<AccessTokenIdentity> act = () => service.ValidateAccessToken(token);

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }

    [Theory]
    [InlineData("!!!")]
    [InlineData("AAAA")]
    public void Decode_InvalidPayload_ThrowsUnauthenticated(string payload)
    {
        // Arrange
        TokenPayloadCodec codec = new TokenPayloadCodec();

        // Act
        Func<TokenClaims> act = () => codec.Decode(payload);

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }

    [Fact]
    public void CreateRefreshToken_Called_ReturnsRandomTokenWithMatchingSha3Hash()
    {
        // Arrange
        HmacTokenService service = CreateService();

        // Act
        RefreshTokenPair pair = service.CreateRefreshToken();
        RefreshTokenPair other = service.CreateRefreshToken();

        // Assert
        pair.Token.Should().HaveLength(43).And.NotBe(other.Token);
        pair.TokenHash.Should().HaveLength(64).And.Be(service.HashRefreshToken(pair.Token));
    }

    [Fact]
    public void ValidateAccessToken_AdminToken_CarriesAdminRole()
    {
        // Arrange
        HmacTokenService service = CreateService();
        Guid adminId = Guid.NewGuid();
        AccessToken token = service.CreateAccessToken(adminId, UserRole.Admin);

        // Act
        AccessTokenIdentity result = service.ValidateAccessToken(token.Value);

        // Assert
        result.Should().Be(new AccessTokenIdentity(adminId, UserRole.Admin));
    }

    [Fact]
    public void ValidateAccessToken_RoleClaimReplacedWithAdmin_ThrowsUnauthenticated()
    {
        // Arrange
        HmacTokenService service = CreateService();
        Guid userId = Guid.NewGuid();
        string userToken = service.CreateAccessToken(userId, UserRole.User).Value;
        string adminPayload = service.CreateAccessToken(userId, UserRole.Admin).Value.Split('.')[0];

        // Act
        Func<AccessTokenIdentity> act = () => service.ValidateAccessToken($"{adminPayload}.{userToken.Split('.')[1]}");

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }

    [Fact]
    public void Decode_UnknownRoleValue_ThrowsUnauthenticated()
    {
        // Arrange
        TokenPayloadCodec codec = new TokenPayloadCodec();
        string payload = codec.Encode(new TokenClaims(Guid.NewGuid(), (UserRole)9, Now));

        // Act
        Func<TokenClaims> act = () => codec.Decode(payload);

        // Assert
        act.Should().Throw<UnauthenticatedException>();
    }
}