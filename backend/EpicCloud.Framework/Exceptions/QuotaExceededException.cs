namespace EpicCloud.Framework.Exceptions;

public sealed class QuotaExceededException(string message, Exception? innerException = null)
    : EpicCloudException("quota_exceeded", message, innerException);
