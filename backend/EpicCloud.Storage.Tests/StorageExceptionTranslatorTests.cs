using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EpicCloud.Storage.Tests;

public sealed class StorageExceptionTranslatorTests
{
    private readonly StorageExceptionTranslator _translator = new();

    [Fact]
    public async Task RunAsync_IoException_ThrowsStorageExceptionWithInner()
    {
        // Arrange
        IOException inner = new IOException("disk");

        // Act
        Func<Task> act = () => _translator.RunAsync(() => throw inner);

        // Assert
        (await act.Should().ThrowAsync<StorageException>()).Which.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public async Task RunAsync_UnauthorizedAccess_ThrowsStorageExceptionWithInner()
    {
        // Arrange
        UnauthorizedAccessException inner = new UnauthorizedAccessException();

        // Act
        Func<Task<int>> act = () => _translator.RunAsync<int>(() => throw inner);

        // Assert
        (await act.Should().ThrowAsync<StorageException>()).Which.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public async Task RunAsync_FileNotFound_ThrowsNotFoundWithInner()
    {
        // Arrange
        FileNotFoundException inner = new FileNotFoundException();

        // Act
        Func<Task> act = () => _translator.RunAsync(() => throw inner);

        // Assert
        (await act.Should().ThrowAsync<NotFoundException>()).Which.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public async Task RunAsync_DirectoryNotFound_ThrowsNotFoundWithInner()
    {
        // Arrange
        DirectoryNotFoundException inner = new DirectoryNotFoundException();

        // Act
        Func<Task> act = () => _translator.Run(() => throw inner);

        // Assert
        (await act.Should().ThrowAsync<NotFoundException>()).Which.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public async Task RunAsync_EpicCloudException_PassesThroughUnchanged()
    {
        // Arrange
        ConflictException original = new ConflictException("c");

        // Act
        Func<Task> act = () => _translator.RunAsync(() => throw original);

        // Assert
        (await act.Should().ThrowAsync<ConflictException>()).Which.Should().BeSameAs(original);
    }

    [Fact]
    public async Task Run_Function_ReturnsValue()
    {
        // Arrange
        Func<int> function = () => 42;

        // Act
        int result = await _translator.Run(function);

        // Assert
        result.Should().Be(42);
    }
}
