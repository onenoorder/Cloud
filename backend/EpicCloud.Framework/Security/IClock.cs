namespace EpicCloud.Framework.Security;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
