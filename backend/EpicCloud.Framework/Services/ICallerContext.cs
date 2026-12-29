using EpicCloud.Framework.Dtos;

namespace EpicCloud.Framework.Services;

public interface ICallerContext
{
    bool IsAuthenticated { get; }

    Guid UserId { get; }
}
