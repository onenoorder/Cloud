using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Tests.Support;

public sealed record LogEntry(LogLevel Level, string Message, IReadOnlyDictionary<string, object?> Properties);
