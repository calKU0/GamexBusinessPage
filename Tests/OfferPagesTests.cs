using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Catalog;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.RegularExpressions;

namespace GamexBusinessPage.Tests;

public sealed class OfferPagesTests : IClassFixture<GamexSite>
{
    private const string BaseUrl = "https://gamex-olkusz.pl";

    private readonly GamexSite _site;
    private readonly HttpClient _client;

    public OfferPagesTests(GamexSite site)
    {
        _site = site;
        _client = site.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    [Fact]
    public async Task Every_address_in_the_sitemap_is_a_page_of_its_own()
    {
        var addresses = await SitemapAsync();
        var store = _site.Services.GetRequiredService<ICatalogStore>();
        var expected = 8
            + store.LoadMachines().Sum(pair => pair.Value.Count + 1)
            + store.LoadServices().Sum(pair => pair.Value.Count + 1)
            + store.LoadTransport().Sum(pair => pair.Value.Count + 1);
        Assert.Equal(expected, addresses.Count);
        Assert.DoesNotContain(addresses, address => address.Contains('?') || address.Any(ch => ch > 127) || address.Contains('%'));

        var titles = new List<string>();
        var descriptions = new List<string>();
        foreach (var address in addresses)
        {
            var html = await GetAsync(address);
            Assert.Equal(BaseUrl + address, Find(html, "<link rel=\"canonical\" href=\"([^\"]+)\""));
            Assert.Single(Regex.Matches(html, "<h1[ >]"));
            titles.Add(Find(html, "<title>([^<]+)</title>"));
            descriptions.Add(Find(html, "<meta name=\"description\" content=\"([^\"]+)\""));
        }

        Assert.Equal(titles.Distinct().Count(), titles.Count);
        Assert.Equal(descriptions.Distinct().Count(), descriptions.Count);
        Assert.Contains("Wynajem koparko-ładowarki JCB 4CX z operatorem | GAMEX Olkusz", titles);
    }

    [Fact]
    public async Task Page_texts_are_complete_and_their_links_work()
    {
        var store = _site.Services.GetRequiredService<ICatalogStore>();
        var items = store.LoadServices().SelectMany(pair => pair.Value).Cast<OfferItem>()
            .Concat(store.LoadTransport().SelectMany(pair => pair.Value))
            .ToList();
        var sitemap = await SitemapAsync();

        Assert.All(items, item =>
        {
            Assert.InRange(item.Heading.Length, 20, 55);
            Assert.InRange(item.MetaDescription!.Length, 100, 160);
            Assert.InRange(PageText.Parse(item.PageText).Count, 4, 8);
            var links = Regex.Matches(item.PageText!, @"\]\(([^)]+)\)").Select(match => match.Groups[1].Value).ToList();
            Assert.NotEmpty(links);
            Assert.All(links, link => Assert.Contains(link, sitemap));
            Assert.DoesNotContain($"/{item.Slug})", item.PageText);
        });
    }

    [Theory]
    [InlineData("/oferta/wypozyczenie-maszyn?category=Koparko%20%C5%82adowarki", "/oferta/wypozyczenie-maszyn/koparko-ladowarki")]
    [InlineData("/oferta/uslugi?category=Roboty%20ziemne", "/oferta/uslugi/roboty-ziemne")]
    [InlineData("/oferta/transport?category=Transport%20HDS", "/oferta/transport/transport-hds")]
    [InlineData("/oferta/uslugi?category=Nieznana", "/oferta/uslugi")]
    [InlineData("/oferta/wypozyczenie-maszyn/atlas-copco1", BaseUrl + "/oferta/wypozyczenie-maszyn/zageszczarki")]
    public async Task Old_addresses_redirect_for_good(string old, string current)
    {
        // Twice: the answer must not depend on what the output cache holds.
        await _client.GetAsync(current.Replace(BaseUrl, ""));
        for (var i = 0; i < 2; i++)
        {
            var response = await _client.GetAsync(old);
            Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
            Assert.Equal(current, response.Headers.Location!.OriginalString);
        }
    }

    [Fact]
    public async Task Links_on_a_category_page_do_not_inherit_the_category()
    {
        foreach (var (list, category, all) in new[]
        {
            ("/oferta/wypozyczenie-maszyn", "koparki", "Wszystkie maszyny"),
            ("/oferta/uslugi", "roboty-ziemne", "Wszystkie usługi"),
            ("/oferta/transport", "transport-hds", "Wszystkie opcje")
        })
        {
            var html = WebUtility.HtmlDecode(await GetAsync($"{list}/{category}"));
            Assert.Matches($"href=\"{list}\" data-section=\"katalog\">\\s*{all}", html);
            Assert.Matches($"is-active\" href=\"{list}/{category}\"", html);
            Assert.Matches($"<a class=\"dropdown-item\" href=\"{list}\">", html);
        }

        Assert.Contains("Niwelacja terenu, korytowanie, wykopy", await GetAsync("/oferta/uslugi/roboty-ziemne"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/oferta/uslugi/nie-ma-takiej")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/oferta/transport/roboty-ziemne")).StatusCode);
    }

