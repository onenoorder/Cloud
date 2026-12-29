using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using EpicCloud.Framework.Security;

namespace EpicCloud.Crypto;

/// <summary>HMAC-SHA-512 signer using a key derived from the master key with HKDF-SHA3-512 (info 'token').</summary>
public sealed class HmacTokenSigner
{
    private const string KeyInfo = "token";
    private readonly Lazy<byte[]> _key;

    public HmacTokenSigner(IMasterKeyProvider masterKeyProvider, HkdfSha3KeyDeriver deriver) =>
        _key = new Lazy<byte[]>(() => deriver.Derive(masterKeyProvider.GetMasterKey(), KeyInfo));

    public string Sign(string data) => Base64Url.EncodeToString(Compute(data));

    public bool IsValid(string data, string signature) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Sign(data)), Encoding.UTF8.GetBytes(signature));

    private byte[] Compute(string data) => HMACSHA512.HashData(_key.Value, Encoding.ASCII.GetBytes(data));
}
