namespace EpicCloud.Framework.Exceptions;

public abstract class EpicCloudException : Exception
{
    protected EpicCloudException(string errorCode, string message, Exception? innerException = null)
        : base(message, innerException) => ErrorCode = errorCode;

    public string ErrorCode { get; }
}
