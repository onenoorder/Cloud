using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Contracts;

public class UploadSessionEntityTests
{
    [Fact]
    public void Append_ExpectedOffset_AdvancesReceivedBytes()
    {
        // Arrange
        UploadSession session = new UploadSessionBuilder().Build();

        // Act
        session.Append(0, 4);

        // Assert
        session.ReceivedBytes.Should().Be(4);
    }

    [Fact]
    public void Append_LastChunk_CompletesSession()
    {
        // Arrange
        UploadSession session = new UploadSessionBuilder().Received(6).Build();

        // Act
        session.Append(6, 4);

        // Assert
        session.IsComplete.Should().BeTrue();
    }

    [Fact]
    public void Append_WrongOffset_ThrowsConflict()
    {
        // Arrange
        UploadSession session = new UploadSessionBuilder().Build();

        // Act
        Action act = () => session.Append(3, 1);

        // Assert
        act.Should().Throw<ConflictException>();
    }

    [Theory]
    [InlineData(11)]
    [InlineData(-1)]
    public void Append_InvalidLength_ThrowsValidation(int length)
    {
        // Arrange
        UploadSession session = new UploadSessionBuilder().Build();

        // Act
        Action act = () => session.Append(0, length);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void Start_NewSession_HasNoBytesAndExpiresAtGivenTime()
    {
        // Arrange

        // Act
        UploadSession result = UploadSession.Start(Guid.NewGuid(), Guid.NewGuid(), ItemName.Create("a"), "text/plain", FileSize.Create(1), TestClock.Now);

        // Assert
        result.Should().BeEquivalentTo(new { ReceivedBytes = 0L, IsComplete = false });
        result.IsExpired(TestClock.Now).Should().BeTrue();
    }
}
