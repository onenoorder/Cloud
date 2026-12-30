using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.FolderTree;

[Collection(IntegrationCollection.Name)]
public sealed class EnsureFolderPathTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public EnsureFolderPathTests(EpicCloudFactory factory) => _factory = factory;

    private static EnsureFolderPathRequest Request(string parentId, params string[] segments)
    {
        EnsureFolderPathRequest request = new() { ParentId = parentId };
        request.Segments.AddRange(segments);
        return request;
    }

    private async Task<(TestUser User, Folder Root, string Directory)> StartAsync()
    {
        string name = UniqueName.For("tree");
        TestUser user = await TestUser.RegisterApprovedAsync(_factory, name);
        AdminSession admin = await AdminSession.SignInAsync(_factory);
        string directory = Path.Combine(_factory.FilesRoot, (await admin.FindUserAsync(name)).Id);
        return (user, await user.RootAsync(), directory);
    }

    [Fact]
    public async Task EnsureFolderPath_NestedTreeWithEmptyFolder_DatabaseAndDiskMatch()
    {
        // Arrange
        (TestUser user, Folder root, string directory) = await StartAsync();

        // Act
        Folder beach = await user.Folders.EnsureFolderPathAsync(Request(root.Id, "Holiday", "2026", "Beach"), user.Headers);
        Folder empty = await user.Folders.EnsureFolderPathAsync(Request(root.Id, "Holiday", "Empty"), user.Headers);
        FileItem photo = await user.UploadAsync(beach.Id, "sand.jpg", "grain"u8.ToArray());

        // Assert
        Directory.Exists(Path.Combine(directory, "Holiday", "2026", "Beach")).Should().BeTrue();
        Directory.Exists(Path.Combine(directory, "Holiday", "Empty")).Should().BeTrue();
        File.Exists(Path.Combine(directory, "Holiday", "2026", "Beach", "sand.jpg")).Should().BeTrue();
        beach.Name.Should().Be("Beach");
        (await user.Folders.ListFolderAsync(new ListFolderRequest { FolderId = empty.Id }, user.Headers)).Folders.Should().BeEmpty();
        photo.FolderId.Should().Be(beach.Id);
    }

    [Fact]
    public async Task EnsureFolderPath_RepeatedCalls_AreIdempotent()
    {
        // Arrange
        (TestUser user, Folder root, string directory) = await StartAsync();
        Folder first = await user.Folders.EnsureFolderPathAsync(Request(root.Id, "A", "B"), user.Headers);

        // Act
        Folder second = await user.Folders.EnsureFolderPathAsync(Request(root.Id, "A", "B"), user.Headers);

        // Assert
        second.Id.Should().Be(first.Id);
        Directory.GetDirectories(directory, "*", SearchOption.AllDirectories).Should().HaveCount(2);
        (await user.Folders.ListFolderAsync(new ListFolderRequest { FolderId = root.Id }, user.Headers)).Folders.Should().ContainSingle();
    }

    [Fact]
    public async Task EnsureFolderPath_ExistingFolderWithOtherCasing_ReusesIt()
    {
        // Arrange
        (TestUser user, Folder root, string directory) = await StartAsync();
        Folder docs = await user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = "Docs" }, user.Headers);

        // Act
        Folder nested = await user.Folders.EnsureFolderPathAsync(Request(root.Id, "DOCS", "Sub"), user.Headers);

        // Assert
        nested.ParentId.Should().Be(docs.Id);
        Directory.Exists(Path.Combine(directory, "Docs", "Sub")).Should().BeTrue();
        Directory.GetDirectories(directory).Should().ContainSingle();
    }

    [Theory]
    [InlineData("..")]
    [InlineData("%2e%2e")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("")]
    [InlineData("CON")]
    public async Task EnsureFolderPath_HostileSegment_ReturnsInvalidArgumentAndCreatesNothing(string segment)
    {
        // Arrange
        (TestUser user, Folder root, string directory) = await StartAsync();

        // Act
        Func<Task> call = () => user.Folders.EnsureFolderPathAsync(Request(root.Id, "Valid", segment), user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
        Directory.GetDirectories(directory).Should().BeEmpty();
    }

    [Fact]
    public async Task EnsureFolderPath_TooManySegments_ReturnsInvalidArgument()
    {
        // Arrange
        (TestUser user, Folder root, _) = await StartAsync();
        string[] segments = Enumerable.Range(0, 33).Select(index => "s" + index).ToArray();

        // Act
        Func<Task> call = () => user.Folders.EnsureFolderPathAsync(Request(root.Id, segments), user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task EnsureFolderPath_NoSegments_ReturnsInvalidArgument()
    {
        // Arrange
        (TestUser user, Folder root, _) = await StartAsync();

        // Act
        Func<Task> call = () => user.Folders.EnsureFolderPathAsync(Request(root.Id), user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task EnsureFolderPath_ParentOfAnotherUser_ReturnsNotFoundAndCreatesNothing()
    {
        // Arrange
        (TestUser victim, Folder victimRoot, string victimDirectory) = await StartAsync();
        TestUser attacker = await TestUser.RegisterApprovedAsync(_factory, UniqueName.For("intruder"));

        // Act
        Func<Task> call = () => attacker.Folders.EnsureFolderPathAsync(Request(victimRoot.Id, "planted"), attacker.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.NotFound);
        Directory.GetDirectories(victimDirectory).Should().BeEmpty();
        (await victim.Folders.ListFolderAsync(new ListFolderRequest { FolderId = victimRoot.Id }, victim.Headers)).Folders.Should().BeEmpty();
    }

    [Fact]
    public async Task EnsureFolderPath_FileWithSegmentName_ReturnsAlreadyExistsWithoutCreatingFolders()
    {
        // Arrange
        (TestUser user, Folder root, string directory) = await StartAsync();
        Folder docs = await user.Folders.EnsureFolderPathAsync(Request(root.Id, "Docs"), user.Headers);
        await user.UploadAsync(docs.Id, "report", "x"u8.ToArray());

        // Act
        Func<Task> call = () => user.Folders.EnsureFolderPathAsync(Request(root.Id, "Docs", "report", "Deeper"), user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.AlreadyExists);
        Directory.GetDirectories(Path.Combine(directory, "Docs")).Should().BeEmpty();
        (await user.Folders.ListFolderAsync(new ListFolderRequest { FolderId = docs.Id }, user.Headers)).Folders.Should().BeEmpty();
    }

    [Fact]
    public async Task EnsureFolderPath_Anonymous_ReturnsUnauthenticated()
    {
        // Arrange
        FolderService.FolderServiceClient client = new(_factory.CreateGrpcChannel());

        // Act
        Func<Task> call = () => client.EnsureFolderPathAsync(Request(Guid.NewGuid().ToString(), "a")).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }
}
