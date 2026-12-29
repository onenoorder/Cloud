namespace EpicCloud.IntegrationTests.Factories;

/// <summary>Allows only three login attempts per window.</summary>
public sealed class LowLoginLimitFactory : EpicCloudFactory
{
    public LowLoginLimitFactory() : base(new Dictionary<string, string?> { ["Api:RateLimit:LoginAttempts"] = "3" })
    {
    }
}
