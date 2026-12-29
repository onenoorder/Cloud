namespace EpicCloud.Framework.Exceptions;

public sealed class ConflictException(string message, Exception? innerException = null)
    : EpicCloudException("conflict", message, innerException);
