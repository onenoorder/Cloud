namespace EpicCloud.Crypto;

public sealed class Argon2Options
{
    public int MemoryKiB { get; set; } = 65536;

    public int Iterations { get; set; } = 3;

    public int Parallelism { get; set; } = 1;

    public int SaltLength { get; set; } = 16;

    public int HashLength { get; set; } = 32;
}
