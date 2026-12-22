using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Booking;
using GamexBusinessPage.Models.Contact;
using GamexBusinessPage.Services;
using GamexBusinessPage.Services.Booking;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Contact;
using GamexBusinessPage.Services.Security;
using GamexBusinessPage.Services.Seo;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", "AdminPolicy");
    options.Conventions.AllowAnonymousToPage("/Admin/Login");
});
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddMemoryCache();
// The default status is 307 (temporary), which keeps the http:// address in
// Google's index. Hosts other than gamex-olkusz.pl still pass through here.
builder.Services.AddHttpsRedirection(options => options.RedirectStatusCode = StatusCodes.Status301MovedPermanently);
// No base policy. It covered every request, static files and the contact form
// included, which caused two real problems:
//   * CSS and JS already carry their own cache headers from MapStaticAssets, and
//     the extra buffering could serve an empty or stale response for five minutes
//     after a new version was deployed,
//   * a cached contact page would hand every visitor the same antiforgery token,
//     making a share of the form submissions fail.
// Pages that genuinely can be cached declare it with the [OutputCache] attribute
// on their models.
builder.Services.AddOutputCache();

// The database is optional. Without a connection string the offer comes from the
// JSON files in Data/, as it always did, and everything about bookings is hidden,
// so the site can be deployed before the server has a database.
var connectionString = builder.Configuration.GetConnectionString("Gamex");
var bookingFeature = new BookingFeature(!string.IsNullOrWhiteSpace(connectionString));
builder.Services.AddSingleton(bookingFeature);
builder.Services.AddSingleton(new JsonCatalogStore(builder.Environment.ContentRootPath));
if (bookingFeature.IsEnabled)
{
    builder.Services.AddDbContextFactory<GamexDbContext>(options => options.UseSqlServer(
        connectionString,
        sql => sql.EnableRetryOnFailure(maxRetryCount: 2, maxRetryDelay: TimeSpan.FromSeconds(1), errorNumbersToAdd: null)));
    builder.Services.AddSingleton<ICatalogStore, SqlCatalogStore>();
    builder.Services.AddSingleton<PolishClock>();
    builder.Services.AddSingleton<BookingEmails>();
    builder.Services.AddScoped<BookingService>();
    builder.Services.AddHostedService<BookingMailWorker>();
}
else
{
    builder.Services.AddSingleton<ICatalogStore>(services => services.GetRequiredService<JsonCatalogStore>());
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<BookingSettings>(builder.Configuration.GetSection("Booking"));
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(BookingEndpoints.RateLimitPolicy, context =>
    {
        var settings = context.RequestServices.GetRequiredService<Microsoft.Extensions.Options.IOptions<BookingSettings>>().Value;
        return RateLimitPartition.GetFixedWindowLimiter(
            ClientAddress.LimitKey(context.Connection.RemoteIpAddress),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = settings.MaxRequestsPerIp,
                Window = TimeSpan.FromMinutes(settings.IpWindowMinutes)
            });
    });
});
builder.Services.AddSingleton<CatalogCache>();
builder.Services.AddSingleton<InlineStylesheet>();
builder.Services.AddSingleton<AdminCatalogService>();
builder.Services.AddSingleton<SiteMarkdown>();
builder.Services.AddScoped<ImageService>();
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<ContactFormSettings>(builder.Configuration.GetSection("ContactForm"));
builder.Services.Configure<ContactFormProtectionSettings>(builder.Configuration.GetSection("ContactFormProtection"));
builder.Services.AddDataProtection();
builder.Services.AddSingleton<FormTimestamp>();
builder.Services.AddSingleton<LoginLimiter>();
builder.Services.AddScoped<IContactFormProtectionService, ContactFormProtectionService>();
builder.Services.AddScoped<IContactEmailService, ContactEmailService>();
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.AccessDeniedPath = "/Admin/Login";
        options.Cookie.Name = "GamexAdmin";
        options.ExpireTimeSpan = TimeSpan.FromHours(1);

        // A script calling the API needs a status code, not the login page.
        var redirectToLogin = options.Events.OnRedirectToLogin;
        options.Events.OnRedirectToLogin = context =>
        {
            if (!context.Request.Path.StartsWithSegments("/api"))
            {
                return redirectToLogin(context);
            }

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminPolicy", policy => policy.RequireRole("Admin"));
});

var app = builder.Build();

if (bookingFeature.IsEnabled)
{
    DatabaseInitializer.Run(app.Services);
}

// Configure the HTTP request pipeline.
app.UseSecurityHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// One permanent hop to the canonical address. Search Console listed the http://
// and www. variants as separate pages: www answered 200 with only a canonical
// tag, and http answered a temporary 307, which tells Google to keep the old URL.
// A 301 straight to https://gamex-olkusz.pl merges them all into one page.
app.Use(async (context, next) =>
{
    var request = context.Request;
    var host = request.Host.Host;
    var isWww = host.Equals("www." + SiteUrls.Host, StringComparison.OrdinalIgnoreCase);
    var isPlainHttp = !request.IsHttps && host.Equals(SiteUrls.Host, StringComparison.OrdinalIgnoreCase);

    // Addresses of the previous version of the site that Google still requests.
    var legacyTarget = SiteUrls.LegacyRedirect(request.Path.Value);

    if (isWww || isPlainHttp || legacyTarget is not null)
    {
        var target = legacyTarget is not null
            ? SiteUrls.BaseUrl + legacyTarget
            : SiteUrls.BaseUrl + request.PathBase + request.Path + request.QueryString;

        context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
        context.Response.Headers.Location = target;
        return;
    }

    await next();
});

