using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Persistence.Tests;

public sealed class MapperTests
{
    [Fact]
    public void UserMapper_RoundTrip_PreservesEntity()
    {
        // Arrange
        UserMapper mapper = new UserMapper();
        User user = TestData.NewUser("Alice");
        user.RegisterFailedLogin(TestData.Now);

        // Act
        User restored = mapper.ToDomain(mapper.ToRecord(user));

        // Assert
        restored.Should().BeEquivalentTo(user);
    }

    [Fact]
    public void UserMapper_ToRecord_StoresNormalizedName()
    {
        // Arrange
        UserMapper mapper = new UserMapper();

        // Act
        UserRecord record = mapper.ToRecord(TestData.NewUser("Alice"));

        // Assert
        record.UserNameNormalized.Should().Be("alice");
    }

    [Fact]
    public void FolderMapper_RoundTrip_PreservesEntity()
    {
        // Arrange
        FolderMapper mapper = new FolderMapper();
        Folder folder = TestData.NewFolder(Guid.NewGuid(), Guid.NewGuid(), "Docs");

        // Act
        Folder restored = mapper.ToDomain(mapper.ToRecord(folder));

        // Assert
        restored.Should().BeEquivalentTo(folder);
    }

    [Fact]
    public void FolderMapper_ToRecord_StoresNormalizedName()
    {
        // Arrange
        FolderMapper mapper = new FolderMapper();

        // Act
        FolderRecord record = mapper.ToRecord(TestData.NewFolder(Guid.NewGuid(), Guid.NewGuid(), "Docs"));

        // Assert
        record.NameNormalized.Should().Be("docs");
    }

    [Fact]
    public void FileMapper_RoundTrip_PreservesEntity()
    {
        // Arrange
        FileMapper mapper = new FileMapper();
        FileItem file = TestData.NewFile(Guid.NewGuid(), Guid.NewGuid(), "Report.PDF", 1234);

        // Act
        FileItem restored = mapper.ToDomain(mapper.ToRecord(file));

        // Assert
        restored.Should().BeEquivalentTo(file);
    }

    [Fact]
    public void FileMapper_CopyTo_UpdatesMutableFieldsOnly()
    {
        // Arrange
        FileMapper mapper = new FileMapper();
        FileItem file = TestData.NewFile(Guid.NewGuid(), Guid.NewGuid());
        FileRecord record = mapper.ToRecord(file);
        file.Rename(EpicCloud.Domain.Contracts.ValueObjects.ItemName.Create("New.txt"), TestData.Now.AddHours(1));

        // Act
        mapper.CopyTo(file, record);

        // Assert
        (record.Name, record.NameNormalized, record.SizeBytes).Should().Be(("New.txt", "new.txt", 10));
    }

    [Fact]
    public void UploadSessionMapper_RoundTrip_PreservesEntity()
    {
        // Arrange
        UploadSessionMapper mapper = new UploadSessionMapper();
        UploadSession session = TestData.NewSession(Guid.NewGuid(), Guid.NewGuid());
        session.Append(0, 25);

        // Act
        UploadSession restored = mapper.ToDomain(mapper.ToRecord(session));

        // Assert
        restored.Should().BeEquivalentTo(session);
    }

    [Fact]
    public void RefreshTokenMapper_RoundTrip_PreservesEntity()
    {
        // Arrange
        RefreshTokenMapper mapper = new RefreshTokenMapper();
        RefreshToken token = TestData.NewToken(Guid.NewGuid());
        token.Revoke(TestData.Now);

        // Act
        RefreshToken restored = mapper.ToDomain(mapper.ToRecord(token));

        // Assert
        restored.Should().BeEquivalentTo(token);
    }

    [Fact]
    public void ToDomainOrNull_NullRecord_ReturnsNull()
    {
        // Arrange
        FolderMapper mapper = new FolderMapper();

        // Act
        Folder? result = mapper.ToDomainOrNull<FolderRecord, Folder>(null);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void UserMapper_AdminRoundTrip_PreservesRoleFlagsAndMissingRoot()
    {
        // Arrange
        UserMapper mapper = new UserMapper();
        User admin = TestData.NewAdmin();

        // Act
        User restored = mapper.ToDomain(mapper.ToRecord(admin));

        // Assert
        restored.Should().BeEquivalentTo(admin);
        restored.RootFolderId.Should().BeNull();
    }
}