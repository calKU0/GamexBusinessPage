using GamexBusinessPage.Models.Catalog;
using Microsoft.AspNetCore.Mvc.Testing;
using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;

namespace GamexBusinessPage.Tests;

/// <summary>Category texts, machine headings, the address and compression.</summary>
public sealed class SeoTests : IClassFixture<GamexSite>
{
    private readonly HttpClient _client;

    public SeoTests(GamexSite site)
    {
        _client = site.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    [Fact]
    public async Task Category_texts_belong_to_a_category_and_their_links_work()
    {
        var sitemap = await _client.GetStringAsync("/sitemap.xml");
        bool IsPage(string path) => sitemap.Contains($"<loc>https://gamex-olkusz.pl{path}</loc>", StringComparison.Ordinal);

        foreach (var slug in CategoryText.Slugs)
        {
            var address = new[] { "wypozyczenie-maszyn", "transport" }.Select(list => $"/oferta/{list}/{slug}").Single(IsPage);
            var text = CategoryText.For(slug)!;
            var html = await GetAsync(address);

            Assert.InRange(text.Description.Length, 100, 160);
            Assert.Contains($"<meta name=\"description\" content=\"{text.Description}\"", html);
            Assert.Contains(text.Lead, html);
            Assert.All(PageText.Parse(text.Text), part => Assert.Contains($"<h2>{part.Heading}</h2>", html));

            var links = Regex.Matches(text.Text, @"\]\(([^)]+)\)").Select(match => match.Groups[1].Value).ToList();
            Assert.NotEmpty(links);
            Assert.All(links, link => Assert.True(IsPage(link), link));
        }
    }

    [Fact]
    public async Task Category_without_its_own_text_keeps_the_general_one()
    {
        Assert.Contains("do wynajęcia z operatorem z bazy pod Olkuszem", await GetAsync("/oferta/wypozyczenie-maszyn/frezarki"));
    }

    [Fact]
    public async Task Category_texts_are_in_the_Markdown_version_too()
    {
        Assert.Contains("### Koparka kołowa czy gąsienicowa", await GetAsync("/oferta/wypozyczenie-maszyn.md"));
        Assert.Contains("### Laweta czy naczepa niskopodwoziowa", await GetAsync("/oferta/transport.md"));
    }

    [Fact]
    public async Task Machine_heading_names_the_kind_of_machine()
    {
        Assert.Matches("<h1[^>]*>Wynajem koparko-ładowarki JCB 4CX</h1>", await GetAsync("/oferta/wypozyczenie-maszyn/jcb-4cx"));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/kontakt")]
    [InlineData("/oferta/wypozyczenie-maszyn.md")]
    public async Task Address_is_the_one_from_the_Google_profile(string address)
    {
        var text = await GetAsync(address);
        Assert.Contains("Osiek 233a, 32-300 Olkusz", text);
        Assert.DoesNotContain("32-300 Osiek", text);
        Assert.DoesNotMatch("Osiek 233(?!a)", text);
    }

    [Theory]
    [InlineData("/", "br", true)]
    [InlineData("/", "gzip", true)]
    [InlineData("/oferta/wypozyczenie-maszyn/koparki", "gzip", true)]
    [InlineData("/js/site.js", "gzip", true)]
    [InlineData("/sitemap.xml", "gzip", true)]
    [InlineData("/Admin/Login", "gzip", false)]
    [InlineData("/rezerwacja/unknown", "gzip", false)]
    [InlineData("/", "identity", false)]
    public async Task Public_pages_are_compressed_and_private_ones_are_not(string address, string encoding, bool compressed)
    {
        // Twice, because the second answer comes from the output cache.
        for (var i = 0; i < 2; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.Add("Accept-Encoding", encoding);
            using var response = await _client.SendAsync(request);

            Assert.Equal(compressed ? [encoding] : Array.Empty<string>(), response.Content.Headers.ContentEncoding);
            if (address == "/" && encoding == "gzip")
            {
                await using var stream = new GZipStream(await response.Content.ReadAsStreamAsync(), CompressionMode.Decompress);
                using var reader = new StreamReader(stream);
                Assert.EndsWith("</html>", (await reader.ReadToEndAsync()).TrimEnd());
            }
        }
    }

    private async Task<string> GetAsync(string address) => WebUtility.HtmlDecode(await _client.GetStringAsync(address));
}
