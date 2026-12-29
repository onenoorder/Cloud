namespace EpicCloud.Framework.Security;

public interface IMasterKeyProvider
{
    /// <summary>Returns the 32-byte master key (secret, stored file or generated).</summary>
    byte[] GetMasterKey();
}
