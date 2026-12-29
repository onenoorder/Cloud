namespace EpicCloud.Services.Auth;

internal enum LoginOutcome
{
    UnknownUser,
    LockedOut,
    WrongPassword,
    Success,
}
