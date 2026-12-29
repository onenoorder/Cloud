namespace EpicCloud.Crypto;

public sealed class CryptoOptions
{
    public const string SectionName = "Crypto";

    public string SecretPath { get; set; } = "/run/secrets/master_key";

    public string KeyFilePath { get; set; } = "/data/keys/master.key";

    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(15);

    public Argon2Options Argon2 { get; set; } = new();
}
