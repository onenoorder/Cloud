namespace EpicCloud.Host.Security;

/// <summary>Adds hardening headers suited to a pure gRPC API to every response (HSTS only behind HTTPS).</summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, TransportOptions options)
{
    public const string HstsValue = "max-age=31536000; includeSubDomains";

    private static readonly Dictionary<string, string> StaticHeaders = new()
    {
        ["X-Content-Type-Options"] = "nosniff",
        ["X-Frame-Options"] = "DENY",
        ["Referrer-Policy"] = "no-referrer",
        ["Permissions-Policy"] = "accelerometer=(), camera=(), geolocation=(), gyroscope=(), microphone=(), payment=(), usb=()",
        ["Cross-Origin-Opener-Policy"] = "same-origin",
        ["Cross-Origin-Resource-Policy"] = "same-origin",
        ["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'",
        ["Cache-Control"] = "no-store",
    };

    public Task InvokeAsync(HttpContext context)
    {
        Apply(context.Response.Headers);
        return next(context);
    }

    private void Apply(IHeaderDictionary headers)
    {
        foreach (KeyValuePair<string, string> header in StaticHeaders) Set(headers, header.Key, header.Value);
        if (options.RequireHttps) Set(headers, "Strict-Transport-Security", HstsValue);
    }

    private static void Set(IHeaderDictionary headers, string name, string value) => headers[name] = value;
}
