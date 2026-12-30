namespace EpicCloud.IntegrationTests.Factories;

/// <summary>Allows only two admin calls per window.</summary>
public sealed class LowAdminLimitFactory : EpicCloudFactory
{
    public LowAdminLimitFactory() : base(new Dictionary<string, string?> { ["Api:RateLimit:AdminCalls"] = "2" })
    {
    }
}
