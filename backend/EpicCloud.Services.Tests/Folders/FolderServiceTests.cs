using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Folders;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Folders;

public sealed class FolderServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IFolderRepository folders = Substitute.For<IFolderRepository>();
    private readonly FolderService sut;
    private readonly TestCaller caller = TestCaller.Authenticated();

    public FolderServiceTests() => sut = new FolderService(folders, new DomainOptions { MaxPathSegments = 3 });

    public static TheoryData<Func<IFolderService, ICallerContext, Task>> AllUseCases => new()
    {
        (s, c) => s.GetRootAsync(c, Ct),
        (s, c) => s.ListFolderAsync(c, Guid.NewGuid(), Ct),
        (s, c) => s.CreateFolderAsync(c, new CreateFolderDto(Guid.NewGuid(), "docs"), Ct),
        (s, c) => s.RenameFolderAsync(c, new RenameFolderDto(Guid.NewGuid(), "docs"), Ct),
        (s, c) => s.MoveFolderAsync(c, new MoveFolderDto(Guid.NewGuid(), Guid.NewGuid()), Ct),
        (s, c) => s.DeleteFolderAsync(c, Guid.NewGuid(), Ct),
        (s, c) => s.EnsureFolderPathAsync(c, new EnsureFolderPathDto(Guid.NewGuid(), ["a"]), Ct),
    };

    [Theory]
    [MemberData(nameof(AllUseCases))]
    public async Task UseCase_AnonymousCaller_ThrowsUnauthenticatedWithoutTouchingRepository(Func<IFolderService, ICallerContext, Task> useCase)
    {
        // Arrange
        TestCaller anonymous = TestCaller.Anonymous();

        // Act
        Func<Task> act = () => useCase(sut, anonymous);

        // Assert
        await act.Should().ThrowAsync<UnauthenticatedException>();
        folders.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task GetRootAsync_AuthenticatedCaller_ReturnsRootOfCaller()
    {
        // Arrange
        Folder root = EntityBuilder.Root();
        folders.GetRootAsync(caller.UserId, Ct).Returns(root);

        // Act
        FolderDto result = await sut.GetRootAsync(caller, Ct);

        // Assert
        result.Should().Be(new FolderDto(root.Id, null, "root", true));
    }

    [Fact]
    public async Task ListFolderAsync_AuthenticatedCaller_ReturnsMappedContent()
    {
        // Arrange
        Folder folder = EntityBuilder.Child();
        FileItem file = EntityBuilder.File();
        folders.ListAsync(caller.UserId, folder.Id, Ct).Returns(new FolderContent(folder, [folder], [file]));

        // Act
        FolderContentDto result = await sut.ListFolderAsync(caller, folder.Id, Ct);

        // Assert
        result.Folder.Id.Should().Be(folder.Id);
        result.Folders.Should().ContainSingle().Which.Name.Should().Be("docs");
        result.Files.Should().ContainSingle().Which.Id.Should().Be(file.Id);
    }

    [Fact]
    public async Task CreateFolderAsync_ValidName_CreatesBelowParentForCaller()
    {
        // Arrange
        Folder folder = EntityBuilder.Child();
        Guid parentId = Guid.NewGuid();
        folders.CreateAsync(caller.UserId, parentId, ItemName.Create("docs"), Ct).Returns(folder);

        // Act
        FolderDto result = await sut.CreateFolderAsync(caller, new CreateFolderDto(parentId, "docs"), Ct);

        // Assert
        result.Should().Be(new FolderDto(folder.Id, folder.ParentId, "docs", false));
    }

    [Fact]
    public async Task CreateFolderAsync_InvalidName_ThrowsValidationWithoutTouchingRepository()
    {
        // Arrange
        CreateFolderDto request = new CreateFolderDto(Guid.NewGuid(), "a/b");

        // Act
        Func<Task<FolderDto>> act = () => sut.CreateFolderAsync(caller, request, Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        folders.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task RenameFolderAsync_ValidName_RenamesForCaller()
    {
        // Arrange
        Folder folder = EntityBuilder.Child();
        folders.RenameAsync(caller.UserId, folder.Id, ItemName.Create("docs"), Ct).Returns(folder);

        // Act
        FolderDto result = await sut.RenameFolderAsync(caller, new RenameFolderDto(folder.Id, "docs"), Ct);

        // Assert
        result.Id.Should().Be(folder.Id);
    }

    [Fact]
    public async Task MoveFolderAsync_ValidRequest_MovesForCaller()
    {
        // Arrange
        Folder folder = EntityBuilder.Child();
        Guid target = Guid.NewGuid();
        folders.MoveAsync(caller.UserId, folder.Id, target, Ct).Returns(folder);

        // Act
        FolderDto result = await sut.MoveFolderAsync(caller, new MoveFolderDto(folder.Id, target), Ct);

        // Assert
        result.ParentId.Should().Be(folder.ParentId);
    }

    [Fact]
    public async Task DeleteFolderAsync_AuthenticatedCaller_DeletesForCaller()
    {
        // Arrange
        Guid folderId = Guid.NewGuid();

        // Act
        await sut.DeleteFolderAsync(caller, folderId, Ct);

        // Assert
        await folders.Received(1).DeleteAsync(caller.UserId, folderId, Ct);
    }

    [Fact]
    public async Task GetRootAsync_RepositoryThrowsNotFound_PropagatesUnchanged()
    {
        // Arrange
        NotFoundException failure = new NotFoundException("missing");
        folders.GetRootAsync(caller.UserId, Ct).Returns<Folder>(_ => throw failure);

        // Act
        Func<Task<FolderDto>> act = () => sut.GetRootAsync(caller, Ct);

        // Assert
        (await act.Should().ThrowAsync<NotFoundException>()).Which.Should().BeSameAs(failure);
    }

    [Fact]
    public async Task EnsureFolderPathAsync_ValidPath_ReturnsDeepestFolder()
    {
        // Arrange
        Guid parentId = Guid.NewGuid();
        Folder deepest = EntityBuilder.Child();
        folders.EnsurePathAsync(caller.UserId, parentId, Arg.Is<FolderPath>(p => p.Segments.Select(s => s.Value).SequenceEqual(new[] { "a", "b" })), Ct).Returns(deepest);

        // Act
        FolderDto result = await sut.EnsureFolderPathAsync(caller, new EnsureFolderPathDto(parentId, ["a", "b"]), Ct);

        // Assert
        result.Id.Should().Be(deepest.Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public async Task EnsureFolderPathAsync_SegmentCountOutOfRange_ThrowsValidationWithoutTouchingRepository(int count)
    {
        // Arrange
        EnsureFolderPathDto request = new EnsureFolderPathDto(Guid.NewGuid(), Enumerable.Repeat("a", count).ToList());

        // Act
        Func<Task<FolderDto>> act = () => sut.EnsureFolderPathAsync(caller, request, Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        folders.ReceivedCalls().Should().BeEmpty();
    }

    [Theory]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("a:b")]
    public async Task EnsureFolderPathAsync_InvalidSegment_ThrowsValidation(string segment)
    {
        // Arrange
        EnsureFolderPathDto request = new EnsureFolderPathDto(Guid.NewGuid(), ["ok", segment]);

        // Act
        Func<Task<FolderDto>> act = () => sut.EnsureFolderPathAsync(caller, request, Ct);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }
}