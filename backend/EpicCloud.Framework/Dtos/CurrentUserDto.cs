using EpicCloud.Framework.Security;

namespace EpicCloud.Framework.Dtos;

public sealed record CurrentUserDto(string UserName, UserRole Role, bool StorageApproved, bool MustChangePassword);
