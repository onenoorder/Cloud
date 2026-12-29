namespace EpicCloud.Framework.Exceptions;

public sealed class PermissionDeniedException(string message, Exception? innerException = null)
    : EpicCloudException("permission_denied", message, innerException);
