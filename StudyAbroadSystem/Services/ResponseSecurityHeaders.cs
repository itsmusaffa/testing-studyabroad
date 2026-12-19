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
}
