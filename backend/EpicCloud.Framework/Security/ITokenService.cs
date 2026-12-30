namespace EpicCloud.Framework.Security;

public interface ITokenService
{
    AccessToken CreateAccessToken(Guid userId, UserRole role);

    /// <summary>Returns the user id and role of a valid token; throws UnauthenticatedException otherwise.</summary>
    AccessTokenIdentity ValidateAccessToken(string token);

    RefreshTokenPair CreateRefreshToken();

    string HashRefreshToken(string token);
}
