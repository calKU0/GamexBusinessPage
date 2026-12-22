using GamexBusinessPage.Models.Contact;
using GamexBusinessPage.Services.Contact;
using GamexBusinessPage.Services.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace GamexBusinessPage.Tests;

public sealed class SecurityTests : IAsyncLifetime
{
    private readonly GamexSite _site = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Password_guessing_is_stopped_even_with_the_right_password()
    {
        using var strict = _site.WithWebHostBuilder(builder => builder.UseSetting("Admin:MaxLoginAttempts", "3"));
        var client = strict.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        await client.GetAsync("/admin/login"); // All guesses then share one antiforgery cookie.

        // Sent at once, the way a script would try to get ahead of the counter.
        var guesses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => GamexSite.LogInAsync(client, "wrong")));
        Assert.Equal(
            [.. Enumerable.Repeat(HttpStatusCode.OK, 3), .. Enumerable.Repeat(HttpStatusCode.TooManyRequests, 5)],
            guesses.Select(response => response.StatusCode).Order());

        var correct = await GamexSite.LogInAsync(client, GamexSite.AdminPassword);
        Assert.Equal(HttpStatusCode.TooManyRequests, correct.StatusCode);
        Assert.Contains("prób logowania", WebUtility.HtmlDecode(await correct.Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/admin/bookings")).StatusCode);
    }

    [Fact]
    public async Task Booking_form_sent_at_once_is_refused_and_accepted_after_a_moment()
    {
        using var strict = _site.WithWebHostBuilder(builder => builder.UseSetting("Booking:MinimumFormSeconds", "3"));
        var client = strict.CreateClient();
        var token = await GamexSite.OpenBookingFormAsync(client);

        Assert.Equal(HttpStatusCode.BadRequest, (await BookAsync(client, token)).StatusCode);
        _site.Clock.UtcNow += TimeSpan.FromSeconds(3);
        Assert.Equal(HttpStatusCode.Created, (await BookAsync(client, token)).StatusCode);
    }

    [Fact]
    public async Task Missing_forged_or_old_form_token_is_refused_but_comes_back_with_a_new_one()
    {
        var client = _site.CreateClient();
        var token = await GamexSite.OpenBookingFormAsync(client);
        _site.Clock.UtcNow += TimeSpan.FromHours(13);

        var fresh = "";
        foreach (var refused in new[] { null, "forged", token })
        {
            var response = await BookAsync(client, refused);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            fresh = (await response.Content.ReadFromJsonAsync<JsonObject>())!["formToken"]!.GetValue<string>();
        }

        Assert.Equal(HttpStatusCode.Created, (await BookAsync(client, fresh)).StatusCode);
    }

    [Fact]
    public void Contact_form_needs_its_own_token_and_a_moment()
    {
        using var scope = _site.Services.CreateScope();
        var protection = scope.ServiceProvider.GetRequiredService<IContactFormProtectionService>();
        var otherToken = scope.ServiceProvider.GetRequiredService<FormTimestamp>().Create("another form");
        var input = new ContactFormInputModel { Email = "jan@example.com", FormToken = protection.GenerateFormToken() };
        bool IsAllowed() => protection.IsSubmissionAllowed(new DefaultHttpContext(), input, out _);

        Assert.False(IsAllowed());
        _site.Clock.UtcNow += TimeSpan.FromSeconds(3);
        Assert.True(IsAllowed());

        input.Email = "anna@example.com";
        input.FormToken = otherToken;
        Assert.False(IsAllowed());
        input.FormToken = null;
        Assert.False(IsAllowed());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/admin/login")]
    [InlineData("/rezerwacje")]
    [InlineData("/api/machines")]
    [InlineData("/css/booking.css")]
    [InlineData("/nie-ma-takiej-strony")]
    public async Task Every_response_forbids_framing_by_other_sites(string url)
    {
        var response = await _site.CreateClient().GetAsync(url);

        Assert.Contains("frame-ancestors 'self'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        Assert.Equal("SAMEORIGIN", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("strict-origin-when-cross-origin", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
    }

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:aaaa::1", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2:bbbb::9", "2001:db8:1:2::/64")]
    public void Limits_count_one_connection_as_one_visitor(string address, string key)
    {
        Assert.Equal(key, ClientAddress.LimitKey(IPAddress.Parse(address)));
    }

    private static Task<HttpResponseMessage> BookAsync(HttpClient client, string? formToken)
    {
        return client.PostAsJsonAsync("/api/bookings", new
        {
            machineId = 1,
            startsAt = "2027-03-03T06:00",
            endsAt = "2027-03-03T16:00",
            firstName = "Jan",
            lastName = "Testowy",
            email = "jan@example.com",
            phone = "600 100 200",
            siteAddress = "Olkusz, ul. Testowa 1",
            formToken
        });
    }
}
