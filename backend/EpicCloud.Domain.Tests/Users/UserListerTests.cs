using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Repositories;
using EpicCloud.Domain.Tests.Support;

namespace EpicCloud.Domain.Tests.Users;

public class UserListerTests
{
    private readonly DomainTestContext context = new();

    [Fact]
    public async Task ListAsync_UsersAndAdmin_ReturnsRegularUsersWithUsedBytes()
    {
        // Arrange
        User alice = new UserBuilder().Build();
        User bob = new UserBuilder().Build();
        User admin = new UserBuilder().AsAdmin().Build();
        context.Users.ListAsync(Arg.Any<CancellationToken>()).Returns([alice, admin, bob]);
        context.Files.SumSizesByOwnerAsync(Arg.Any<CancellationToken>()).Returns(new Dictionary<Guid, long> { [alice.Id] = 42 });

        // Act
        IReadOnlyList<UserUsage> result = await context.Lister.ListAsync(CancellationToken.None);

        // Assert
        result.Should().Equal(new UserUsage(alice, 42), new UserUsage(bob, 0));
    }
}
