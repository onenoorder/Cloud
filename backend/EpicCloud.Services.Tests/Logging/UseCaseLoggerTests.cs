using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Services;
using EpicCloud.Services.Logging;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Logging;

public sealed class UseCaseLoggerTests
{
    private readonly RecordingLogger recorder = new();
    private readonly UseCaseLogger sut;

    public UseCaseLoggerTests() => sut = new UseCaseLogger(recorder);

    [Fact]
    public async Task RunAsync_SuccessfulUseCase_LogsStructuredSuccessEntry()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid resourceId = Guid.NewGuid();

        // Act
        await sut.RunAsync(new UseCaseContext("Demo", userId, resourceId), () => Task.CompletedTask);

        // Assert
        LogEntry entry = recorder.Entries.Should().ContainSingle().Which;
        entry.Level.Should().Be(Microsoft.Extensions.Logging.LogLevel.Information);
        entry.Properties.Should().Contain("Action", "Demo").And.Contain("UserId", userId).And.Contain("ResourceId", resourceId).And.Contain("Result", "success");
        ((double)entry.Properties["DurationMs"]!).Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task RunAsync_UseCaseWithResult_ReturnsResult()
    {
        // Arrange
        UseCaseContext context = UseCaseContext.Anonymous("Demo");

        // Act
        int result = await sut.RunAsync(context, () => Task.FromResult(5));

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public async Task RunAsync_DomainFailure_LogsErrorCodeAndRethrowsSameException()
    {
        // Arrange
        NotFoundException failure = new NotFoundException("missing secret-token");

        // Act
        Func<Task> act = () => sut.RunAsync(UseCaseContext.Anonymous("Demo"), () => Task.FromException(failure));

        // Assert
        (await act.Should().ThrowAsync<NotFoundException>()).Which.Should().BeSameAs(failure);
        LogEntry entry = recorder.Entries.Should().ContainSingle().Which;
        entry.Level.Should().Be(Microsoft.Extensions.Logging.LogLevel.Warning);
        entry.Properties.Should().Contain("Result", "failure").And.Contain("ErrorCode", "not_found");
        entry.Message.Should().NotContain("secret-token");
    }

    [Fact]
    public async Task RunAsync_UnexpectedFailure_LogsInternalErrorCodeWithoutMessage()
    {
        // Arrange
        InvalidOperationException failure = new InvalidOperationException("password=hunter2");

        // Act
        Func<Task<int>> act = () => sut.RunAsync(UseCaseContext.Anonymous("Demo"), () => Task.FromException<int>(failure));

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        recorder.Entries.Single().Properties.Should().Contain("ErrorCode", "internal");
        recorder.Entries.Single().Message.Should().NotContain("hunter2");
    }

    [Fact]
    public void For_AnonymousCaller_OmitsUserId()
    {
        // Arrange
        TestCaller caller = TestCaller.Anonymous();

        // Act
        UseCaseContext context = UseCaseContext.For(caller, "Demo");

        // Assert
        context.Should().Be(new UseCaseContext("Demo", null, null));
    }
}
