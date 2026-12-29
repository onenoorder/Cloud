using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Support;
using Google.Protobuf;
using Grpc.Core;

namespace EpicCloud.IntegrationTests;

[Collection(IntegrationCollection.Name)]
public sealed class GrpcFlowTests : IClassFixture<EpicCloudFactory>
{
    private static readonly byte[] Content = "hello epic cloud"u8.ToArray();
    private readonly EpicCloudFactory _factory;

    public GrpcFlowTests(EpicCloudFactory factory) => _factory = factory;

    [Fact]
    public async Task UploadAndDownload_RealFileName_StoredOnDiskAndReadBack()
    {
        // Arrange
        TestUser user = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), "alice");
        Folder root = await user.Folders.GetRootAsync(new Empty(), user.Headers);
        Folder folder = await user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = "Documents" }, user.Headers);

        // Act
        FileItem file = await UploadAsync(user, folder.Id, "Invoice 2026.txt");
        byte[] downloaded = await DownloadAsync(user, file.Id);

        // Assert
        downloaded.Should().Equal(Content);
        Directory.GetFiles(_factory.FilesRoot, "Invoice 2026.txt", SearchOption.AllDirectories).Should().ContainSingle();
    }

    [Fact]
    public async Task ListFolder_FolderOfAnotherUser_ReturnsNotFound()
    {
        // Arrange
        TestUser alice = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), "alice-iso");
        TestUser bob = await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), "bob-iso");
        Folder aliceRoot = await alice.Folders.GetRootAsync(new Empty(), alice.Headers);

        // Act
        Func<Task<FolderContent>> call = async () => await bob.Folders.ListFolderAsync(new ListFolderRequest { FolderId = aliceRoot.Id }, bob.Headers);

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.NotFound);
    }

    [Fact]
    public async Task GetRoot_WithoutToken_ReturnsUnauthenticated()
    {
        // Arrange
        FolderService.FolderServiceClient client = new FolderService.FolderServiceClient(_factory.CreateGrpcChannel());

        // Act
        Func<Task<Folder>> call = async () => await client.GetRootAsync(new Empty());

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    private static async Task<FileItem> UploadAsync(TestUser user, string folderId, string name)
    {
        UploadSession session = await user.Files.StartUploadAsync(new StartUploadRequest { FolderId = folderId, Name = name, Size = Content.Length, ContentType = "text/plain" }, user.Headers);
        await user.Files.UploadChunkAsync(new UploadChunkRequest { SessionId = session.SessionId, Offset = 0, Data = ByteString.CopyFrom(Content) }, user.Headers);
        return await user.Files.CompleteUploadAsync(new CompleteUploadRequest { SessionId = session.SessionId, Sha3256 = TestUser.Sha3(Content) }, user.Headers);
    }

    private static async Task<byte[]> DownloadAsync(TestUser user, string fileId)
    {
        using AsyncServerStreamingCall<FileChunk> call = user.Files.Download(new DownloadRequest { FileId = fileId }, user.Headers);
        List<byte[]> chunks = await call.ResponseStream.ReadAllAsync().Select(chunk => chunk.Data.ToByteArray()).ToListAsync();
        return chunks.SelectMany(chunk => chunk).ToArray();
    }
}
