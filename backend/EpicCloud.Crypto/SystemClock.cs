using EpicCloud.Framework.Security;

namespace EpicCloud.Crypto;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
