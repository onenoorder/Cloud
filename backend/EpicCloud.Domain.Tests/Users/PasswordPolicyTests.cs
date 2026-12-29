using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Passwords;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Domain.Users;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Tests.Users;

public class PasswordPolicyTests
{
    private readonly ICommonPasswordList commonPasswords = Substitute.For<ICommonPasswordList>();

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    [InlineData("elevenchars")]
    public void EnsureAcceptable_TooShort_ThrowsValidation(string password)
    {
        // Arrange
        PasswordPolicy sut = new PasswordPolicy(commonPasswords);

        // Act
        Action act = () => sut.EnsureAcceptable(password);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void EnsureAcceptable_CommonPassword_ThrowsValidation()
    {
        // Arrange
        commonPasswords.Contains("commonpassword1").Returns(true);
        PasswordPolicy sut = new PasswordPolicy(commonPasswords);

        // Act
        Action act = () => sut.EnsureAcceptable("commonpassword1");

        // Assert
        act.Should().Throw<ValidationException>().WithMessage("*common*");
    }

    [Fact]
    public void EnsureAcceptable_LongUncommonPassword_DoesNotThrow()
    {
        // Arrange
        PasswordPolicy sut = new PasswordPolicy(commonPasswords);

        // Act
        Action act = () => sut.EnsureAcceptable("twelve chars!");

        // Assert
        act.Should().NotThrow();
    }
}
