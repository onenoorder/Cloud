using EpicCloud.Api.Errors;
using EpicCloud.Api.Mapping;
using EpicCloud.Api.Security;
using EpicCloud.Api.Services;
using Microsoft.Extensions.Options;

namespace EpicCloud.Api.RateLimiting;

public sealed class FixedWindowLoginRateLimiter(IOptions<ApiOptions> options, TimeProvider time) : ILoginRateLimiter
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Window> _windows = [];
    private DateTimeOffset _nextCleanup = DateTimeOffset.MinValue;

    public bool TryAcquire(string key) => TryAcquire(key, options.Value.RateLimit.LoginAttempts);

    public bool TryAcquire(string key, int limit)
    {
        lock (_gate) { return Acquire(key, limit); }
    }

    private bool Acquire(string key, int limit)
    {
        DateTimeOffset now = time.GetUtcNow();
        PurgeWhenDue(now);
        Window window = GetOrStartWindow(key, now);
        window.Count++;
        return window.Count <= limit;
    }

    private Window GetOrStartWindow(string key, DateTimeOffset now)
    {
        bool exists = _windows.TryGetValue(key, out Window? window);
        return exists ? window! : _windows[key] = new Window(now);
    }

    private void PurgeWhenDue(DateTimeOffset now)
    {
        if (now >= _nextCleanup) RemoveExpired(now);
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        foreach (string key in ExpiredKeys(now)) _windows.Remove(key);
        _nextCleanup = now + options.Value.RateLimit.Window;
    }

    private List<string> ExpiredKeys(DateTimeOffset now) =>
        _windows.Where(pair => now - pair.Value.Start >= options.Value.RateLimit.Window).Select(pair => pair.Key).ToList();

    private sealed class Window(DateTimeOffset start)
    {
        public DateTimeOffset Start { get; } = start;

        public int Count { get; set; }
    }
}
