using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

internal sealed class UploadExpiryGuard(IClock clock, UploadDiscarder discarder)
{
    public Task EnsureActiveAsync(UploadSession session, CancellationToken cancellationToken) =>
        session.IsExpired(clock.UtcNow) ? discarder.RejectAsync(session, "Upload session expired.", cancellationToken) : Task.CompletedTask;
}
