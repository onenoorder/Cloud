using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;
using Grpc.Core;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Api.Tests;

public sealed class ExceptionMappingTests
{
    /// <summary>Stands in for a third-party exception that is not an EpicCloudException.</summary>
    private sealed class UnmappedFailureException(string message) : Exception(message);

    public static TheoryData<EpicCloudException, StatusCode> KnownExceptions => new()
    {
        { new NotFoundException("x"), StatusCode.NotFound },
        { new ValidationException("x"), StatusCode.InvalidArgument },
        { new UnauthenticatedException("x"), StatusCode.Unauthenticated },
        { new PermissionDeniedException("x"), StatusCode.PermissionDenied },
        { new ConflictException("x"), StatusCode.AlreadyExists },
        { new QuotaExceededException("x"), StatusCode.ResourceExhausted },
        { new StorageException("x"), StatusCode.Internal },
        { new CryptoException("x"), StatusCode.Internal },
    };

    private readonly ExceptionMappingInterceptor _sut = new(
        new ExceptionStatusMapper(), Substitute.For<ILogger<ExceptionMappingInterceptor>>());

    [Theory]
    [MemberData(nameof(KnownExceptions))]
    public async Task UnaryServerHandler_EpicCloudException_MapsStatusCode(EpicCloudException exception, StatusCode expected)
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();

        // Act
        Func<Task<string>> act = () => _sut.UnaryServerHandler<string, string>("r", context, (_, _) => throw exception);

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(expected);
    }

    [Fact]
    public async Task UnaryServerHandler_UnknownException_ReturnsInternalWithoutLeakingMessage()
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();

        // Act
        Func<Task<string>> act = () => _sut.UnaryServerHandler<string, string>("r", context, (_, _) => throw new UnmappedFailureException("secret-detail"));

        // Assert
        RpcException error = (await act.Should().ThrowAsync<RpcException>()).Which;
        error.StatusCode.Should().Be(StatusCode.Internal);
        error.Status.Detail.Should().NotContain("secret-detail");
    }

    [Fact]
    public async Task UnaryServerHandler_InternalEpicCloudException_DoesNotLeakMessage()
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();

        // Act
        Func<Task<string>> act = () => _sut.UnaryServerHandler<string, string>("r", context, (_, _) => throw new StorageException("/data/path"));

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.Status.Detail.Should().NotContain("/data/path");
    }

    [Fact]
    public async Task UnaryServerHandler_RpcException_PassesThroughUnchanged()
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();
        RpcException original = new RpcException(new Status(StatusCode.DataLoss, "d"));

        // Act
        Func<Task<string>> act = () => _sut.UnaryServerHandler<string, string>("r", context, (_, _) => throw original);

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.Should().BeSameAs(original);
    }

    [Fact]
    public async Task UnaryServerHandler_Success_ReturnsResponse()
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();

        // Act
        string result = await _sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        result.Should().Be("ok");
    }

    [Fact]
    public async Task ServerStreamingServerHandler_NotFound_MapsStatusCode()
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();

        // Act
        Func<Task> act = () => _sut.ServerStreamingServerHandler<string, string>(
            "r", new FakeStreamWriter<string>(), context, (_, _, _) => throw new NotFoundException("x"));

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.NotFound);
    }

    [Theory]
    [InlineData(PermissionDeniedException.StorageNotApprovedCode)]
    [InlineData(PermissionDeniedException.AdminPasswordChangeRequiredCode)]
    public async Task UnaryServerHandler_PermissionDeniedWithReason_ExposesReasonInErrorCodeTrailer(string code)
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();
        PermissionDeniedException exception = new PermissionDeniedException(code, "reason");

        // Act
        Func<Task<string>> act = () => _sut.UnaryServerHandler<string, string>("r", context, (_, _) => throw exception);

        // Assert
        RpcException error = (await act.Should().ThrowAsync<RpcException>()).Which;
        error.StatusCode.Should().Be(StatusCode.PermissionDenied);
        error.Trailers.GetValue(ExceptionStatusMapper.ErrorCodeTrailer).Should().Be(code);
    }

    [Fact]
    public async Task UnaryServerHandler_InternalException_AddsNoErrorCodeTrailer()
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create();

        // Act
        Func<Task<string>> act = () => _sut.UnaryServerHandler<string, string>("r", context, (_, _) => throw new StorageException("disk"));

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.Trailers.Should().BeEmpty();
    }
}