using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Booking;
using GamexBusinessPage.Services.Booking;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GamexBusinessPage.Tests;

public sealed class BookingMailTests : IAsyncLifetime
{
    private readonly GamexSite _site = new();
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _client = _site.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Mail_to_an_unverified_address_repeats_nothing_the_sender_typed()
    {
        var created = await (await BookAsync(_client)).Content.ReadFromJsonAsync<CreatedBooking>();
        using var scope = _site.Services.CreateScope();
        // The sender gets the link in the response and can cancel straight away.
        await scope.ServiceProvider.GetRequiredService<BookingService>().CancelByCustomerAsync(created!.ManageUrl.Split('/')[^1]);

        var mails = await scope.ServiceProvider.GetRequiredService<GamexDbContext>().OutboxEmails.AsNoTracking().ToListAsync();
        var toCustomer = mails.Where(mail => mail.ToAddress == "jan@example.com").ToList();
        var toOffice = mails.Where(mail => mail.ToAddress == "office@example.com").ToList();

        Assert.Equal(2, toCustomer.Count);
        Assert.All(toCustomer, mail => Assert.DoesNotContain("evil", mail.ToName + mail.Subject + mail.TextBody + mail.HtmlBody));
        Assert.Equal(2, toOffice.Count);
        Assert.All(toOffice, mail => Assert.Contains("evil.example/note", mail.HtmlBody));
        Assert.All(toOffice, mail => Assert.Contains("evil.example/address", mail.HtmlBody));
    }

    [Fact]
    public async Task Silent_mail_server_is_given_up_on_and_the_panel_can_send_the_mail_again()
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        using var site = _site.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Booking:MailPickupDirectory", "");
            builder.UseSetting("Smtp:Host", "127.0.0.1");
            builder.UseSetting("Smtp:Port", ((IPEndPoint)silent.LocalEndpoint).Port.ToString());
            builder.UseSetting("Smtp:EnableSsl", "false");
            builder.UseSetting("Smtp:TimeoutSeconds", "1");
        });
        await BookAsync(site.CreateClient());

        var worker = ActivatorUtilities.CreateInstance<BookingMailWorker>(site.Services);
        await worker.SendWaitingAsync(default).WaitAsync(TimeSpan.FromSeconds(20));

        var admin = await _site.SignInAsync();
        var failed = await FailedAsync(admin);
        Assert.Equal(2, failed.Count);
        Assert.All(failed, mail => Assert.Contains("did not answer", mail.LastError));
        Assert.All(failed, mail => Assert.NotNull(mail.NextAttemptAt));

        await using (var scope = _site.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<GamexDbContext>().OutboxEmails
                .ExecuteUpdateAsync(mail => mail.SetProperty(row => row.Attempts, BookingMailWorker.MaxAttempts));
        }

        _site.Clock.UtcNow = _site.Clock.UtcNow.AddHours(1);
        await ActivatorUtilities.CreateInstance<BookingMailWorker>(_site.Services).SendWaitingAsync(default);
        Assert.All(await FailedAsync(admin), mail => Assert.Null(mail.NextAttemptAt));

        var retry = $"/api/admin/bookings/failed-mails/{failed[0].Id}/retry";
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync(retry, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync(retry, null)).StatusCode);
        await ActivatorUtilities.CreateInstance<BookingMailWorker>(_site.Services).SendWaitingAsync(default);
        Assert.Single(Directory.GetFiles(_site.MailDirectory));
        Assert.Equal([failed[1].Id], (await FailedAsync(admin)).Select(mail => mail.Id));
    }

    [Fact]
    public async Task Corrected_address_gets_the_current_status_also_when_put_is_sent_as_post()
    {
        await BookAsync(_client);
        await _site.DeliverMailAsync();
        var admin = await _site.SignInAsync();
        var booking = (await admin.GetFromJsonAsync<JsonObject>("/api/admin/bookings/1"))!;
        booking["email"] = "jan.new@example.com";

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/bookings/1") { Content = JsonContent.Create(booking) };
        request.Headers.Add("X-HTTP-Method-Override", "PUT");
        Assert.Equal(HttpStatusCode.OK, (await admin.SendAsync(request)).StatusCode);

        Assert.Equal(["jan.new@example.com: Przyjęliśmy rezerwację GX-2027-0001"], await _site.DeliverMailAsync());
    }

    [Fact]
    public async Task Delete_sent_as_post_still_needs_the_antiforgery_token()
    {
        await BookAsync(_client);
        var admin = await _site.SignInAsync();

        Assert.Equal(HttpStatusCode.OK, (await DeleteAsync()).StatusCode);
        admin.DefaultRequestHeaders.Remove("RequestVerificationToken");
        Assert.Equal(HttpStatusCode.BadRequest, (await DeleteAsync()).StatusCode);

        async Task<HttpResponseMessage> DeleteAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/bookings/1");
            request.Headers.Add("X-HTTP-Method-Override", "DELETE");
            return await admin.SendAsync(request);
        }
    }

    [Fact]
    public async Task Booking_at_the_hour_skipped_in_march_can_be_opened()
    {
        var admin = await _site.SignInAsync();
        (await admin.PostAsJsonAsync("/api/admin/bookings", Booking(1, "2027-03-28T02:00", "2027-03-29T10:00"))).EnsureSuccessStatusCode();
        using var scope = _site.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<GamexDbContext>().Bookings.Single().Token;

        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/rezerwacja/" + token)).StatusCode);
        Assert.Contains("DTSTART:20270328T010000Z", await _client.GetStringAsync($"/api/bookings/{token}/calendar.ics"));
    }

    [Fact]
    public async Task Limit_per_address_holds_for_simultaneous_requests_for_different_machines()
    {
        using var strict = _site.WithWebHostBuilder(builder => builder.UseSetting("Booking:MaxPendingPerEmail", "5"));
        var client = strict.CreateClient();
        var token = await GamexSite.OpenBookingFormAsync(client);

        var responses = await Task.WhenAll(Enumerable.Range(1, 12).Select(machine =>
            client.PostAsJsonAsync("/api/bookings", Booking(machine, "2027-03-02T06:00", "2027-03-02T16:00", token))));

        Assert.Equal(5, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
    }

    private static async Task<HttpResponseMessage> BookAsync(HttpClient client)
    {
        var token = await GamexSite.OpenBookingFormAsync(client);
        var response = await client.PostAsJsonAsync("/api/bookings", Booking(1, "2027-03-02T06:00", "2027-03-02T16:00", token));
        return response.EnsureSuccessStatusCode();
    }

    private static object Booking(int machineId, string start, string end, string? formToken = null) => new
    {
        machineId,
        startsAt = start,
        endsAt = end,
        firstName = "evil.example/first",
        lastName = "evil.example/last",
        email = "jan@example.com",
        phone = "600 100 200",
        siteAddress = "evil.example/address",
        customerNote = "evil.example/note",
        formToken
    };

    private static async Task<List<FailedMail>> FailedAsync(HttpClient admin)
    {
        return (await admin.GetFromJsonAsync<List<FailedMail>>("/api/admin/bookings/failed-mails", JsonSerializerOptions.Web))!;
    }
}
