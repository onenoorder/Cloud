using EpicCloud.Framework.Security;
using Org.BouncyCastle.Crypto.Digests;

namespace EpicCloud.Crypto;

public sealed class Sha3ContentHasher : IContentHasher
{
    private const int BufferSize = 81920;

    public byte[] Sha3_256(ReadOnlySpan<byte> data)
    {
        Sha3Digest digest = new Sha3Digest(256);
        digest.BlockUpdate(data);
        return Finish(digest);
    }

    public async Task<byte[]> Sha3_256Async(Stream content, CancellationToken cancellationToken)
    {
        Sha3Digest digest = new Sha3Digest(256);
        await FeedAsync(content, digest, cancellationToken);
        return Finish(digest);
    }

    private static async Task FeedAsync(Stream content, Sha3Digest digest, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[BufferSize];
        int read;
        while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
            digest.BlockUpdate(buffer, 0, read);
    }

    private static byte[] Finish(Sha3Digest digest)
    {
        byte[] hash = new byte[digest.GetDigestSize()];
        digest.DoFinal(hash, 0);
        return hash;
    }
}
