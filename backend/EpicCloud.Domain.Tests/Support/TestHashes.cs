using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Tests.Support;

internal static class TestHashes
{
    public static readonly ContentHash Valid = ContentHash.FromHex(new string('a', 64));

    public static readonly ContentHash Other = ContentHash.FromHex(new string('b', 64));
}
