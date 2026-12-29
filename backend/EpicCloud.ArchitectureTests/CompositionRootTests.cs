using System.Reflection;

namespace EpicCloud.ArchitectureTests;

public sealed class CompositionRootTests
{
    private static readonly string[] ConcreteProjects =
        ["EpicCloud.Api", "EpicCloud.Services", "EpicCloud.Domain", "EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Crypto"];

    public static TheoryData<string> NonHostProjects => new(["EpicCloud.Framework", "EpicCloud.Domain.Contracts", .. ConcreteProjects]);

    [Fact]
    public void Host_ReferencedProjects_IncludeEveryConcreteProject()
    {
        // Arrange
        IEnumerable<string> references = ReferencedProjects("EpicCloud.Host");

        // Act
        List<string> missing = ConcreteProjects.Except(references).ToList();

        // Assert
        missing.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(NonHostProjects))]
    public void Project_OtherThanHost_ReferencesNoConcreteProject(string project)
    {
        // Arrange
        IEnumerable<string> references = ReferencedProjects(project);

        // Act
        List<string> concrete = references.Intersect(ConcreteProjects).ToList();

        // Assert
        concrete.Should().BeEmpty();
    }

    private static IEnumerable<string> ReferencedProjects(string project) =>
        Assembly.Load(project).GetReferencedAssemblies().Select(reference => reference.Name!);
}
