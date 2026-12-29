using EpicCloud.Framework.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace EpicCloud.Crypto;

/// <summary>Resolves the master key: docker secret, then stored key file, then a newly generated key.</summary>
public sealed class MasterKeyProvider : IMasterKeyProvider
{
    private readonly CryptoOptions _options;
    private readonly MasterKeyFile _file;
    private readonly MasterKeyCodec _codec;
    private readonly ILogger<MasterKeyProvider> _logger;
    private readonly Lazy<byte[]> _key;

    public MasterKeyProvider(
        IOptions<CryptoOptions> options, MasterKeyFile file, MasterKeyCodec codec, ILogger<MasterKeyProvider> logger)
    {
        (_options, _file, _codec, _logger) = (options.Value, file, codec, logger);
        _key = new Lazy<byte[]>(Resolve);
    }

    public byte[] GetMasterKey() => (byte[])_key.Value.Clone();

    private byte[] Resolve() => ReadFrom(_options.SecretPath, "secret") ?? ReadFrom(_options.KeyFilePath, "key file") ?? Generate();

    private byte[]? ReadFrom(string path, string source)
    {
        string? text = _file.ReadOrNull(path);
        return text is null ? null : _codec.Decode(text, source);
    }

    private byte[] Generate()
    {
        byte[] key = RandomNumberGenerator.GetBytes(MasterKeyCodec.KeyLength);
        _file.WriteAtomically(_options.KeyFilePath, _codec.Encode(key));
        _logger.LogWarning("No master key secret found; generated a new key at {KeyFilePath}. Back it up.", _options.KeyFilePath);
        return key;
    }
}
