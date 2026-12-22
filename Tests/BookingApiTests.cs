using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Booking;
using GamexBusinessPage.Services.Booking;
using GamexBusinessPage.Services.Catalog;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace GamexBusinessPage.Tests;

public sealed class BookingApiTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly GamexSite _site = new();
    private HttpClient _client = null!;
    private string _formToken = null!;

    public async Task InitializeAsync()
    {
        _client = _site.CreateClient();
        _formToken = await GamexSite.OpenBookingFormAsync(_client);
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Booking_blocks_the_slot_and_sends_both_mails()
    {
        var response = await BookAsync("2027-03-02T06:00", "2027-03-03T16:00");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var busy = await _client.GetFromJsonAsync<List<BusyPeriod>>("/api/machines/1/availability?from=2027-03-01&to=2027-04-01", Json);
        Assert.Equal([new BusyPeriod(new(2027, 3, 2, 6, 0, 0), new(2027, 3, 3, 16, 0, 0), BookingStatus.Pending)], busy);

        var mail = await _site.DeliverMailAsync();
        Assert.Equal(2, mail.Count);
        Assert.StartsWith("jan@example.com: ", mail[0]);
        Assert.StartsWith("office@example.com: ", mail[1]);
        Assert.Equal(2, Directory.GetFiles(_site.MailDirectory).Length);
        Assert.Empty(await _site.DeliverMailAsync());
    }

    [Fact]
    public async Task Overlapping_booking_is_refused_but_an_adjacent_one_and_another_machine_are_not()
    {
        await BookAsync("2027-03-02T08:00", "2027-03-02T12:00");

        Assert.Equal(HttpStatusCode.Conflict, (await BookAsync("2027-03-02T11:00", "2027-03-02T14:00")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await BookAsync("2027-03-02T12:00", "2027-03-02T14:00")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await BookAsync("2027-03-02T08:00", "2027-03-02T12:00", machineId: 2)).StatusCode);
    }

    [Fact]
    public async Task Of_many_simultaneous_requests_for_one_slot_exactly_one_wins()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => BookAsync("2027-03-02T06:00", "2027-03-02T16:00")));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Invalid_booking_reports_every_field()
    {
        var response = await _client.PostAsJsonAsync("/api/bookings", new { email = "no-at-sign", phone = "12", formToken = _formToken });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonObject>())!["errors"]!.AsObject();
        Assert.Equal(
            ["email", "endsAt", "firstName", "lastName", "machineId", "phone", "siteAddress", "startsAt"],
            errors.Select(error => error.Key).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Unknown_machine_is_refused()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await BookAsync("2027-03-02T06:00", "2027-03-02T16:00", machineId: 99999)).StatusCode);
    }

    [Fact]
    public async Task Too_many_requests_from_one_address_are_stopped()
    {
        using var strict = _site.WithWebHostBuilder(builder => builder.UseSetting("Booking:MaxRequestsPerIp", "2"));
        var client = strict.CreateClient();

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/bookings", new { })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("/api/bookings", new { })).StatusCode);
    }

    [Fact]
    public async Task Panel_api_needs_a_login_and_an_antiforgery_token()
    {
        await BookAsync("2027-03-02T06:00", "2027-03-02T16:00");
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/admin/bookings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.PostAsync("/api/admin/bookings/1/confirm", null)).StatusCode);

        var admin = await _site.SignInAsync();
        admin.DefaultRequestHeaders.Remove("RequestVerificationToken");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/bookings")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/bookings/1/confirm", null)).StatusCode);
    }

    [Fact]
    public async Task Confirming_tells_the_customer_and_the_reminder_goes_out_once_a_day_before()
    {
        await BookAsync("2027-03-04T06:00", "2027-03-04T16:00");
        await _site.DeliverMailAsync();
        var admin = await _site.SignInAsync();

        (await admin.PostAsync("/api/admin/bookings/1/confirm", null)).EnsureSuccessStatusCode();
        Assert.Equal(["jan@example.com: Rezerwacja GX-2027-0001 potwierdzona"], await _site.DeliverMailAsync());

        _site.Clock.UtcNow = new DateTimeOffset(2027, 3, 3, 8, 0, 0, TimeSpan.Zero);
        var reminder = Assert.Single(await _site.DeliverMailAsync());
        Assert.StartsWith("jan@example.com: ", reminder);
        Assert.Empty(await _site.DeliverMailAsync());
    }

    [Fact]
    public async Task Editing_moves_the_booking_and_a_stale_form_does_not_overwrite_it()
    {
        await BookAsync("2027-03-02T06:00", "2027-03-02T16:00");
        await BookAsync("2027-03-03T06:00", "2027-03-03T16:00");
        var admin = await _site.SignInAsync();
        var opened = (await admin.GetFromJsonAsync<BookingRow>("/api/admin/bookings/1", Json))!;

        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(admin, opened with { EndsAt = new(2027, 3, 3, 10, 0, 0) })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SaveAsync(admin, opened with { StartsAt = new(2027, 3, 2, 8, 0, 0), AdminNote = "Klucz w biurze" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SaveAsync(admin, opened with { LastName = "Stale" })).StatusCode);

        var saved = (await admin.GetFromJsonAsync<BookingRow>("/api/admin/bookings/1", Json))!;
        Assert.Equal(new DateTime(2027, 3, 2, 8, 0, 0), saved.StartsAt);
        Assert.Equal("Klucz w biurze", saved.AdminNote);
        Assert.Equal("Testowy", saved.LastName);
    }

    [Fact]
    public async Task Panel_filters_sorts_and_pages()
    {
        await BookAsync("2027-03-04T06:00", "2027-03-04T16:00", lastName: "Baran");
        await BookAsync("2027-03-02T06:00", "2027-03-02T16:00", lastName: "Cebula");
        await BookAsync("2027-03-03T06:00", "2027-03-03T16:00", machineId: 2, lastName: "Adamek");
        var admin = await _site.SignInAsync();
        await admin.DeleteAsync("/api/admin/bookings/2");

        Assert.Equal(["Cebula", "Adamek", "Baran"], await NamesAsync(admin, ""));
        Assert.Equal(["Adamek", "Baran", "Cebula"], await NamesAsync(admin, "sort=customer"));
        Assert.Equal(["Cebula", "Baran", "Adamek"], await NamesAsync(admin, "sort=customer&desc=true"));
        Assert.Equal(["Cebula"], await NamesAsync(admin, "status=Cancelled"));
        Assert.Equal(["Adamek"], await NamesAsync(admin, "machineId=2"));
        Assert.Equal(["Adamek"], await NamesAsync(admin, "from=2027-03-03&to=2027-03-04"));
        Assert.Equal(["Baran"], await NamesAsync(admin, "search=jan%20bar"));
        Assert.Equal(["Cebula"], await NamesAsync(admin, "search=GX-2027-0002"));
        Assert.Equal(["Baran"], await NamesAsync(admin, "page=2&pageSize=2"));
    }

    [Fact]
    public async Task Machine_page_shows_the_calendar_of_that_machine()
    {
        var html = await _client.GetStringAsync("/oferta/wypozyczenie-maszyn/jcb-4cx");

        Assert.Contains("data-machine-id=\"2\"", html);
        Assert.Contains("/rezerwacje?maszyna=jcb-4cx", html);
    }

    [Fact]
    public async Task Customer_can_open_and_cancel_with_the_link_and_the_slot_is_free_again()
    {
        var created = await (await BookAsync("2027-03-02T06:00", "2027-03-02T16:00")).Content.ReadFromJsonAsync<CreatedBooking>();
        var token = created!.ManageUrl.Split('/')[^1];

        Assert.Contains("GX-2027-0001", await _client.GetStringAsync(created.ManageUrl));
        Assert.Contains("BEGIN:VCALENDAR", await _client.GetStringAsync($"/api/bookings/{token}/calendar.ics"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/rezerwacja/" + new string('0', 48))).StatusCode);

        using (var scope = _site.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<BookingService>().CancelByCustomerAsync(token);
        }

        Assert.Equal(HttpStatusCode.Created, (await BookAsync("2027-03-02T06:00", "2027-03-02T16:00")).StatusCode);
    }

    [Fact]
    public async Task Saving_the_catalog_keeps_bookings_and_archives_a_removed_machine()
    {
        await BookAsync("2027-03-02T06:00", "2027-03-02T16:00");
        var store = _site.Services.GetRequiredService<ICatalogStore>();
        var machines = store.LoadMachines();
        var (category, machine) = machines.SelectMany(pair => pair.Value.Select(item => (pair.Key, item))).Single(pair => pair.item.Id == 1);

        machine.Model = "Renamed";
        store.SaveMachines(machines);
        var admin = await _site.SignInAsync();
        Assert.EndsWith("Renamed", (await admin.GetFromJsonAsync<BookingRow>("/api/admin/bookings/1", Json))!.MachineName);

        machines[category].Remove(machine);
        store.SaveMachines(machines);
        Assert.DoesNotContain(store.LoadMachines().SelectMany(pair => pair.Value), item => item.Id == 1);
        Assert.EndsWith("Renamed", (await admin.GetFromJsonAsync<BookingRow>("/api/admin/bookings/1", Json))!.MachineName);
        Assert.Equal(HttpStatusCode.BadRequest, (await BookAsync("2027-03-05T06:00", "2027-03-05T16:00")).StatusCode);
    }

    [Fact]
    public void Catalog_in_the_database_equals_the_json_it_came_from()
    {
        var json = _site.Services.GetRequiredService<JsonCatalogStore>();
        var sql = _site.Services.GetRequiredService<ICatalogStore>();
        Assert.IsType<SqlCatalogStore>(sql);

        Assert.Equal(JsonSerializer.Serialize(json.LoadMachines()), JsonSerializer.Serialize(sql.LoadMachines()));
        Assert.Equal(JsonSerializer.Serialize(json.LoadServices()), JsonSerializer.Serialize(sql.LoadServices()));
        Assert.Equal(JsonSerializer.Serialize(json.LoadTransport()), JsonSerializer.Serialize(sql.LoadTransport()));
        Assert.Equal(JsonSerializer.Serialize(json.LoadManufacturers()), JsonSerializer.Serialize(sql.LoadManufacturers()));
    }

    private Task<HttpResponseMessage> BookAsync(string start, string end, int machineId = 1, string lastName = "Testowy")
    {
        return _client.PostAsJsonAsync("/api/bookings", new
        {
            machineId,
            startsAt = start,
            endsAt = end,
            firstName = "Jan",
            lastName,
            email = "jan@example.com",
            phone = "600 100 200",
            siteAddress = "Olkusz, ul. Testowa 1",
            formToken = _formToken
        });
    }

    private static Task<HttpResponseMessage> SaveAsync(HttpClient admin, BookingRow booking)
    {
        return admin.PutAsJsonAsync($"/api/admin/bookings/{booking.Id}", booking, Json);
    }

    private static async Task<List<string>> NamesAsync(HttpClient admin, string query)
    {
        var page = await admin.GetFromJsonAsync<BookingPage>("/api/admin/bookings?" + query, Json);
        return page!.Items.Select(booking => booking.LastName).ToList();
    }
}
