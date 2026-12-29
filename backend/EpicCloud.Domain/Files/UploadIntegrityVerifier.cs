using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Rules;
using EpicCloud.Framework.Exceptions;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Files;

/// <summary>An upload is accepted only when it is complete and the stored bytes match the announced hash.</summary>
internal sealed class UploadIntegrityVerifier(IFileStorageGateway storage, UploadDiscarder discarder)
{
    public async Task EnsureValidAsync(UploadSession session, string expectedHashHex, CancellationToken cancellationToken)
    {
        EnsureComplete(session);
        string actualHashHex = await storage.ComputeUploadHashAsync(session.Id, cancellationToken);
        await EnsureHashMatchesAsync(session, expectedHashHex, actualHashHex, cancellationToken);
    }

    private static void EnsureComplete(UploadSession session)
    {
        if (!session.IsComplete)
        {
            throw new ValidationException("The upload is not complete.");
        }
    }

    private Task EnsureHashMatchesAsync(UploadSession session, string expectedHashHex, string actualHashHex, CancellationToken cancellationToken) =>
        HashesMatch(expectedHashHex, actualHashHex) ? Task.CompletedTask : discarder.RejectAsync(session, "The uploaded content does not match the expected hash.", cancellationToken);

    private static bool HashesMatch(string expectedHashHex, string actualHashHex) =>
        string.Equals(expectedHashHex, actualHashHex, StringComparison.OrdinalIgnoreCase);
}
