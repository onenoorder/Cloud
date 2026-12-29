using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Dtos;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using EpicCloud.Services.Auth;
using EpicCloud.Services.Tests.Support;

namespace EpicCloud.Services.Tests.Auth;

public sealed class LoginTimingEqualizerTests
{
    [Fact]
    public void VerifyAgainstDummy_CalledTwice_AlwaysFalseAndHashesDummyOnce()
    {
        // Arrange
        IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
        hasher.Hash(Arg.Any<string>()).Returns("dummy");
        hasher.Verify(Arg.Any<string>(), "dummy").Returns(true);
        LoginTimingEqualizer sut = new LoginTimingEqualizer(hasher);

        // Act
        bool[] results = new[] { sut.VerifyAgainstDummy("pw"), sut.VerifyAgainstDummy("pw") };

        // Assert
        results.Should().OnlyContain(r => !r);
        hasher.Received(1).Hash(Arg.Any<string>());
        hasher.Received(2).Verify("pw", "dummy");
    }
}
