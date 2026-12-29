using EpicCloud.Api.Grpc;
using EpicCloud.IntegrationTests.Support;
using Grpc.Core;

namespace EpicCloud.IntegrationTests.Isolation;

[Collection(IntegrationCollection.Name)]
public sealed class PathTraversalTests : IClassFixture<EpicCloudFactory>
{
    private readonly EpicCloudFactory _factory;

    public PathTraversalTests(EpicCloudFactory factory) => _factory = factory;

    public static TheoryData<string> HostileNames => new()
    {
        "..",
        ".",
        "../x",
        "a/../../b",
        "..\\x",
        "/etc/passwd",
        "C:\\Windows\\system32",
        "a/b",
        "CON",
        "NUL",
        "con.txt",
        "trailing.",
        "trailing ",
        "",
        "bad\0name",
        new string('a', 256),
    };

    [Theory]
    [MemberData(nameof(HostileNames))]
    public async Task CreateFolder_HostileName_ReturnsInvalidArgument(string name)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        Folder root = await user.RootAsync();

        // Act
        Func<Task> call = () => user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = name }, user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Theory]
    [MemberData(nameof(HostileNames))]
    public async Task RenameFolder_HostileName_ReturnsInvalidArgument(string name)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        Folder folder = await CreateFolderAsync(user, "Docs");

        // Act
        Func<Task> call = () => user.Folders.RenameFolderAsync(new RenameFolderRequest { FolderId = folder.Id, NewName = name }, user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Theory]
    [MemberData(nameof(HostileNames))]
    public async Task RenameFile_HostileName_ReturnsInvalidArgument(string name)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        FileItem file = await user.UploadAsync((await CreateFolderAsync(user, "Docs")).Id, "a.txt", "a"u8.ToArray());

        // Act
        Func<Task> call = () => user.Files.RenameFileAsync(new RenameFileRequest { FileId = file.Id, NewName = name }, user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Theory]
    [MemberData(nameof(HostileNames))]
    public async Task StartUpload_HostileName_ReturnsInvalidArgument(string name)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        Folder root = await user.RootAsync();

        // Act
        Func<Task> call = () => user.Files.StartUploadAsync(new StartUploadRequest { FolderId = root.Id, Name = name, Size = 1, ContentType = "text/plain" }, user.Headers).ResponseAsync;

        // Assert
        (await call.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.InvalidArgument);
    }

    [Theory]
    [MemberData(nameof(HostileNames))]
    public async Task CreateFolder_HostileName_LeavesFilesRootUnchanged(string name)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        Folder root = await user.RootAsync();
        List<string> before = DiskSnapshot.Take(_factory.FilesRoot);

        // Act
        Func<Task> call = () => user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = root.Id, Name = name }, user.Headers).ResponseAsync;
        await call.Should().ThrowAsync<RpcException>();

        // Assert
        DiskSnapshot.Take(_factory.FilesRoot).Should().Equal(before);
    }

    [Theory]
    [MemberData(nameof(HostileNames))]
    public async Task RenameFolder_HostileName_LeavesFilesRootUnchanged(string name)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        Folder folder = await CreateFolderAsync(user, "Docs");
        List<string> before = DiskSnapshot.Take(_factory.FilesRoot);

        // Act
        Func<Task> call = () => user.Folders.RenameFolderAsync(new RenameFolderRequest { FolderId = folder.Id, NewName = name }, user.Headers).ResponseAsync;
        await call.Should().ThrowAsync<RpcException>();

        // Assert
        DiskSnapshot.Take(_factory.FilesRoot).Should().Equal(before);
    }

    [Theory]
    [MemberData(nameof(HostileNames))]
    public async Task StartUpload_HostileName_LeavesFilesRootUnchanged(string name)
    {
        // Arrange
        TestUser user = await RegisterAsync();
        Folder root = await user.RootAsync();
        List<string> before = DiskSnapshot.Take(_factory.FilesRoot);

        // Act
        Func<Task> call = () => user.Files.StartUploadAsync(new StartUploadRequest { FolderId = root.Id, Name = name, Size = 1, ContentType = "text/plain" }, user.Headers).ResponseAsync;
        await call.Should().ThrowAsync<RpcException>();

        // Assert
        DiskSnapshot.Take(_factory.FilesRoot).Should().Equal(before);
    }

    [Fact]
    public async Task CreateFolder_PercentEncodedDots_IsStoredAsLiteralNameInsideUserRoot()
    {
        // Arrange
        TestUser user = await RegisterAsync();
        Folder root = await user.RootAsync();
        string[] topLevelBefore = Directory.GetFileSystemEntries(_factory.FilesRoot);

        // Act
        await CreateFolderAsync(user, "%2e%2e", root.Id);

        // Assert
        Directory.GetFileSystemEntries(_factory.FilesRoot).Should().BeEquivalentTo(topLevelBefore);
        Directory.GetDirectories(_factory.FilesRoot, "%2e%2e", SearchOption.AllDirectories).Should().ContainSingle();
    }

    private async Task<TestUser> RegisterAsync() =>
        await TestUser.RegisterAsync(_factory.CreateGrpcChannel(), UniqueName.For("user"));

    private static async Task<Folder> CreateFolderAsync(TestUser user, string name, string? parentId = null)
    {
        string parent = parentId ?? (await user.RootAsync()).Id;
        return await user.Folders.CreateFolderAsync(new CreateFolderRequest { ParentId = parent, Name = name }, user.Headers);
    }
}
