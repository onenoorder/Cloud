namespace EpicCloud.Domain.Contracts.Entities;

public sealed record UserAccess(bool StorageApproved, bool MustChangePassword);
