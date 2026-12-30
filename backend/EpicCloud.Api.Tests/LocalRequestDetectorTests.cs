using EpicCloud.Api.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.Tests;

public sealed class LocalRequestDetectorTests
{
    private static LocalRequestDetector Create(params string[] localHosts) =>
        new(Options.Create(new AdminOptions { LocalHosts = localHosts }));

    private static DefaultHttpContext Request(string host, string? forwardedFor = null, string? forwardedHost = null)
    {
        DefaultHttpContext context = new DefaultHttpContext();
        context.Request.Host = new HostString(host);
        if (forwardedFor is not null) context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        if (forwardedHost is not null) context.Request.Headers["X-Forwarded-Host"] = forwardedHost;
        return context;
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("localhost:8080")]
    [InlineData("LOCALHOST:8080")]
    [InlineData("127.0.0.1")]
    [InlineData("127.0.0.1:5000")]
    [InlineData("[::1]")]
    [InlineData("[::1]:8080")]
    public void IsLocal_LocalHostHeaderWithoutForwardedHeaders_ReturnsTrue(string host)
    {
        // Arrange
        LocalRequestDetector sut = Create();

        // Act
        bool result = sut.IsLocal(Request(host));

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("cloud.example.com")]
    [InlineData("cloud.example.com:443")]
    [InlineData("localhost.evil.com")]
    [InlineData("evil.com:localhost")]
    [InlineData("10.0.0.5")]
    [InlineData("[2001:db8::1]")]
    [InlineData("")]
    public void IsLocal_PublicOrUnknownHost_ReturnsFalse(string host)
    {
        // Arrange
        LocalRequestDetector sut = Create();

        // Act
        bool result = sut.IsLocal(Request(host));

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("127.0.0.1, ::1")]
    [InlineData("::ffff:127.0.0.1")]
    public void IsLocal_AllForwardedAddressesAreLoopback_ReturnsTrue(string forwardedFor)
    {
        // Arrange
        LocalRequestDetector sut = Create();

        // Act
        bool result = sut.IsLocal(Request("localhost:8080", forwardedFor));

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("203.0.113.9")]
    [InlineData("127.0.0.1, 203.0.113.9")]
    [InlineData("203.0.113.9, 127.0.0.1")]
    [InlineData("2001:db8::1")]
    [InlineData("not-an-ip")]
    [InlineData("")]
    public void IsLocal_AnyForwardedAddressIsNotLoopback_ReturnsFalse(string forwardedFor)
    {
        // Arrange
        LocalRequestDetector sut = Create();

        // Act
        bool result = sut.IsLocal(Request("localhost:8080", forwardedFor));

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsLocal_ForwardedForSentAsSeveralHeaders_ChecksEveryValue()
    {
        // Arrange
        LocalRequestDetector sut = Create();
        DefaultHttpContext context = Request("localhost");
        context.Request.Headers["X-Forwarded-For"] = new Microsoft.Extensions.Primitives.StringValues(["127.0.0.1", "203.0.113.9"]);

        // Act
        bool result = sut.IsLocal(context);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("localhost:8080", true)]
    [InlineData("cloud.example.com", false)]
    public void IsLocal_ForwardedHost_MustBeLocalToo(string forwardedHost, bool expected)
    {
        // Arrange
        LocalRequestDetector sut = Create();

        // Act
        bool result = sut.IsLocal(Request("localhost", forwardedHost: forwardedHost));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsLocal_CustomLocalHosts_ReplaceTheDefaults()
    {
        // Arrange
        LocalRequestDetector sut = Create("admin.internal");

        // Act
        bool custom = sut.IsLocal(Request("admin.internal"));
        bool defaultHost = sut.IsLocal(Request("localhost"));

        // Assert
        custom.Should().BeTrue();
        defaultHost.Should().BeFalse();
    }
}
