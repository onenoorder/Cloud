using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Rules;

/// <summary>
/// Runs the database changes and the disk step in one transaction. It is committed only after the disk step
/// succeeded; an exception disposes it uncommitted (rollback). If the commit itself fails, the disk step is undone.
/// </summary>
internal sealed class DomainTransactionRunner(ITransactionGateway gateway)
{
    public Task ExecuteAsync(Func<Task> work, CancellationToken cancellationToken) =>
        ExecuteAsync(work, () => Task.CompletedTask, cancellationToken);

    public async Task ExecuteAsync(Func<Task> work, Func<Task> undoDisk, CancellationToken cancellationToken)
    {
        await using IDomainTransaction transaction = await gateway.BeginAsync(cancellationToken);
        await work();
        await CommitOrUndoAsync(transaction, undoDisk, cancellationToken);
    }

    private static async Task CommitOrUndoAsync(IDomainTransaction transaction, Func<Task> undoDisk, CancellationToken cancellationToken)
    {
        try { await transaction.CommitAsync(cancellationToken); }
        catch { await TryUndoAsync(undoDisk); throw; }
    }

    private static async Task TryUndoAsync(Func<Task> undoDisk)
    {
        try { await undoDisk(); }
        catch (EpicCloudException)
        {
            // Best effort: the original commit failure is the error to report.
        }
    }
}
