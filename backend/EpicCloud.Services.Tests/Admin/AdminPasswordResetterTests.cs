using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Framework.Security;
using EpicCloud.Services.Admin;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Admin;

public sealed class AdminPasswordResetterTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
    private readonly IAdminSeeder seeder = Substitute.For<IAdminSeeder>();
    private readonly RecordingLogger recorder = new();
    private readonly AdminPasswordResetter sut;

    public AdminPasswordResetterTests()
    {
        sut = new AdminPasswordResetter(users, hasher, seeder, new RecordingLoggerOf<AdminPasswordResetter>(recorder));
        hasher.Hash("admin").Returns("default-hash");
    }

    [Fact]
    public async Task ResetAsync_AdminExists_ResetsPasswordForcesChangeAndRevokesTokens()
    {
        // Arrange
        User admin = new UserBuilder().Admin().Build();
        users.FindAdminAsync(Ct).Returns(admin);

        // Act
        await sut.ResetAsync(Ct);

        // Assert
        admin.PasswordHash.Should().Be("default-hash");
        admin.MustChangePassword.Should().BeTrue();
        await users.Received(1).UpdateAsync(admin, Ct);
        await users.Received(1).RevokeAllRefreshTokensAsync(admin.Id, Ct);
        recorder.Entries.Should().ContainSingle().Which.Message.Should().NotContain("default-hash");
    }

    [Fact]
    public async Task ResetAsync_AdminLockedOut_ClearsLockout()
    {
        // Arrange
        User admin = new UserBuilder().Admin().WithFailedLogins(7).LockedUntil(FixedClock.Default.AddHours(1)).Build();
        users.FindAdminAsync(Ct).Returns(admin);

        // Act
        await sut.ResetAsync(Ct);

        // Assert
        admin.IsLockedOut(FixedClock.Default).Should().BeFalse();
        admin.FailedLoginCount.Should().Be(0);
    }

    [Fact]
    public async Task ResetAsync_NoAdminExists_SeedsAdminInstead()
    {
        // Arrange
        users.FindAdminAsync(Ct).Returns((User?)null);

        // Act
        await sut.ResetAsync(Ct);

        // Assert
        await seeder.Received(1).SeedAsync(Ct);
        await users.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }
}
