namespace EpicCloud.Framework.Exceptions;

public sealed class ValidationException(string message, Exception? innerException = null)
    : EpicCloudException("validation", message, innerException);
