namespace EpicCloud.Framework.Exceptions;

public sealed class CryptoException(string message, Exception? innerException = null)
    : EpicCloudException("crypto", message, innerException);
