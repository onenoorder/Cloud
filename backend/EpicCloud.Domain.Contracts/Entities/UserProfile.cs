using EpicCloud.Domain.Contracts.ValueObjects;
using EpicCloud.Framework.Security;

namespace EpicCloud.Domain.Contracts.Entities;

public sealed record UserProfile(Guid Id, UserName UserName, Guid? RootFolderId, long QuotaBytes, UserRole Role);
