namespace EpicCloud.IntegrationTests.Factories;

/// <summary>Production-like transport: requests must be forwarded as HTTPS and HSTS is sent.</summary>
public sealed class HttpsRequiredFactory : EpicCloudFactory
{
    public HttpsRequiredFactory() : base(new Dictionary<string, string?> { ["Transport:RequireHttps"] = "true" })
    {
    }
}
