using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Logging;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Logging;

public sealed class LoggingFileServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IFileService inner = Substitute.For<IFileService>();
    private readonly RecordingLogger recorder = new();
    private readonly LoggingFileService sut;

    public LoggingFileServiceTests() => sut = new LoggingFileService(inner, new UseCaseLogger(recorder));

    public static TheoryData<string, Func<IFileService, ICallerContext, Task>> UseCases => new()
    {
        { "StartUpload", (s, c) => s.StartUploadAsync(c, new StartUploadDto(Guid.NewGuid(), "a.txt", 1, "text/plain"), Ct) },
        { "UploadChunk", (s, c) => s.UploadChunkAsync(c, new UploadChunkDto(Guid.NewGuid(), 0, new byte[] { 1 }), Ct) },
        { "CompleteUpload", (s, c) => s.CompleteUploadAsync(c, new CompleteUploadDto(Guid.NewGuid(), "hash"), Ct) },
        { "OpenDownload", (s, c) => s.OpenDownloadAsync(c, Guid.NewGuid(), Ct) },
        { "RenameFile", (s, c) => s.RenameFileAsync(c, new RenameFileDto(Guid.NewGuid(), "b.txt"), Ct) },
        { "MoveFile", (s, c) => s.MoveFileAsync(c, new MoveFileDto(Guid.NewGuid(), Guid.NewGuid()), Ct) },
        { "DeleteFile", (s, c) => s.DeleteFileAsync(c, Guid.NewGuid(), Ct) },
    };

    [Theory]
    [MemberData(nameof(UseCases))]
    public async Task UseCase_AuthenticatedCall_DelegatesAndLogsActionWithResourceId(string action, Func<IFileService, ICallerContext, Task> call)
    {
        // Arrange
        TestCaller caller = TestCaller.Authenticated();

        // Act
        await call(sut, caller);

        // Assert
        inner.ReceivedCalls().Should().ContainSingle();
        IReadOnlyDictionary<string, object?> properties = recorder.Entries.Should().ContainSingle().Which.Properties;
        properties.Should().Contain("Action", action).And.Contain("UserId", caller.UserId);
        properties["ResourceId"].Should().NotBeNull();
    }
}
