using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Crypto.Digests;

namespace EpicCloud.Storage.Tests;

public sealed class Sha3TestHasher : IContentHasher
{
    public byte[] Sha3_256(ReadOnlySpan<byte> data)
    {
        Sha3Digest digest = new Sha3Digest(256);
        digest.BlockUpdate(data);
        byte[] result = new byte[32];
        digest.DoFinal(result, 0);
        return result;
    }

    public async Task<byte[]> Sha3_256Async(Stream content, CancellationToken cancellationToken)
    {
        using MemoryStream buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        return Sha3_256(buffer.ToArray());
    }
}
