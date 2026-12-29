using EpicCloud.Framework.Security;
using EpicCloud.Framework.Services;
using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Tests.Support;

public sealed class RecordingLogger : ILogger
{
    public List<LogEntry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Entries.Add(new LogEntry(logLevel, formatter(state, exception), ToProperties(state)));

    private static Dictionary<string, object?> ToProperties<TState>(TState state) =>
        ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(pair => pair.Key, pair => pair.Value);
}
