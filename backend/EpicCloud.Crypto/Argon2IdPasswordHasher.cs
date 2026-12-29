using System.Security.Cryptography;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Options;

namespace EpicCloud.Crypto;

public sealed class Argon2IdPasswordHasher : IPasswordHasher
{
    private readonly Argon2Options _options;
    private readonly Argon2Deriver _deriver;

    public Argon2IdPasswordHasher(IOptions<CryptoOptions> options, Argon2Deriver deriver) =>
        (_options, _deriver) = (options.Value.Argon2, deriver);

    public string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(_options.SaltLength);
        Argon2Cost cost = new Argon2Cost(_options.MemoryKiB, _options.Iterations, _options.Parallelism);
        return new Argon2Hash(cost, salt, _deriver.Derive(password, cost, salt, _options.HashLength)).Encode();
    }

    public bool Verify(string password, string passwordHash)
    {
        Argon2Hash? stored = Argon2Hash.TryParse(passwordHash);
        return stored is not null && Matches(password, stored);
    }

    private bool Matches(string password, Argon2Hash stored)
    {
        byte[]? actual = TryDerive(password, stored);
        return actual is not null && CryptographicOperations.FixedTimeEquals(actual, stored.Hash);
    }

    private byte[]? TryDerive(string password, Argon2Hash stored)
    {
        try
        {
            return _deriver.Derive(password, stored.Cost, stored.Salt, stored.Hash.Length);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IndexOutOfRangeException)
        {
            return null;
        }
    }
}