app.UseHttpsRedirection();

// Runs ahead of MapStaticAssets, so it also covers files that are not in the
// build-time manifest: the images the admin panel uploads at runtime.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        var path = context.Context.Request.Path.Value ?? string.Empty;

        // Font file names encode their weight and subset, and a replacement gets
        // a new name, so the contents at a given URL never change. Without this
        // header they are served with no cache lifetime at all and every repeat
        // visit re-downloads roughly 200 KB.
        if (path.StartsWith("/fonts/", StringComparison.OrdinalIgnoreCase))
        {
            context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
        // Uploaded images can be replaced under the same name, so they get a
        // short lifetime and must be revalidated rather than assumed fresh.
        else if (path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)
              || path.StartsWith("/pdf/", StringComparison.OrdinalIgnoreCase))
        {
            context.Context.Response.Headers.CacheControl = "public, max-age=86400, must-revalidate";
        }
    }
});

// IIS with the WebDAV module answers PUT and DELETE with 405 before the site sees
// them. The bookings panel therefore sends them as POST with X-HTTP-Method-Override.
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api/admin"),
    branch => branch.UseHttpMethodOverride());

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

if (bookingFeature.IsEnabled)
{
    app.MapBookingApi();
}

app.UseOutputCache();

// /llms.txt and Markdown versions of the content pages, for AI agents.
SiteMarkdown.MapEndpoints(app);

app.MapGet("/sitemap.xml", async (CatalogCache catalogCache, IWebHostEnvironment environment, HttpContext context) =>
{
    var baseUrl = "https://gamex-olkusz.pl";
    var sb = new StringBuilder();
    sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
    sb.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");

    static string ResolveLastModified(string contentRootPath, string relativePath)
    {
        var fullPath = Path.Combine(contentRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(fullPath)
            ? File.GetLastWriteTimeUtc(fullPath).ToString("yyyy-MM-dd")
            : DateTime.UtcNow.ToString("yyyy-MM-dd");
    }

    static void AppendUrl(StringBuilder builder, string loc, string lastMod, string changeFreq, string priority)
    {
        builder.AppendLine("  <url>");
        builder.AppendLine($"    <loc>{System.Security.SecurityElement.Escape(loc)}</loc>");
        builder.AppendLine($"    <lastmod>{lastMod}</lastmod>");
        builder.AppendLine($"    <changefreq>{changeFreq}</changefreq>");
        builder.AppendLine($"    <priority>{priority}</priority>");
        builder.AppendLine("  </url>");
    }

    var staticPages = new[]
    {
        new { Path = "/", LastModFile = "Pages/Index.cshtml", Freq = "weekly", Priority = "1.0" },
        new { Path = "/oferta/wypozyczenie-maszyn", LastModFile = "Pages/Offer/MachineRental/MachineRental.cshtml", Freq = "weekly", Priority = "0.9" },
        new { Path = "/oferta/uslugi", LastModFile = "Pages/Offer/Services/Services.cshtml", Freq = "weekly", Priority = "0.9" },
        new { Path = "/oferta/transport", LastModFile = "Pages/Offer/Transport/Transport.cshtml", Freq = "monthly", Priority = "0.8" },
        new { Path = "/oferta", LastModFile = "Pages/Offer/Offer.cshtml", Freq = "monthly", Priority = "0.8" },
        new { Path = "/kontakt", LastModFile = "Pages/Contact.cshtml", Freq = "monthly", Priority = "0.7" },
        new { Path = "/dotacja", LastModFile = "Pages/Dotation.cshtml", Freq = "yearly", Priority = "0.3" }
    };

    if (bookingFeature.IsEnabled)
    {
        staticPages = [.. staticPages, new { Path = "/rezerwacje", LastModFile = "Pages/Reservations/Index.cshtml", Freq = "monthly", Priority = "0.8" }];
    }

    foreach (var page in staticPages)
    {
        var lastMod = ResolveLastModified(environment.ContentRootPath, page.LastModFile);
        AppendUrl(sb, $"{baseUrl}{page.Path}", lastMod, page.Freq, page.Priority);
    }

    var catalog = catalogCache.GetMachineCatalog();
    var machinesLastMod = ResolveLastModified(environment.ContentRootPath, "Data/machines.json");

    foreach (var category in catalog.Categories)
    {
        AppendUrl(sb,
            $"{baseUrl}/oferta/wypozyczenie-maszyn?category={Uri.EscapeDataString(category.Key)}",
            machinesLastMod, "monthly", "0.7");
    }

    foreach (var machine in catalog.Machines)
    {
        AppendUrl(sb,
            $"{baseUrl}/oferta/wypozyczenie-maszyn/{machine.Slug}",
            machinesLastMod, "monthly", "0.6");
    }

    sb.AppendLine("</urlset>");

    context.Response.ContentType = "application/xml";
    await context.Response.WriteAsync(sb.ToString());
});

app.Run();

/// <summary>Lets the test project start the site in memory.</summary>
public partial class Program;
