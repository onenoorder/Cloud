using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Domain.Tests.Support;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Tests.Contracts;

public class UserEntityTests
{
    [Fact]
    public void Register_NewUser_HasNoFailedLogins()
    {
        // Arrange

        // Act
        User result = User.Register(UserName.Create("alice"), "hash", Guid.NewGuid(), 10, TestClock.Now);

        // Assert
        result.Should().BeEquivalentTo(new { FailedLoginCount = 0, QuotaBytes = 10L, LockedUntil = (DateTimeOffset?)null, CreatedAt = TestClock.Now });
    }

    [Fact]
    public void RegisterFailedLogin_BelowThreshold_DoesNotLock()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        user.RegisterFailedLogin(TestClock.Now);

        // Assert
        user.IsLockedOut(TestClock.Now).Should().BeFalse();
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(20, 15)]
    public void RegisterFailedLogin_AtOrAboveThreshold_LocksWithBackoff(int failures, int expectedMinutes)
    {
        // Arrange
        User user = Restored(failures - 1, null);

        // Act
        user.RegisterFailedLogin(TestClock.Now);

        // Assert
        user.LockedUntil.Should().Be(TestClock.Now.AddMinutes(expectedMinutes));
        user.IsLockedOut(TestClock.Now).Should().BeTrue();
    }

    [Fact]
    public void RegisterSuccessfulLogin_LockedUser_ResetsCounterAndLock()
    {
        // Arrange
        User user = Restored(7, TestClock.Now.AddMinutes(9));

        // Act
        user.RegisterSuccessfulLogin();

        // Assert
        user.Should().BeEquivalentTo(new { FailedLoginCount = 0, LockedUntil = (DateTimeOffset?)null });
    }

    [Fact]
    public void ChangePasswordHash_NewHash_ReplacesHash()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        user.ChangePasswordHash("new");

        // Assert
        user.PasswordHash.Should().Be("new");
    }

    private static User Restored(int failures, DateTimeOffset? lockedUntil) =>
        User.Restore(new UserProfile(Guid.NewGuid(), UserName.Create("alice"), Guid.NewGuid(), 10, UserRole.User), "hash", TestClock.Now, new UserAccess(true, false), new LoginAttempts(failures, lockedUntil));

    [Fact]
    public void Register_NewUser_IsUnapprovedRegularUserWithRootFolder()
    {
        // Arrange
        Guid rootId = Guid.NewGuid();

        // Act
        User result = User.Register(UserName.Create("alice"), "hash", rootId, 10, TestClock.Now);

        // Assert
        result.Should().BeEquivalentTo(new { Role = UserRole.User, StorageApproved = false, MustChangePassword = false, RootFolderId = (Guid?)rootId, IsAdmin = false });
    }

    [Fact]
    public void CreateAdmin_NewAdmin_HasNoRootFolderAndMustChangePassword()
    {
        // Arrange

        // Act
        User result = User.CreateAdmin(UserName.Create("admin"), "hash", TestClock.Now);

        // Assert
        result.Should().BeEquivalentTo(new { Role = UserRole.Admin, StorageApproved = false, MustChangePassword = true, RootFolderId = (Guid?)null, QuotaBytes = 0L, IsAdmin = true });
    }

    [Fact]
    public void EnsureCanStore_UnapprovedUser_ThrowsPermissionDeniedWithApprovalCode()
    {
        // Arrange
        User user = User.Register(UserName.Create("alice"), "hash", Guid.NewGuid(), 10, TestClock.Now);

        // Act
        Action act = user.EnsureCanStore;

        // Assert
        act.Should().Throw<PermissionDeniedException>().Which.ErrorCode.Should().Be(PermissionDeniedException.StorageNotApprovedCode);
    }

    [Fact]
    public void EnsureCanStore_ApprovedUser_DoesNotThrow()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        Action act = user.EnsureCanStore;

        // Assert
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SetStorageApproved_RegularUser_StoresFlag(bool approved)
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        user.SetStorageApproved(approved);

        // Assert
        user.StorageApproved.Should().Be(approved);
    }

    [Fact]
    public void SetStorageApproved_Admin_ThrowsPermissionDenied()
    {
        // Arrange
        User admin = User.CreateAdmin(UserName.Create("admin"), "hash", TestClock.Now);

        // Act
        Action act = () => admin.SetStorageApproved(true);

        // Assert
        act.Should().Throw<PermissionDeniedException>();
    }

    [Fact]
    public void SetQuota_RegularUser_StoresQuota()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        user.SetQuota(4096);

        // Assert
        user.QuotaBytes.Should().Be(4096);
    }

    [Fact]
    public void SetQuota_NegativeValue_ThrowsValidation()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        Action act = () => user.SetQuota(-1);

        // Assert
        act.Should().Throw<ValidationException>();
    }

    [Fact]
    public void SetQuota_Admin_ThrowsPermissionDenied()
    {
        // Arrange
        User admin = User.CreateAdmin(UserName.Create("admin"), "hash", TestClock.Now);

        // Act
        Action act = () => admin.SetQuota(1);

        // Assert
        act.Should().Throw<PermissionDeniedException>();
    }

    [Fact]
    public void EnsureDeletable_Admin_ThrowsPermissionDenied()
    {
        // Arrange
        User admin = User.CreateAdmin(UserName.Create("admin"), "hash", TestClock.Now);

        // Act
        Action act = admin.EnsureDeletable;

        // Assert
        act.Should().Throw<PermissionDeniedException>();
    }

    [Fact]
    public void EnsureDeletable_RegularUser_DoesNotThrow()
    {
        // Arrange
        User user = new UserBuilder().Build();

        // Act
        Action act = user.EnsureDeletable;

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void RequireRootFolderId_Admin_ThrowsNotFound()
    {
        // Arrange
        User admin = User.CreateAdmin(UserName.Create("admin"), "hash", TestClock.Now);

        // Act
        Func<Guid> act = admin.RequireRootFolderId;

        // Assert
        act.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void RequireRootFolderId_RegularUser_ReturnsRootFolder()
    {
        // Arrange
        Guid rootId = Guid.NewGuid();
        User user = User.Register(UserName.Create("alice"), "hash", rootId, 10, TestClock.Now);

        // Act
        Guid result = user.RequireRootFolderId();

        // Assert
        result.Should().Be(rootId);
    }

    [Fact]
    public void ChangePasswordHash_AdminMustChangePassword_ClearsFlag()
    {
        // Arrange
        User admin = User.CreateAdmin(UserName.Create("admin"), "hash", TestClock.Now);

        // Act
        admin.ChangePasswordHash("new");

        // Assert
        admin.MustChangePassword.Should().BeFalse();
    }

    [Fact]
    public void ResetPasswordHash_LockedUser_ReplacesHashForcesChangeAndClearsLock()
    {
        // Arrange
        User user = Restored(7, TestClock.Now.AddMinutes(9));

        // Act
        user.ResetPasswordHash("default");

        // Assert
        user.Should().BeEquivalentTo(new { PasswordHash = "default", MustChangePassword = true, FailedLoginCount = 0, LockedUntil = (DateTimeOffset?)null });
    }
}