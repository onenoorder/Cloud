using EpicCloud.Domain.Contracts;
using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Rules;

/// <summary>Limits the total folder depth that a path can reach (plan.md §11.2).</summary>
internal sealed class FolderDepthGuard(DomainOptions options)
{
    public void EnsureWithin(StorageLocation parent, FolderPath path) =>
        EnsureDepth(parent.FolderNames.Count + path.Segments.Count);

    private void EnsureDepth(int depth)
    {
        if (depth > options.MaxFolderDepth)
        {
            throw new ValidationException($"Folders can be nested at most {options.MaxFolderDepth} levels deep.");
        }
    }
}
