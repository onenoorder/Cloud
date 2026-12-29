using System.Text;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace EpicCloud.Crypto;

public sealed class Argon2Deriver
{
    public byte[] Derive(string password, Argon2Cost cost, byte[] salt, int hashLength)
    {
        Argon2BytesGenerator generator = new Argon2BytesGenerator();
        generator.Init(BuildParameters(cost, salt));
        byte[] output = new byte[hashLength];
        generator.GenerateBytes(Encoding.UTF8.GetBytes(password), output);
        return output;
    }

    private static Argon2Parameters BuildParameters(Argon2Cost cost, byte[] salt) =>
        new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
            .WithVersion(Argon2Parameters.Version13)
            .WithMemoryAsKB(cost.MemoryKiB)
            .WithIterations(cost.Iterations)
            .WithParallelism(cost.Parallelism)
            .WithSalt(salt)
            .Build();
}
