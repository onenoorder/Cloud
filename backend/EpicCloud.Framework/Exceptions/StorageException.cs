namespace EpicCloud.Framework.Exceptions;

public sealed class StorageException(string message, Exception? innerException = null)
    : EpicCloudException("storage", message, innerException);
