using EpicCloud.Framework.Services;

namespace EpicCloud.ArchitectureTests.Support;

/// <summary>Deliberate violation used to prove the scanner detects service interface dependencies.</summary>
public sealed class SampleServiceConsumer(IAuthService service)
{
    public IAuthService Service { get; } = service;
}
