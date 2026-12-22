using GamexBusinessPage.Database;
using GamexBusinessPage.Services.Booking;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace GamexBusinessPage.Tests;

/// <summary>
/// The whole site in memory, with a real SQL Server database of its own that is
/// dropped afterwards. The row lock and the row version are SQL Server features, so
/// an in-memory database would test something else. Point GAMEX_TEST_SQL at another
/// server if there is no local SQL Server Express.
/// </summary>
public class GamexSite : WebApplicationFactory<Program>
{
    public const string AdminPassword = "test-only";

    private static readonly string SqlServer = Environment.GetEnvironmentVariable("GAMEX_TEST_SQL")
        ?? @"Server=localhost\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "gamex-tests-" + Guid.NewGuid().ToString("N"));

    public GamexSite()
    {
        // The admin side writes JSON copies of the catalog, so it gets its own Data/.
        Directory.CreateDirectory(Path.Combine(_root, "Data"));
        foreach (var file in Directory.GetFiles(Path.Combine(ProjectRoot(), "Data"), "*.json"))
        {
            File.Copy(file, Path.Combine(_root, "Data", Path.GetFileName(file)));
        }
    }

    public TestClock Clock { get; } = new();

    public string MailDirectory => Path.Combine(_root, "mail");

    protected virtual bool HasDatabase => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(_root);
        builder.UseWebRoot(Path.Combine(ProjectRoot(), "wwwroot"));
        builder.UseSetting("ConnectionStrings:Gamex", HasDatabase ? $"{SqlServer};Database={Path.GetFileName(_root)}" : "");
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("Smtp:FromAddress", "site@example.com");
        builder.UseSetting("ContactForm:RecipientEmail", "office@example.com");
        builder.UseSetting("Booking:PublicBaseUrl", "https://example.com");
        builder.UseSetting("Booking:MailPickupDirectory", MailDirectory);
        builder.UseSetting("Booking:MaxRequestsPerIp", "10000");
        builder.UseSetting("Booking:MaxPendingPerEmail", "10000");
        builder.UseSetting("Booking:MinimumFormSeconds", "0");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);

            // Tests run the mail worker themselves, when they expect it to act.
            foreach (var worker in services.Where(service => service.ImplementationType == typeof(BookingMailWorker)).ToList())
            {
                services.Remove(worker);
            }
        });
    }

    /// <summary>Runs one round of the mail worker and returns the subjects it sent, with recipients.</summary>
    public async Task<List<string>> DeliverMailAsync()
    {
        var worker = ActivatorUtilities.CreateInstance<BookingMailWorker>(Services);
        await worker.QueueRemindersAsync(default);

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GamexDbContext>();
        var waiting = await db.OutboxEmails.AsNoTracking().Where(email => email.SentAt == null).OrderBy(email => email.Id).ToListAsync();
        await worker.SendWaitingAsync(default);

        return waiting.Select(email => $"{email.ToAddress}: {email.Subject}").ToList();
    }

    /// <summary>The token the booking page puts into its form.</summary>
    public static async Task<string> OpenBookingFormAsync(HttpClient client)
    {
        return Find(await client.GetStringAsync("/rezerwacje"), "name=\"formToken\" value=\"([^\"]+)\"");
    }

    /// <summary>A client signed in to the panel, ready to send changes.</summary>
    public async Task<HttpClient> SignInAsync()
    {
        var client = CreateClient();
        await LogInAsync(client, AdminPassword);

        var panel = await client.GetStringAsync("/admin/bookings");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", Find(panel, "data-token=\"([^\"]+)\""));
        return client;
    }

    public static async Task<HttpResponseMessage> LogInAsync(HttpClient client, string password)
    {
        var login = await client.GetStringAsync("/admin/login");
        return await client.PostAsync("/admin/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Password"] = password,
            ["__RequestVerificationToken"] = Find(login, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")
        }));
    }

    public override async ValueTask DisposeAsync()
    {
        if (HasDatabase)
        {
            using var scope = Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<GamexDbContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
        Directory.Delete(_root, recursive: true);
        GC.SuppressFinalize(this);
    }

    private static string Find(string html, string pattern)
    {
        var match = Regex.Match(html, pattern);
        Assert.True(match.Success, $"Not found in the page: {pattern}");
        return System.Net.WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static string ProjectRoot([CallerFilePath] string thisFile = "")
    {
        return Path.GetDirectoryName(Path.GetDirectoryName(thisFile))!;
    }
}

/// <summary>The site as it runs before the server has a database.</summary>
public sealed class GamexSiteWithoutDatabase : GamexSite
{
    protected override bool HasDatabase => false;
}

/// <summary>Monday, 1 March 2027, 9:00 in Poland, until a test moves it.</summary>
public sealed class TestClock : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2027, 3, 1, 8, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
