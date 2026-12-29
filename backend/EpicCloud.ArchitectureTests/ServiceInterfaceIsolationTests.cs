using System.Reflection;
using EpicCloud.ArchitectureTests.Support;
using EpicCloud.Framework.Services;

namespace EpicCloud.ArchitectureTests;

public sealed class ServiceInterfaceIsolationTests
{
    public static TheoryData<string> DataLayers => new(
        ["EpicCloud.Domain", "EpicCloud.Domain.Contracts", "EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Crypto"]);

    [Theory]
    [MemberData(nameof(DataLayers))]
    public void Layer_Declarations_NeverUseFrameworkServiceInterfaces(string layer)
    {
        // Arrange
        HashSet<Type> dependencies = TypeDependencyScanner.DeclaredDependenciesOf(Assembly.Load(layer));
        Type[] serviceInterfaces = [typeof(IAuthService), typeof(IFolderService), typeof(IFileService)];

        // Act
        List<Type> violations = dependencies.Intersect(serviceInterfaces).ToList();

        // Assert
        violations.Should().BeEmpty();
    }

    [Fact]
    public void Scanner_TypeThatDependsOnServiceInterface_IsDetected()
    {
        // Arrange
        Assembly self = typeof(ServiceInterfaceIsolationTests).Assembly;

        // Act
        HashSet<Type> dependencies = TypeDependencyScanner.DeclaredDependenciesOf(self);

        // Assert
        dependencies.Should().Contain(typeof(IAuthService));
    }
}
