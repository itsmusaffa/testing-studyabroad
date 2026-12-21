using Microsoft.AspNetCore.Http;

namespace StudyAbroadSystem.Services;

// Defense in depth only; HTTPS, authorization, cookie and proxy configuration remain required.
public static class ResponseSecurityHeaders
{
    public static void Apply(IHeaderDictionary headers)
    {
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
    }

    // Applied just before dynamic responses start, overriding less restrictive
    // downstream policies. This cannot erase caches or copies already stored.
    public static void ApplyDynamicCachePolicy(IHeaderDictionary headers)
    {
        headers["Cache-Control"] = "no-store";
    }
}
