using System.Buffers.Binary;
using System.Buffers.Text;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Crypto;

public sealed record TokenClaims(Guid UserId, DateTimeOffset ExpiresAt);
