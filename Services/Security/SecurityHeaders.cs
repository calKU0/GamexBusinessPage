namespace GamexBusinessPage.Services.Security;

public static class SecurityHeaders
{
    /// <summary>
    /// Adds the headers that tell a browser what other sites may do with this one.
    /// </summary>
    /// <remarks>
    /// The policy leaves out script-src and style-src on purpose: the stylesheet is
    /// inlined and the pages carry inline scripts, so those rules would have to
    /// allow inline code and would protect nothing.
    /// </remarks>
    public static void UseSecurityHeaders(this IApplicationBuilder app)
    {
        app.Use((context, next) =>
        {
            // Set at the last moment, because the error handler clears the headers.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;

                // No other site may show this one in a frame and trick a signed-in
                // administrator into clicking it. X-Frame-Options is for older browsers.
                headers.ContentSecurityPolicy = "frame-ancestors 'self'; base-uri 'self'; object-src 'none'";
                headers.XFrameOptions = "SAMEORIGIN";

                // An uploaded file is never run as something else than it claims to be.
                headers.XContentTypeOptions = "nosniff";

                // The address of a customer's booking contains its secret token, so
                // other sites learn at most which domain the visitor came from.
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                return Task.CompletedTask;
            });
            return next(context);
        });
    }
}
