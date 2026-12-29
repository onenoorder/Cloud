using System.Text;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace EpicCloud.Crypto;

/// <summary>HKDF (RFC 5869) over SHA3-512, independent of OS SHA-3 support.</summary>
public sealed class HkdfSha3KeyDeriver
{
    public const int DefaultKeyLength = 64;

    public byte[] Derive(byte[] masterKey, string info, int length = DefaultKeyLength) =>
        Read(CreateGenerator(masterKey, info), length);

    private static HkdfBytesGenerator CreateGenerator(byte[] masterKey, string info)
    {
        HkdfBytesGenerator generator = new HkdfBytesGenerator(new Sha3Digest(512));
        generator.Init(new HkdfParameters(masterKey, null, Encoding.UTF8.GetBytes(info)));
        return generator;
    }

    private static byte[] Read(HkdfBytesGenerator generator, int length)
    {
        byte[] output = new byte[length];
        generator.GenerateBytes(output, 0, length);
        return output;
    }
}
