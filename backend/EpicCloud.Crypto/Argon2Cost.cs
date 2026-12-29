namespace EpicCloud.Crypto;

public sealed record Argon2Cost(int MemoryKiB, int Iterations, int Parallelism);
