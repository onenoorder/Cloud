namespace EpicCloud.IntegrationTests.Factories;

/// <summary>Provides a master key secret that is not valid base64 of 32 bytes.</summary>
public sealed class InvalidMasterKeyFactory : EpicCloudFactory
{
    public const string SecretContent = "this-is-not-a-valid-master-key-SENTINEL";

    public InvalidMasterKeyFactory() : base(new Dictionary<string, string?>(), SecretContent)
    {
    }
}