    [Fact]
    public async Task Item_page_has_the_form_structured_data_and_a_markdown_version()
    {
        var html = await GetAsync("/oferta/transport/naczepa-niskopodwoziowa");
        Assert.Contains("<dd>25 ton</dd>", html);
        Assert.Contains("value=\"Naczepa niskopodwoziowa\"", html);
        Assert.Contains("\"@type\":\"BreadcrumbList\"", html);
        Assert.Contains("\"serviceType\":\"Transport niskopodwoziowy i laweta\"", html);
        Assert.DoesNotContain("Input.Machine", html);

        var markdown = await GetAsync("/oferta/transport/naczepa-niskopodwoziowa.md");
        Assert.Contains("## Po co niska platforma", markdown);
        Assert.Contains($"]({BaseUrl}/oferta/transport/laweta-3-osiowa)", markdown);
    }

    [Theory]
    [InlineData("/", "Pn–Pt 6:00–17:00, Sob 7:00–14:00")]
    [InlineData("/kontakt", "niedziela: nieczynne")]
    [InlineData("/rezerwacje", "data-hours=\"[null,[6,17],[6,17],[6,17],[6,17],[6,17],[7,14]]\"")]
    [InlineData("/llms.txt", "Pn–Pt 6:00–17:00, Sob 7:00–14:00")]
    [InlineData("/", "\"dayOfWeek\":[\"Saturday\"],\"opens\":\"07:00\",\"closes\":\"14:00\"")]
    [InlineData("/", "\"sameAs\":[\"https://www.facebook.com/profile.php?id=61596828683283\"]")]
    public async Task Office_hours_and_profile_are_the_same_everywhere(string address, string expected)
    {
        var text = WebUtility.HtmlDecode(await GetAsync(address));
        Assert.Contains(expected, text);
        Assert.DoesNotContain("6:00–16:00", text);
    }

