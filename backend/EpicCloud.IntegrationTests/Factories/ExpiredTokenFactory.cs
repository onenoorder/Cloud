namespace EpicCloud.IntegrationTests.Factories;

/// <summary>Issues access tokens that are already expired.</summary>
public sealed class ExpiredTokenFactory : EpicCloudFactory
{
    public ExpiredTokenFactory() : base(new Dictionary<string, string?> { ["Crypto:AccessTokenLifetime"] = "-00:01:00" })
    {
    }
}
