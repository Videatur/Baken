namespace Baken.Api.Hosting;

/// <summary>
/// Response headers for an API that only serves data: nothing it returns may be run, framed, cached by
/// a proxy or guessed to be another type of file.
/// </summary>
public static class SecurityHeaders
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "no-referrer";
            headers.CacheControl = "no-store";

            if (!IsApiDocumentation(context.Request.Path))
            {
                headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            }

            await next();
        });

    /// <summary>The Scalar page needs its own scripts. It is only mapped in Development.</summary>
    private static bool IsApiDocumentation(PathString path) => path.StartsWithSegments("/scalar");
}
