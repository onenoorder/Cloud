using EpicCloud.Persistence.Configurations;
using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.RateLimiting;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using System.Reflection;

namespace EpicCloud.ArchitectureTests;

public sealed class LayerReferenceTests
{
    public static TheoryData<string, string[]> ForbiddenReferences => new()
    {
        { "EpicCloud.Api", ["EpicCloud.Domain", "EpicCloud.Domain.Contracts", "EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Services", "EpicCloud.Crypto"] },
        { "EpicCloud.Services", ["EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Crypto", "EpicCloud.Api", "EpicCloud.Domain"] },
        { "EpicCloud.Domain", ["EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Api", "EpicCloud.Services", "EpicCloud.Crypto"] },
        { "EpicCloud.Domain.Contracts", ["EpicCloud.Domain", "EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Api", "EpicCloud.Services", "EpicCloud.Crypto"] },
        { "EpicCloud.Persistence", ["EpicCloud.Services", "EpicCloud.Api", "EpicCloud.Storage", "EpicCloud.Domain", "EpicCloud.Crypto"] },
        { "EpicCloud.Storage", ["EpicCloud.Services", "EpicCloud.Api", "EpicCloud.Persistence", "EpicCloud.Domain", "EpicCloud.Crypto"] },
        { "EpicCloud.Crypto", ["EpicCloud.Domain", "EpicCloud.Domain.Contracts", "EpicCloud.Services", "EpicCloud.Api", "EpicCloud.Persistence", "EpicCloud.Storage"] },
        { "EpicCloud.Framework", ["EpicCloud.Domain", "EpicCloud.Domain.Contracts", "EpicCloud.Services", "EpicCloud.Api", "EpicCloud.Persistence", "EpicCloud.Storage", "EpicCloud.Crypto"] },
    };

    [Theory]
    [MemberData(nameof(ForbiddenReferences))]
    public void Layer_ForbiddenProject_IsNotReferenced(string layer, string[] forbidden)
    {
        // Arrange
        IEnumerable<string> references = ReferencedProjects(layer);

        // Act
        List<string> violations = references.Intersect(forbidden).ToList();

        // Assert
        violations.Should().BeEmpty();
    }

    [Theory]
    [InlineData("EpicCloud.Api")]
    [InlineData("EpicCloud.Services")]
    [InlineData("EpicCloud.Domain")]
    [InlineData("EpicCloud.Persistence")]
    [InlineData("EpicCloud.Storage")]
    [InlineData("EpicCloud.Crypto")]
    public void ExceptionTypes_PublicTypes_NeverDeriveFromRawFrameworkExceptionsDirectly(string layer)
    {
        // Arrange
        IEnumerable<Type> types = Assembly.Load(layer).GetTypes().Where(type => typeof(Exception).IsAssignableFrom(type));

        // Act
        List<Type> rawDerived = types.Where(type => type.BaseType == typeof(Exception)).ToList();

        // Assert
        rawDerived.Should().BeEmpty();
    }

    private static IEnumerable<string> ReferencedProjects(string layer) =>
        Assembly.Load(layer).GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("EpicCloud.", StringComparison.Ordinal));
}
