using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Logging;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Logging;

public sealed class LoggingFolderServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly IFolderService inner = Substitute.For<IFolderService>();
    private readonly RecordingLogger recorder = new();
    private readonly LoggingFolderService sut;

    public LoggingFolderServiceTests() => sut = new LoggingFolderService(inner, new UseCaseLogger(recorder));

    public static TheoryData<string, Func<IFolderService, ICallerContext, Task>> UseCases => new()
    {
        { "GetRoot", (s, c) => s.GetRootAsync(c, Ct) },
        { "ListFolder", (s, c) => s.ListFolderAsync(c, Guid.NewGuid(), Ct) },
        { "CreateFolder", (s, c) => s.CreateFolderAsync(c, new CreateFolderDto(Guid.NewGuid(), "docs"), Ct) },
        { "RenameFolder", (s, c) => s.RenameFolderAsync(c, new RenameFolderDto(Guid.NewGuid(), "docs"), Ct) },
        { "MoveFolder", (s, c) => s.MoveFolderAsync(c, new MoveFolderDto(Guid.NewGuid(), Guid.NewGuid()), Ct) },
        { "DeleteFolder", (s, c) => s.DeleteFolderAsync(c, Guid.NewGuid(), Ct) },
        { "EnsureFolderPath", (s, c) => s.EnsureFolderPathAsync(c, new EnsureFolderPathDto(Guid.NewGuid(), ["a"]), Ct) },
    };

    [Theory]
    [MemberData(nameof(UseCases))]
    public async Task UseCase_AuthenticatedCall_DelegatesAndLogsUserAndAction(string action, Func<IFolderService, ICallerContext, Task> call)
    {
        // Arrange
        TestCaller caller = TestCaller.Authenticated();

        // Act
        await call(sut, caller);

        // Assert
        inner.ReceivedCalls().Should().ContainSingle();
        recorder.Entries.Should().ContainSingle().Which.Properties.Should().Contain("Action", action).And.Contain("UserId", caller.UserId);
    }
}
