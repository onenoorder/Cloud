using EpicCloud.Api.Grpc;
using EpicCloud.Host.Startup;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Admin;

[Collection(IntegrationCollection.Name)]
public sealed class ResetAdminPasswordTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public ResetAdminPasswordTests(EpicCloudFactory factory) => _factory = factory;

    [Fact]
    public async Task ResetAdminPasswordCommand_ChangedAdminPassword_RestoresDefaultForcesChangeAndRevokesRefreshTokens()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        ResetAdminPasswordCommand sut = new(_factory.Services);

        // Act
        int exitCode = await sut.RunAsync(CancellationToken.None);

        // Assert
        exitCode.Should().Be(0);
        AuthResponse login = await AdminSession.LoginAsync(admin.Account, AdminSession.DefaultPassword);
        login.MustChangePassword.Should().BeTrue();
        Func<Task> refresh = () => admin.Account.RefreshTokenAsync(new RefreshTokenRequest { RefreshToken = admin.Session.RefreshToken }).ResponseAsync;
        (await refresh.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task HostEntryPoint_ResetFlag_ResetsAdminOfTheConfiguredDatabase()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);

        // Act
        int exitCode = await HostEntryPoint.RunAsync([ResetAdminPasswordCommand.Flag]);

        // Assert
        exitCode.Should().Be(0);
        AuthResponse login = await AdminSession.LoginAsync(admin.Account, AdminSession.DefaultPassword);
        login.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public void IsRequested_ArgumentsWithAndWithoutFlag_DetectsTheFlag()
    {
        // Arrange

        // Act
        bool with = ResetAdminPasswordCommand.IsRequested(["--other", ResetAdminPasswordCommand.Flag]);
        bool without = ResetAdminPasswordCommand.IsRequested(["--other"]);

        // Assert
        (with, without).Should().Be((true, false));
    }
}
