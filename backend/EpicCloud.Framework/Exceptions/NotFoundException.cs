namespace EpicCloud.Framework.Exceptions;

public sealed class NotFoundException(string message, Exception? innerException = null)
    : EpicCloudException("not_found", message, innerException);
