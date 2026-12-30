using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Factories;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Admin;

[Collection(IntegrationCollection.Name)]
public sealed class AdminRateLimitTests : IClassFixture<LowAdminLimitFactory>
{
    private readonly LowAdminLimitFactory _factory;

    public AdminRateLimitTests(LowAdminLimitFactory factory) => _factory = factory;

    [Fact]
    public async Task ListUsers_MoreCallsThanConfigured_ReturnsResourceExhausted()
    {
        // Arrange
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        await admin.Admin.ListUsersAsync(new Empty(), admin.Headers);
        await admin.Admin.ListUsersAsync(new Empty(), admin.Headers);

        // Act
        Func<Task> third = () => admin.Admin.ListUsersAsync(new Empty(), admin.Headers).ResponseAsync;

        // Assert
        (await third.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.ResourceExhausted);
    }
}
