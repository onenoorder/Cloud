using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Isolation;

[Collection(IntegrationCollection.Name)]
public sealed class CrossUserIsolationTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public CrossUserIsolationTests(EpicCloudFactory factory) => _factory = factory;

    [Theory]
    [MemberData(nameof(CrossUserOperations.Names), MemberType = typeof(CrossUserOperations))]
    public async Task CrossUserOperation_OnVictimResource_ReturnsNotFound(string operation)
    {
        // Arrange
        TwoUserWorld world = await TwoUserWorld.CreateAsync(_factory);

        // Act
        Func<Task> call = CrossUserOperations.Call(operation, world);

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.NotFound);
    }

    [Theory]
    [MemberData(nameof(CrossUserOperations.Names), MemberType = typeof(CrossUserOperations))]
    public async Task CrossUserOperation_OnVictimResource_LeavesDiskUnchanged(string operation)
    {
        // Arrange
        TwoUserWorld world = await TwoUserWorld.CreateAsync(_factory);
        List<string> before = DiskSnapshot.Take(_factory.FilesRoot);

        // Act
        await CrossUserOperations.Call(operation, world).Should().ThrowAsync<RpcException>();

        // Assert
        DiskSnapshot.Take(_factory.FilesRoot).Should().Equal(before);
    }

    [Theory]
    [MemberData(nameof(CrossUserOperations.Names), MemberType = typeof(CrossUserOperations))]
    public async Task CrossUserOperation_OnVictimResource_LeavesVictimListingUnchanged(string operation)
    {
        // Arrange
        TwoUserWorld world = await TwoUserWorld.CreateAsync(_factory);
        List<Api.Grpc.FolderContent> before = await world.VictimListingsAsync();

        // Act
        await CrossUserOperations.Call(operation, world).Should().ThrowAsync<RpcException>();

        // Assert
        (await world.VictimListingsAsync()).Should().Equal(before);
    }

    [Fact]
    public async Task Download_VictimFileAfterAttack_StillReturnsOriginalContent()
    {
        // Arrange
        TwoUserWorld world = await TwoUserWorld.CreateAsync(_factory);
        await CrossUserOperations.Call("DeleteVictimFile", world).Should().ThrowAsync<RpcException>();

        // Act
        byte[] content = await world.Victim.DownloadAsync(world.VictimFile.Id);

        // Assert
        content.Should().Equal(TwoUserWorld.SecretContent);
    }
}
