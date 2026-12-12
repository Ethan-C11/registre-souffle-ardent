namespace Registre.Api.Common;

public static class Protection
{
    /// <summary>A header that a plain HTML form cannot send, so no other site can act in a member's name.</summary>
    public const string RequestHeader = "X-Registre-Request";

    private const string ContentPolicy =
        "default-src 'self'; img-src 'self' data:; font-src 'self' data:; style-src 'self' 'unsafe-inline'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static void UseProtection(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";

            var request = context.Request;
            if (request.Path.StartsWithSegments("/api"))
            {
                headers.CacheControl = "no-store";
                var reads = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
                if (!reads && !request.Headers.ContainsKey(RequestHeader))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new { message = "Ce message ne vient pas du registre." });
                    return;
                }
            }

            await next();
        });
    }
}
