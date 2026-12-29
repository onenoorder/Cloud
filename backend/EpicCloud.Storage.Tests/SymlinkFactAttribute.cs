using EpicCloud.Domain.Contracts.Gateways;
using EpicCloud.Framework.Security;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Crypto.Digests;

namespace EpicCloud.Storage.Tests;

/// <summary>Skipped when the OS/user may not create symbolic links.</summary>
public sealed class SymlinkFactAttribute : FactAttribute
{
    public SymlinkFactAttribute()
    {
        Skip = CanCreateSymlink() ? null : "symbolic links cannot be created";
    }

    private static bool CanCreateSymlink()
    {
        string dir = Path.Combine(Path.GetTempPath(), "epiccloud-symprobe-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        bool created = TryLink(Path.Combine(dir, "link"), dir);
        Directory.Delete(dir, true);
        return created;
    }

    private static bool TryLink(string link, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(link, target);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
