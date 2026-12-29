using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using Grpc.Core;

namespace EpicCloud.Api.Tests;

public sealed class AuthInterceptorTests
{
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly CallerContextAccessor _accessor = new();
    private readonly AuthInterceptor _sut;

    public AuthInterceptorTests() => _sut = new AuthInterceptor(_tokens, new BearerTokenReader(), _accessor);

    private static FakeServerCallContext ContextWith(string? authorization) =>
        FakeServerCallContext.Create(headers: authorization is null ? [] : new Metadata { { "authorization", authorization } });

    [Fact]
    public async Task UnaryServerHandler_ValidToken_SetsAuthenticatedCaller()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _tokens.ValidateAccessToken("good").Returns(userId);
        FakeServerCallContext context = ContextWith("Bearer good");

        // Act
        await _sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        ICallerContext caller = _accessor.Get(context);
        caller.IsAuthenticated.Should().BeTrue();
        caller.UserId.Should().Be(userId);
    }

    [Fact]
    public async Task UnaryServerHandler_MissingHeader_AllowsAnonymousCaller()
    {
        // Arrange
        FakeServerCallContext context = ContextWith(null);

        // Act
        string result = await _sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        result.Should().Be("ok");
        _accessor.Get(context).IsAuthenticated.Should().BeFalse();
    }

    [Theory]
    [InlineData("Bearer bad")]
    [InlineData("Basic abc")]
    public async Task UnaryServerHandler_InvalidToken_ThrowsUnauthenticated(string header)
    {
        // Arrange
        _tokens.ValidateAccessToken(Arg.Any<string>()).Returns(_ => throw new UnauthenticatedException("bad"));
        FakeServerCallContext context = ContextWith(header);

        // Act
        Func<Task<string>> act = () => _sut.UnaryServerHandler<string, string>("r", context, (_, _) => Task.FromResult("ok"));

        // Assert
        (await act.Should().ThrowAsync<RpcException>()).Which.StatusCode.Should().Be(StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task ServerStreamingServerHandler_ValidToken_SetsCallerAndContinues()
    {
        // Arrange
        _tokens.ValidateAccessToken("good").Returns(Guid.NewGuid());
        FakeServerCallContext context = ContextWith("bearer good");
        bool continued = false;

        // Act
        await _sut.ServerStreamingServerHandler<string, string>(
            "r", new FakeStreamWriter<string>(), context, (_, _, _) => { continued = true; return Task.CompletedTask; });

        // Assert
        continued.Should().BeTrue();
        _accessor.Get(context).IsAuthenticated.Should().BeTrue();
    }

    [Fact]
    public void Get_NoCallerStored_ReturnsAnonymous()
    {
        // Arrange
        FakeServerCallContext context = ContextWith(null);

        // Act
        ICallerContext caller = _accessor.Get(context);

        // Assert
        caller.IsAuthenticated.Should().BeFalse();
    }
}
