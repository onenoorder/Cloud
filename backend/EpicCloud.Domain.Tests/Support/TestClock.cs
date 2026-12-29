using EpicCloud.Domain.Contracts.Entities;
using EpicCloud.Domain.Contracts.ValueObjects;

namespace EpicCloud.Domain.Tests.Support;

internal static class TestClock
{
    public static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
}
