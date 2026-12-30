using EpicCloud.Domain.Contracts.Entities;

namespace EpicCloud.Domain.Contracts.Repositories;

public sealed record UserUsage(User User, long UsedBytes);
