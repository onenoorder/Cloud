namespace EpicCloud.IntegrationTests.Support;

/// <summary>All integration test classes share one collection so they run serially (settings are process-wide environment variables).</summary>
public static class IntegrationCollection
{
    public const string Name = "EpicCloud host";
}
