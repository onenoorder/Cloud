using EpicCloud.Framework.Security;

namespace EpicCloud.Services.Auth;

public sealed class LoginTimingEqualizer : ILoginTimingEqualizer
{
    private readonly IPasswordHasher hasher;
    private readonly Lazy<string> dummyHash;

    public LoginTimingEqualizer(IPasswordHasher hasher)
    {
        this.hasher = hasher;
        dummyHash = new Lazy<string>(() => hasher.Hash(Guid.NewGuid().ToString("N")));
    }

    public bool VerifyAgainstDummy(string password) =>
        hasher.Verify(password, dummyHash.Value) && false;
}
