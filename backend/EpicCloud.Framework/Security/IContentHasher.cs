namespace EpicCloud.Framework.Security;

public interface IContentHasher
{
    byte[] Sha3_256(ReadOnlySpan<byte> data);

    Task<byte[]> Sha3_256Async(Stream content, CancellationToken cancellationToken);
}
