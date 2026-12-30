using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Services.Admin;
using EpicCloud.Services.Tests.Support;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Tests.Admin;

public sealed class AdminSeederTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
    private readonly RecordingLogger recorder = new();
    private readonly AdminSeeder sut;

    public AdminSeederTests()
    {
        sut = new AdminSeeder(users, hasher, new RecordingLoggerOf<AdminSeeder>(recorder));
        hasher.Hash("admin").Returns("admin-hash");
    }

    [Fact]
    public async Task SeedAsync_NoAdminExists_CreatesAdminWithDefaultPasswordHashAndWarns()
    {
        // Arrange
        users.FindAdminAsync(Ct).Returns((User?)null);
        users.RegisterAdminAsync(UserName.Create("admin"), "admin-hash", Ct).Returns(new UserBuilder().Admin().MustChangePassword().Build());

        // Act
        await sut.SeedAsync(Ct);

        // Assert
        await users.Received(1).RegisterAdminAsync(UserName.Create("admin"), "admin-hash", Ct);
        recorder.Entries.Should().ContainSingle().Which.Message.Should().Contain("default password").And.NotContain("admin-hash");
    }

    [Fact]
    public async Task SeedAsync_AdminExistsWithDefaultPassword_DoesNotCreateButWarns()
    {
        // Arrange
        users.FindAdminAsync(Ct).Returns(new UserBuilder().Admin().MustChangePassword().Build());

        // Act
        await sut.SeedAsync(Ct);

        // Assert
        await users.DidNotReceiveWithAnyArgs().RegisterAdminAsync(default!, default!, default);
        recorder.Entries.Should().ContainSingle().Which.Level.Should().Be(LogLevel.Warning);
    }

    [Fact]
    public async Task SeedAsync_AdminExistsWithChangedPassword_DoesNothingAndStaysQuiet()
    {
        // Arrange
        users.FindAdminAsync(Ct).Returns(new UserBuilder().Admin().Build());

        // Act
        await sut.SeedAsync(Ct);

        // Assert
        await users.DidNotReceiveWithAnyArgs().RegisterAdminAsync(default!, default!, default);
        recorder.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task SeedAsync_RegularUserBlocksTheName_LogsErrorAndContinues()
    {
        // Arrange
        users.FindAdminAsync(Ct).Returns((User?)null);
        users.RegisterAdminAsync(default!, default!, default).ReturnsForAnyArgs<User>(_ => throw new ConflictException("taken"));

        // Act
        Func<Task> act = () => sut.SeedAsync(Ct);

        // Assert
        await act.Should().NotThrowAsync();
        recorder.Entries.Should().ContainSingle().Which.Level.Should().Be(LogLevel.Error);
    }
}
