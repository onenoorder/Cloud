using System.Buffers.Binary;
using System.Buffers.Text;
using EpicCloud.Framework.Exceptions;

using EpicCloud.Framework.Security;

namespace EpicCloud.Crypto;

public sealed record TokenClaims(Guid UserId, UserRole Role, DateTimeOffset ExpiresAt);
