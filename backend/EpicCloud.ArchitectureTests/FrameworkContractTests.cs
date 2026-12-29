using System.Reflection;
using System.Runtime.CompilerServices;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.ArchitectureTests;

public sealed class FrameworkContractTests
{
    private const string FrameworkName = "EpicCloud.Framework";

    private static readonly string[] ImplementationLayers =
        ["EpicCloud.Api", "EpicCloud.Services", "EpicCloud.Domain", "EpicCloud.Domain.Contracts", "EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Crypto"];

    [Fact]
    public void Framework_ConcreteTypes_AreExceptionsOrRecords()
    {
        // Arrange
        IEnumerable<Type> concrete = FrameworkTypes().Where(IsConcrete);

        // Act
        List<Type> violations = concrete.Where(type => !IsException(type) && !IsRecord(type)).ToList();

        // Assert
        violations.Should().BeEmpty();
    }

    [Fact]
    public void Framework_ConcreteTypes_ImplementNoFrameworkInterface()
    {
        // Arrange
        IEnumerable<Type> concrete = FrameworkTypes().Where(IsConcrete);

        // Act
        List<Type> violations = concrete.Where(type => type.GetInterfaces().Any(IsFrameworkInterface)).ToList();

        // Assert
        violations.Should().BeEmpty();
    }

    [Fact]
    public void Framework_ServiceInterfaces_ArePublicInterfaces()
    {
        // Arrange
        string[] expected = ["IAuthService", "IFolderService", "IFileService"];

        // Act
        List<string> found = FrameworkTypes().Where(type => type.IsInterface && type.IsPublic).Select(type => type.Name).ToList();

        // Assert
        found.Should().Contain(expected);
    }

    [Theory]
    [MemberData(nameof(Layers))]
    public void Layer_PublicServiceInterfaces_AreNotDeclaredOutsideFramework(string layer)
    {
        // Arrange
        IEnumerable<Type> publicInterfaces = Assembly.Load(layer).GetExportedTypes().Where(type => type.IsInterface);

        // Act
        List<Type> serviceInterfaces = publicInterfaces.Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal)).ToList();

        // Assert
        serviceInterfaces.Should().BeEmpty();
    }

    public static TheoryData<string> Layers => new(ImplementationLayers);

    private static IEnumerable<Type> FrameworkTypes() =>
        Assembly.Load(FrameworkName).GetTypes().Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), false));

    private static bool IsConcrete(Type type) => (type.IsClass || type.IsValueType) && !type.IsAbstract && !type.IsEnum;

    private static bool IsException(Type type) => typeof(EpicCloudException).IsAssignableFrom(type);

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null || type.GetProperty("EqualityContract", BindingFlags.NonPublic | BindingFlags.Instance) is not null;

    private static bool IsFrameworkInterface(Type type) => type.Assembly.GetName().Name == FrameworkName;
}
