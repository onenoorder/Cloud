namespace EpicCloud.Framework.Exceptions;

public sealed class UnauthenticatedException(string message, Exception? innerException = null)
    : EpicCloudException("unauthenticated", message, innerException);
