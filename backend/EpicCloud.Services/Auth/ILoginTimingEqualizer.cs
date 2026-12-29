using EpicCloud.Framework.Security;

namespace EpicCloud.Services.Auth;

/// <summary>Spends the same hashing effort for unknown users as for known ones.</summary>
public interface ILoginTimingEqualizer
{
    /// <summary>Always returns false.</summary>
    bool VerifyAgainstDummy(string password);
}
