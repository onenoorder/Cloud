using System.Buffers.Text;

namespace EpicCloud.IntegrationTests.Support;

/// <summary>Reads the user id from the first 16 bytes of an access token payload (test-only helper).</summary>
public static class AccessTokenUserId
{
    private const int GuidLength = 16;

    public static string Read(string accessToken)
    {
        byte[] payload = Base64Url.DecodeFromChars(accessToken.Split('.')[0]);
        return new Guid(payload.AsSpan(0, GuidLength)).ToString();
    }
}
