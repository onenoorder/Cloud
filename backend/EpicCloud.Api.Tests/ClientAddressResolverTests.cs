using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using System.Net;
using EpicCloud.Api.Grpc;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using Grpc.Core;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Google.Protobuf;

namespace EpicCloud.Api.Tests;

public sealed class ClientAddressResolverTests
{
    private readonly ClientAddressResolver _sut = new();

    [Theory]
    [InlineData("203.0.113.5", "203.0.113.5")]
    [InlineData("203.0.113.5, 10.0.0.1", "203.0.113.5")]
    [InlineData("  198.51.100.7 ,10.0.0.1", "198.51.100.7")]
    public void Resolve_ForwardedHeader_ReturnsFirstValue(string header, string expected)
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create(headers: new Metadata { { "x-forwarded-for", header } });

        // Act
        string address = _sut.Resolve(context);

        // Assert
        address.Should().Be(expected);
    }

    [Fact]
    public void Resolve_NoForwardedHeader_UsesRemoteAddress()
    {
        // Arrange
        DefaultHttpContext http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.9");
        FakeServerCallContext context = FakeServerCallContext.Create(httpContext: http);

        // Act
        string address = _sut.Resolve(context);

        // Assert
        address.Should().Be("192.0.2.9");
    }

    [Fact]
    public void Resolve_NoForwardedHeaderAndNoRemoteAddress_ReturnsUnknown()
    {
        // Arrange
        FakeServerCallContext context = FakeServerCallContext.Create(httpContext: new DefaultHttpContext());

        // Act
        string address = _sut.Resolve(context);

        // Assert
        address.Should().Be("unknown");
    }
}
