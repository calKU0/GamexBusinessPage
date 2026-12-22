using System.Net;

namespace GamexBusinessPage.Tests;

public sealed class WithoutDatabaseTests : IAsyncLifetime
{
    private readonly GamexSiteWithoutDatabase _site = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Offer_works_and_bookings_are_hidden()
    {
        var client = _site.CreateClient();

        foreach (var url in new[] { "/", "/oferta/wypozyczenie-maszyn", "/oferta/wypozyczenie-maszyn/jcb-4cx", "/kontakt", "/sitemap.xml" })
        {
            Assert.DoesNotContain("/rezerwacje", await client.GetStringAsync(url));
        }

        foreach (var url in new[] { "/rezerwacje", "/rezerwacja/abc", "/api/machines", "/api/admin/bookings" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
        }
    }
}
