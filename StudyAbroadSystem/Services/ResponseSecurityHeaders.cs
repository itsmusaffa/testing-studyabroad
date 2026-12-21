using Microsoft.AspNetCore.Http;

namespace StudyAbroadSystem.Services;

// Defense in depth only; HTTPS, authorization, cookie and proxy configuration remain required.
public static class ResponseSecurityHeaders
{
    public static void Apply(IHeaderDictionary headers)
    {
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        // The current UI uses local scripts/styles and same-origin forms only.
        // Review this policy before adding any external payment flow or resources.
        // Frame embedding is deliberately not restricted here; deployment-specific
        // framing policy still requires review (including hosted preview needs).
        headers["Content-Security-Policy"] = "default-src 'self'; base-uri 'self'; object-src 'none'; form-action 'self'";
    }

    // Applied just before dynamic responses start, overriding less restrictive
    // downstream policies. This cannot erase caches or copies already stored.
    public static void ApplyDynamicCachePolicy(IHeaderDictionary headers)
    {
        headers["Cache-Control"] = "no-store";
    }
}
