using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Services.Auth;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Auth;

public sealed class AuthTokenIssuerTests
{
    [Fact]
    public async Task IssueAsync_ValidUser_StoresRefreshTokenHashAndReturnsPair()
    {
        // Arrange
        IUserRepository users = Substitute.For<IUserRepository>();
        ITokenService tokens = Substitute.For<ITokenService>();
        DateTimeOffset expiry = FixedClock.Default.AddMinutes(15);
        tokens.CreateAccessToken(Arg.Any<Guid>(), Arg.Any<UserRole>()).Returns(new AccessToken("access", expiry));
        tokens.CreateRefreshToken().Returns(new RefreshTokenPair("raw-refresh", "hashed-refresh"));
        User user = new UserBuilder().Build();
        AuthTokenIssuer sut = new AuthTokenIssuer(users, tokens, new FixedClock(), new DomainOptions());

        // Act
        AuthResultDto result = await sut.IssueAsync(user, CancellationToken.None);

        // Assert
        result.Should().Be(new AuthResultDto("access", "raw-refresh", expiry, "alice", UserRole.User, true, false));
        await users.Received(1).AddRefreshTokenAsync(
            Arg.Is<RefreshToken>(t => t.TokenHash == "hashed-refresh" && t.UserId == user.Id && t.ExpiresAt == FixedClock.Default.AddDays(30)),
            CancellationToken.None);
    }
}
