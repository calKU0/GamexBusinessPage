using Microsoft.AspNetCore.ResponseCompression;
using System.IO.Compression;

namespace GamexBusinessPage.Services;

/// <summary>
/// Compresses the public pages. They carry the whole stylesheet inline, so the home
/// page shrinks from about 170 KB to under 40 KB. Responses that already carry an
/// encoding pass through unchanged.
/// </summary>
public static class PageCompression
{
    // Compressing a secret together with text a stranger can influence lets them guess
    // the secret from the size of the response (the BREACH attack). Pages with personal
    // data stay uncompressed; the form tokens elsewhere are different in every response.
    private static readonly string[] Private = ["/admin", "/api", "/rezerwacja"];

    public static void AddPageCompression(this IServiceCollection services)
    {
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["image/svg+xml", "text/markdown"]);
        });

        // The default, Fastest, leaves the home page at 50 KB.
        services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
        services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
    }

    public static void UsePageCompression(this IApplicationBuilder app) =>
        app.UseWhen(
            context => !Private.Any(path => context.Request.Path.StartsWithSegments(path)),
            branch => branch.UseResponseCompression());
}
