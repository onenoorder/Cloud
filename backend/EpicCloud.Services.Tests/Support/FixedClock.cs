using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Tests.Support;

public sealed class FixedClock(DateTimeOffset now) : IClock
{
    public static readonly DateTimeOffset Default = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public FixedClock()
        : this(Default)
    {
    }

    public DateTimeOffset UtcNow => now;
}
