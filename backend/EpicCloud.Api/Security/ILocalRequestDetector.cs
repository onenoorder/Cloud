using Microsoft.AspNetCore.Http;

namespace EpicCloud.Api.Security;

public interface ILocalRequestDetector
{
    /// <summary>True only when the Host header and every forwarded header point to the host itself (plan.md §10.2).</summary>
    bool IsLocal(HttpContext context);
}
