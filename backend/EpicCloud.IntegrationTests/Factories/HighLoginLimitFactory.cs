namespace EpicCloud.IntegrationTests.Factories;

/// <summary>Raises the login rate limit so account lockout is what stops repeated bad passwords.</summary>
public sealed class HighLoginLimitFactory : EpicCloudFactory
{
    public HighLoginLimitFactory() : base(new Dictionary<string, string?> { ["Api:RateLimit:LoginAttempts"] = "1000" })
    {
    }
}
