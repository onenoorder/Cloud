using Microsoft.Extensions.Logging;

namespace EpicCloud.Services.Tests.Support;

/// <summary>Typed view on a <see cref="RecordingLogger"/> for classes that take <c>ILogger&lt;T&gt;</c>.</summary>
public sealed class RecordingLoggerOf<T>(RecordingLogger inner) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => inner.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => inner.IsEnabled(logLevel);

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        inner.Log(logLevel, eventId, state, exception, formatter);
}
