namespace EpicCloud.Framework.Security;

public interface ITokenService
{
    AccessToken CreateAccessToken(Guid userId);

    /// <summary>Returns the user id of a valid token; throws UnauthenticatedException otherwise.</summary>
    Guid ValidateAccessToken(string token);

    RefreshTokenPair CreateRefreshToken();

    string HashRefreshToken(string token);
}
