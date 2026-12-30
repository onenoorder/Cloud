using EpicCloud.Framework.Security;

namespace EpicCloud.Framework.Services;

public interface ICallerContext
{
    bool IsAuthenticated { get; }

    Guid UserId { get; }

    UserRole Role { get; }

    /// <summary>True only when the request provably came from the host itself (plan.md §10.2).</summary>
    bool IsLocalRequest { get; }
}
