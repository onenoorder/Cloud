namespace EpicCloud.Services.Auth;

internal enum LoginOutcome
{
    UnknownUser,
    RemoteAdmin,
    LockedOut,
    WrongPassword,
    Success,
}