    [Theory]
    [InlineData("/oferta/uslugi/niwelacja-terenu")]
    [InlineData("/oferta/wypozyczenie-maszyn/jcb-4cx")]
    public async Task Contact_form_is_never_shared_between_visitors(string address)
    {
        // A page is only stored once the visitor already has the antiforgery cookie.
        var first = _site.CreateClient();
        await first.GetStringAsync(address);
        var firstToken = Token(await first.GetStringAsync(address));
        var second = _site.CreateClient();
        await second.GetStringAsync(address);

        Assert.NotEqual(firstToken, Token(await second.GetStringAsync(address)));
        Assert.NotEqual(firstToken, Token(await first.GetStringAsync(address)));

        static string Token(string html) => Find(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
    }

    [Fact]
    public async Task Texts_are_added_to_a_database_that_already_holds_the_catalog()
    {
        // The state of the production database: the first migration and an imported catalog.
        await using var site = new GamexSite();
        var connection = site.Services.GetRequiredService<IDbContextFactory<GamexDbContext>>().CreateDbContext().Database.GetConnectionString()!;
        var options = new DbContextOptionsBuilder<GamexDbContext>()
            .UseSqlServer(Regex.Replace(connection, "gamex-tests-", "gamex-tests-old-"))
            .Options;
        await using var db = new GamexDbContext(options);
        try
        {
            const string oldCard = "Usuwanie warstw gruntu pod przyszłe nawierzchnie i konstrukcje drogowe.";
            await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT Categories (Kind, Name, SortOrder) VALUES (1, N'Roboty ziemne', 0);
                INSERT Services (CategoryId, Name, Description, SortOrder) SELECT Id, N'Niwelacja terenu', N'Opis', 0 FROM Categories;
                INSERT Services (CategoryId, Name, Description, SortOrder) SELECT Id, N'Dodana w panelu', N'Opis', 1 FROM Categories;
                INSERT Services (CategoryId, Name, Description, SortOrder) SELECT Id, N'Korytowanie', N'@old', 2 FROM Categories;
                INSERT ServiceImages (ServiceId, Path, IsMain, SortOrder) SELECT Id, N'/images/services/own.webp', 1, 0 FROM Services WHERE Name = N'Niwelacja terenu';
                INSERT Machines (CategoryId, Slug, Brand, Model, SortOrder, IsArchived) SELECT Id, N'jcb-4cx', N'JCB', N'4CX', 0, 0 FROM Categories;
                INSERT Transport (CategoryId, Vehicle, SortOrder) SELECT Id, N'Ciągniki siodłowe', 0 FROM Categories;
                """.Replace("@old", oldCard));

            await db.Database.MigrateAsync();

            var json = site.Services.GetRequiredService<JsonCatalogStore>();
            var expected = json.LoadServices().SelectMany(pair => pair.Value).Single(item => item.Name == "Niwelacja terenu");
            var services = await db.Services.AsNoTracking().Include(service => service.Images).OrderBy(service => service.SortOrder).ToListAsync();
            Assert.Equal(expected.PageText, services[0].PageText!.ReplaceLineEndings("\n"));
            Assert.Equal(expected.PageHeading, services[0].PageHeading);
            Assert.Equal("Opis", services[0].Description);
            Assert.Null(services[1].PageText);
            Assert.Contains("26 ton", (await db.Transport.SingleAsync()).PageText);

            // The new card text only replaces the original one, and a photo only fills a gap.
            Assert.NotEqual(oldCard, services[2].Description);
            Assert.Equal("/images/services/own.webp", Assert.Single(services[0].Images).Path);
            Assert.Empty(services[1].Images);
            Assert.Equal("/images/samples/korytowanie.webp", Assert.Single(services[2].Images).Path);
            var machine = await db.Machines.AsNoTracking().Include(row => row.Images).SingleAsync();
            Assert.Equal("/images/samples/jcb-4cx.webp", Assert.Single(machine.Images).Path);

            await db.GetService<IMigrator>().MigrateAsync("InitialCreate");
            Assert.Equal(oldCard, await db.Services.Where(service => service.Name == "Korytowanie").Select(service => service.Description).SingleAsync());
            Assert.Equal("/images/services/own.webp", (await db.Set<ServiceImageEntity>().SingleAsync()).Path);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task Sample_photos_exist_belong_to_the_right_item_and_name_their_author()
    {
        var store = _site.Services.GetRequiredService<ICatalogStore>();
        var items = store.LoadMachines().Values.SelectMany(list => list)
            .Select(machine => (Owner: $"{machine.Brand} {machine.Model}", Path: machine.MainImagePath, Address: $"/oferta/wypozyczenie-maszyn/{machine.Slug}"))
            .Concat(store.LoadServices().Values.SelectMany(list => list).Select(item => (Owner: item.DisplayName, Path: item.MainImagePath, Address: $"/oferta/uslugi/{item.Slug}")))
            .Concat(store.LoadTransport().Values.SelectMany(list => list).Select(item => (Owner: item.DisplayName, Path: item.MainImagePath, Address: $"/oferta/transport/{item.Slug}")))
            .ToList();
        var samples = SamplePhotos.Machines.Concat(SamplePhotos.Services).Concat(SamplePhotos.Transport).ToList();
        Assert.Equal(samples.Count, samples.Select(photo => photo.SourceUrl).Distinct().Count());

        foreach (var photo in samples)
        {
            var item = Assert.Single(items, item => item.Owner == photo.Owner);
            Assert.Equal(photo.Path, item.Path);
            var file = await _client.GetAsync(photo.Path);
            Assert.Equal("image/webp", file.Content.Headers.ContentType?.MediaType);

            var html = WebUtility.HtmlDecode(await GetAsync(item.Address));
            Assert.Contains("Zdjęcie poglądowe", html);
            Assert.Contains(photo.Author, html);
            Assert.Contains(photo.SourceUrl, html);
            Assert.Contains(photo.License?.Url ?? "domena publiczna", html);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Item_page_shows_every_section_once_with_or_without_a_photo(bool withPhotos)
    {
        await using var site = new GamexSite();
        var client = site.CreateClient();
        if (!withPhotos)
        {
            await using var db = await site.Services.GetRequiredService<IDbContextFactory<GamexDbContext>>().CreateDbContextAsync();
            await db.Database.ExecuteSqlRawAsync("DELETE ServiceImages; DELETE TransportImages;");
        }

        var store = site.Services.GetRequiredService<ICatalogStore>();
        var items = store.LoadServices().Values.SelectMany(list => list).Select(item => (Item: (OfferItem)item, List: "uslugi"))
            .Concat(store.LoadTransport().Values.SelectMany(list => list).Select(item => (Item: (OfferItem)item, List: "transport")));
        foreach (var (item, list) in items)
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/oferta/{list}/{item.Slug}"));
            Assert.Equal(withPhotos, html.Contains("class=\"offer-photos\""));
            foreach (var section in PageText.Parse(item.PageText).Where(section => section.Heading is not null))
            {
                Assert.Single(Regex.Matches(html, $"<h2>{Regex.Escape(section.Heading!)}</h2>"));
            }
        }
    }

    [Fact]
    public async Task Listings_share_one_card_and_a_machine_page_shows_what_else_there_is()
    {
        foreach (var (list, count) in new[] { ("/oferta/wypozyczenie-maszyn", 24), ("/oferta/uslugi", 14), ("/oferta/transport", 5) })
        {
            var html = await GetAsync(list);
            Assert.Equal(count, Regex.Matches(html, "<a class=\"machine-card\" href=").Count);
        }

        var machine = WebUtility.HtmlDecode(await GetAsync("/oferta/wypozyczenie-maszyn/wirtgen-w150-fi"));
        var related = machine[machine.IndexOf("Zobacz też", StringComparison.Ordinal)..];
        Assert.Equal(3, Regex.Matches(related, "class=\"machine-card\"").Count);
        Assert.DoesNotContain("class=\"machine-card\" href=\"/oferta/wypozyczenie-maszyn/wirtgen-w150-fi\"", related);
        Assert.Contains("/oferta/uslugi/frezowanie-nawierzchni", related);
    }

    [Theory]
    [InlineData("services", "Service", "Name", "/oferta/uslugi")]
    [InlineData("transport", "Transport", "Vehicle", "/oferta/transport")]
    public async Task Page_is_edited_in_the_panel(string page, string kind, string nameField, string list)
    {
        await using var site = new GamexSite();
        var admin = await site.SignInAsync();
        var store = site.Services.GetRequiredService<ICatalogStore>();
        var catalog = kind == "Service"
            ? store.LoadServices().ToDictionary(pair => pair.Key, pair => pair.Value.Cast<OfferItem>().ToList())
            : store.LoadTransport().ToDictionary(pair => pair.Key, pair => pair.Value.Cast<OfferItem>().ToList());
        var (category, items) = catalog.First();
        var item = items[0];
        var other = items[1];
        var url = $"/admin/{page}/edit?Category={Uri.EscapeDataString(category)}&{nameField}={Uri.EscapeDataString(item.DisplayName)}";
        await admin.GetStringAsync($"{list}/{item.Slug}");

        var form = await admin.GetStringAsync(url);
        Assert.Contains(WebUtility.HtmlEncode(item.PageHeading!.Split(' ')[0]), form);

        await SaveAsync(item.DisplayName, "Wstęp <b>x</b> i [kontakt](/kontakt) oraz [zły](javascript:alert)\r\n\r\n## Nowy nagłówek\r\n- pierwszy\r\n- drugi");
        var html = WebUtility.HtmlDecode(await admin.GetStringAsync($"{list}/{item.Slug}"));
        Assert.Contains("Mój tytuł", html);
        Assert.Contains("<a href=\"/kontakt\">kontakt</a>", html);
        Assert.Contains("[zły](javascript:alert)", html);
        Assert.Contains("<h2>Nowy nagłówek</h2>", html);
        Assert.Contains("<li>drugi</li>", html);
        Assert.Contains("&lt;b&gt;x&lt;/b&gt;", await admin.GetStringAsync($"{list}/{item.Slug}"));

        Assert.Contains("już istnieje w kategorii", await SaveAsync(other.DisplayName, "Tekst"));
        Assert.Contains("ten sam adres", await SaveAsync(catalog.Keys.Last(), "Tekst"));

        async Task<string> SaveAsync(string name, string text)
        {
            var response = await admin.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = Find(form, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\""),
                [$"Original{kind}Category"] = category,
                [$"Original{kind}{nameField}"] = item.DisplayName,
                [$"{kind}Input.CategoryKey"] = category,
                [$"{kind}Input.{nameField}"] = name,
                [$"{kind}Input.PageHeading"] = "Mój tytuł",
                [$"{kind}Input.PageText"] = text
            }));
            response.EnsureSuccessStatusCode();
            return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        }
    }

    private async Task<List<string>> SitemapAsync() =>
        Regex.Matches(await GetAsync("/sitemap.xml"), "<loc>([^<]+)</loc>")
            .Select(match => match.Groups[1].Value.Replace(BaseUrl, ""))
            .ToList();

    private async Task<string> GetAsync(string address)
    {
        var response = await _client.GetAsync(address);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{address}: {response.StatusCode}");
        return await response.Content.ReadAsStringAsync();
    }

    private static string Find(string html, string pattern)
    {
        var match = Regex.Match(html, pattern);
        Assert.True(match.Success, $"Not found in the page: {pattern}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}
