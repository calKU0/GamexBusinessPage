using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GamexBusinessPage.Tests;

public sealed class CatalogTests
{
    [Fact]
    public async Task Catalog_that_cannot_be_imported_is_shown_from_json_and_does_not_stop_the_others()
    {
        await using var site = new SiteWithOversizedMachine();
        var client = site.CreateClient();
        var store = site.Services.GetRequiredService<ICatalogStore>();
        var json = site.Services.GetRequiredService<JsonCatalogStore>().LoadMachines();

        var shown = store.LoadMachines();
        Assert.Equal(json.Sum(pair => pair.Value.Count), shown.Sum(pair => pair.Value.Count));
        Assert.All(shown.SelectMany(pair => pair.Value), machine => Assert.Equal(0, machine.Id));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/oferta/wypozyczenie-maszyn/jcb-4cx")).StatusCode);
        Assert.All(store.LoadServices().SelectMany(pair => pair.Value), service => Assert.NotEqual(0, service.Id));

        // Shortening the text in the panel stores the whole catalog, not one machine.
        shown.First().Value[0].Equipment.RemoveAll(item => item.Length > 500);
        store.SaveMachines(shown);
        var saved = store.LoadMachines();
        Assert.Equal(json.Sum(pair => pair.Value.Count), saved.Sum(pair => pair.Value.Count));
        Assert.All(saved.SelectMany(pair => pair.Value), machine => Assert.NotEqual(0, machine.Id));
    }

    [Fact]
    public async Task Editing_keeps_the_order_and_refuses_long_texts_and_names_used_elsewhere()
    {
        await using var site = new GamexSite();
        var admin = await site.SignInAsync();
        var store = site.Services.GetRequiredService<ICatalogStore>();
        var (category, machines) = store.LoadMachines().First(pair => pair.Value.Count > 2);
        var order = machines.Select(machine => machine.Slug).ToList();
        var other = store.LoadMachines().First(pair => pair.Key != category && pair.Value.Count > 0).Value[0];

        Assert.Contains("Wyposażenie, pozycja 1", await SaveAsync(machines[0].Brand!, machines[0].Model!, "5 t", new string('x', 501)));
        Assert.Contains("Waga może mieć maksymalnie 100", await SaveAsync(machines[0].Brand!, machines[0].Model!, new string('x', 101)));
        Assert.Contains("już istnieje w kategorii", await SaveAsync(other.Brand!, other.Model!, "5 t"));
        Assert.Equal(machines[0].Weight, store.LoadMachines()[category][0].Weight);

        Assert.Contains("nie-zdjecie.png", await SaveAsync(machines[0].Brand!, machines[0].Model!, "5 t", "Łyżka", brokenPhoto: true));
        var saved = store.LoadMachines()[category];
        Assert.Equal(order, saved.Select(machine => machine.Slug));
        Assert.Equal("5 t", saved[0].Weight);
        Assert.Equal(machines[0].Id, saved[0].Id);

        async Task<string> SaveAsync(string brand, string model, string weight, string equipment = "", bool brokenPhoto = false)
        {
            var url = $"/admin/machines/edit?Category={Uri.EscapeDataString(category)}&Slug={order[0]}";
            var page = await admin.GetStringAsync(url);
            using var form = new MultipartFormDataContent
            {
                { new StringContent(Regex.Match(page, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value), "__RequestVerificationToken" },
                { new StringContent(category), "OriginalMachineCategory" },
                { new StringContent(order[0]), "OriginalMachineSlug" },
                { new StringContent(category), "MachineInput.CategoryKey" },
                { new StringContent(brand), "MachineInput.Brand" },
                { new StringContent(model), "MachineInput.Model" },
                { new StringContent(weight), "MachineInput.Weight" },
                { new StringContent(equipment), "EquipmentItems[0]" }
            };
            if (brokenPhoto)
            {
                form.Add(new ByteArrayContent([1, 2, 3]), "ImageFiles", "nie-zdjecie.png");
            }

            var response = await admin.PostAsync(url, form);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        }
    }

    [Theory]
    [InlineData("services", "Service", "Name")]
    [InlineData("transport", "Transport", "Vehicle")]
    public async Task Editing_a_service_or_transport_keeps_the_order(string page, string kind, string nameField)
    {
        await using var site = new GamexSite();
        var admin = await site.SignInAsync();
        var store = site.Services.GetRequiredService<ICatalogStore>();
        var (category, names) = Names().First(pair => pair.Value.Count > 1);

        var url = $"/admin/{page}/edit?Category={Uri.EscapeDataString(category)}&{nameField}={Uri.EscapeDataString(names[0])}";
        var html = await admin.GetStringAsync(url);
        (await admin.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value,
            [$"Original{kind}Category"] = category,
            [$"Original{kind}{nameField}"] = names[0],
            [$"{kind}Input.CategoryKey"] = category,
            [$"{kind}Input.{nameField}"] = names[0] + " 2"
        }))).EnsureSuccessStatusCode();

        Assert.Equal([names[0] + " 2", .. names.Skip(1)], Names()[category]);

        Dictionary<string, List<string>> Names() => kind == "Service"
            ? store.LoadServices().ToDictionary(pair => pair.Key, pair => pair.Value.Select(item => item.Name!).ToList())
            : store.LoadTransport().ToDictionary(pair => pair.Key, pair => pair.Value.Select(item => item.Vehicle!).ToList());
    }

    [Fact]
    public async Task Unreadable_photo_keeps_its_place_in_the_result()
    {
        var root = Directory.CreateTempSubdirectory("gamex-photos-");
        try
        {
            using var bitmap = new SKBitmap(2, 2);
            using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            var service = new ImageService(new WebRoot(root.FullName), NullLogger<ImageService>.Instance);

            var paths = await service.ProcessAndSaveImagesAsync([Upload([1, 2, 3], "bad.png"), Upload(png.ToArray(), "good.png")], "machines");

            Assert.Null(paths[0]);
            Assert.StartsWith("/images/machines/good_", paths[1]);
        }
        finally
        {
            root.Delete(recursive: true);
        }

        static FormFile Upload(byte[] content, string name) => new(new MemoryStream(content), 0, content.Length, "ImageFiles", name);
    }

    [Fact]
    public void Structured_data_cannot_close_its_script_element()
    {
        const string text = "Koparka </script><script>alert(1)</script> żółta";
        var json = SchemaBuilder.Serialize(new Dictionary<string, object?> { ["name"] = text });

        Assert.DoesNotContain("<", json);
        Assert.Contains("żółta", json);
        Assert.Equal(text, JsonDocument.Parse(json).RootElement.GetProperty("name").GetString());
    }

    private sealed class SiteWithOversizedMachine : GamexSite
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            var json = new JsonCatalogStore(Path.GetDirectoryName(MailDirectory)!);
            var machines = json.LoadMachines();
            machines.First().Value[0].Equipment.Add(new string('x', 501));
            json.SaveMachines(machines);
        }
    }

    private sealed class WebRoot(string path) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = path;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = path;
        public string EnvironmentName { get; set; } = "Test";
    }
}
