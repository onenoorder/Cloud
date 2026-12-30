namespace EpicCloud.Framework.Exceptions;

public sealed class PermissionDeniedException : EpicCloudException
{
    public const string DefaultErrorCode = "permission_denied";
    public const string StorageNotApprovedCode = "STORAGE_NOT_APPROVED";
    public const string AdminPasswordChangeRequiredCode = "ADMIN_PASSWORD_CHANGE_REQUIRED";

    public PermissionDeniedException(string message, Exception? innerException = null)
        : base(DefaultErrorCode, message, innerException)
    {
    }

    public PermissionDeniedException(string errorCode, string message, Exception? innerException = null)
        : base(errorCode, message, innerException)
    {
    }
}
