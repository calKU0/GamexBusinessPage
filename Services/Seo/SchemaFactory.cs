using GamexBusinessPage.Models.Catalog;

namespace GamexBusinessPage.Services.Seo
{
    public static class SchemaFactory
    {
        public static Dictionary<string, object?> GetLocalBusinessSchema(string baseUrl)
        {
            return new Dictionary<string, object?>
            {
                ["@type"] = new[] { "LocalBusiness", "GeneralContractor" },
                ["@id"] = $"{baseUrl}/#organization",
                ["name"] = "GAMEX Olkusz",
                ["legalName"] = "Grzegorz Żurek Przedsiębiorstwo Produkcyjno-Usługowo-Handlowe „GAMEX”",
                ["alternateName"] = new[] { "P.P.U.H. GAMEX", "Gamex Olkusz", "GAMEX Grzegorz Żurek" },
                ["url"] = baseUrl,
                ["logo"] = new Dictionary<string, object?>
                {
                    ["@type"] = "ImageObject",
                    ["url"] = $"{baseUrl}/images/logo.png",
                    ["width"] = 1773,
                    ["height"] = 744
                },
                ["image"] = new[]
                {
                    $"{baseUrl}/images/road-renovation-1.webp",
                    $"{baseUrl}/images/road-renovation-3.webp",
                    $"{baseUrl}/images/machines.webp"
                },
                ["telephone"] = "+48601450146",
                ["email"] = "gamexolkusz@poczta.fm",
                ["priceRange"] = "$$",
                ["currenciesAccepted"] = "PLN",
                ["paymentAccepted"] = "Przelew bankowy, gotówka",
                ["vatID"] = "PL6370112668",
                ["taxID"] = "6370112668",
                ["foundingDate"] = "1994",
                ["slogan"] = "Wynajem maszyn budowlanych i budowa dróg od 1994 roku",
                ["description"] = "GAMEX Olkusz – wypożyczalnia maszyn budowlanych z operatorem oraz budowa i remonty dróg, chodników, parkingów i placów. Działamy w województwie małopolskim, śląskim i świętokrzyskim od 1994 roku.",
                ["knowsAbout"] = new[]
                {
                    "wynajem maszyn budowlanych",
                    "wypożyczalnia koparek",
                    "budowa dróg",
                    "remonty dróg",
                    "budowa chodników",
                    "układanie kostki brukowej",
                    "roboty ziemne",
                    "nawierzchnie asfaltowe",
                    "transport materiałów sypkich",
                    "transport maszyn budowlanych HDS"
                },
                ["sameAs"] = new[]
                {
                    "https://www.facebook.com/profile.php?id=61596828683283",
                },
                ["hasMap"] = "https://maps.google.com/?cid=15947678854369938753",
                ["address"] = new Dictionary<string, object?>
                {
                    ["@type"] = "PostalAddress",
                    ["streetAddress"] = CompanyAddress.Street,
                    ["addressLocality"] = CompanyAddress.City,
                    ["postalCode"] = CompanyAddress.PostalCode,
                    ["addressRegion"] = "małopolskie",
                    ["addressCountry"] = "PL"
                },
                ["geo"] = new Dictionary<string, object?>
                {
                    ["@type"] = "GeoCoordinates",
                    ["latitude"] = CompanyAddress.Latitude,
                    ["longitude"] = CompanyAddress.Longitude
                },
                ["contactPoint"] = new[]
                {
                    new Dictionary<string, object?>
                    {
                        ["@type"] = "ContactPoint",
                        ["telephone"] = "+48601450146",
                        ["email"] = "gamexolkusz@poczta.fm",
                        ["contactType"] = "sales",
                        ["areaServed"] = "PL",
                        ["availableLanguage"] = new[] { "pl" }
                    }
                },
                ["openingHoursSpecification"] = new[]
                {
                    BuildOpeningHours(OfficeHours.Weekdays, "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"),
                    BuildOpeningHours(OfficeHours.Saturday, "Saturday")
                },
                ["areaServed"] = new object[]
                {
                    new Dictionary<string, object?> { ["@type"] = "AdministrativeArea", ["name"] = "województwo małopolskie" },
                    new Dictionary<string, object?> { ["@type"] = "AdministrativeArea", ["name"] = "województwo śląskie" },
                    new Dictionary<string, object?> { ["@type"] = "AdministrativeArea", ["name"] = "województwo świętokrzyskie" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Olkusz" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Bukowno" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Wolbrom" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Trzebinia" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Chrzanów" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Sławków" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Jaworzno" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Dąbrowa Górnicza" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Sosnowiec" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Zawiercie" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Kraków" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Katowice" },
                    new Dictionary<string, object?> { ["@type"] = "City", ["name"] = "Kielce" }
                },
                ["hasOfferCatalog"] = new Dictionary<string, object?>
                {
                    ["@type"] = "OfferCatalog",
                    ["name"] = "Usługi budowlane, wynajem maszyn i transport",
                    ["itemListElement"] = new object[]
                    {
                        BuildOffer("Wynajem maszyn budowlanych z operatorem",
                                   "Krótko- i długoterminowy wynajem koparek, koparko-ładowarek, minikoparek, walców, rozkładarek asfaltu i frezarek wraz z operatorem.",
                                   $"{baseUrl}/oferta/wypozyczenie-maszyn"),
                        BuildOffer("Budowa i remonty dróg oraz chodników",
                                   "Roboty ziemne, podbudowy, nawierzchnie bitumiczne, kostka brukowa, krawężniki, parkingi i place manewrowe.",
                                   $"{baseUrl}/oferta/uslugi"),
                        BuildOffer("Transport materiałów sypkich i maszyn",
                                   "Przewóz kruszyw, piasku i gruzu, transport niskopodwoziowy maszyn budowlanych oraz rozładunek dźwigiem HDS.",
                                   $"{baseUrl}/oferta/transport")
                    }
                }
            };
        }

        /// <summary>A service or a means of transport, without prices: they are set per job.</summary>
        public static Dictionary<string, object?> BuildOfferService(
            OfferItem item, string url, string? description, Dictionary<string, object?> localBusiness)
        {
            var schema = new Dictionary<string, object?>
            {
                ["@type"] = "Service",
                ["name"] = item.DisplayName,
                ["serviceType"] = item.CategoryDisplayName,
                ["url"] = url,
                ["description"] = description,
                ["provider"] = new Dictionary<string, object?> { ["@id"] = localBusiness["@id"] },
                ["areaServed"] = localBusiness["areaServed"]
            };

            if (!string.IsNullOrWhiteSpace(item.MainImagePath))
            {
                schema["image"] = SiteUrls.BaseUrl + item.MainImagePath;
            }

            return schema;
        }

        private static Dictionary<string, object?> BuildOpeningHours(DayHours hours, params string[] days) => new()
        {
            ["@type"] = "OpeningHoursSpecification",
            ["dayOfWeek"] = days,
            ["opens"] = $"{hours.Opens:00}:00",
            ["closes"] = $"{hours.Closes:00}:00"
        };

        private static Dictionary<string, object?> BuildOffer(string name, string description, string url)
        {
            return new Dictionary<string, object?>
            {
                ["@type"] = "Offer",
                ["url"] = url,
                ["itemOffered"] = new Dictionary<string, object?>
                {
                    ["@type"] = "Service",
                    ["name"] = name,
                    ["description"] = description,
                    ["serviceType"] = name,
                    ["areaServed"] = new[] { "województwo małopolskie", "województwo śląskie", "województwo świętokrzyskie" }
                }
            };
        }

        /// <summary>
        /// A machine as a rental service. It used to be a Product with a fixed
        /// 4.0/5 rating and a price of 0: Google showed those stars as a review
        /// snippet although no review appears on the page, which breaks its
        /// structured data rules, and a price of 0 can be shown as "free".
        /// Service has no rich result of its own, so it carries the facts without
        /// promising anything the page does not show.
        /// </summary>
        public static Dictionary<string, object?> BuildMachineRentalService(
            MachineItem machine, string url, string description, object? providerId)
        {
            const string baseUrl = SiteUrls.BaseUrl;

            return new Dictionary<string, object?>
            {
                ["@type"] = "Service",
                ["name"] = $"Wynajem {machine.DisplayName} z operatorem",
                ["serviceType"] = $"Wynajem maszyn budowlanych – {machine.CategoryDisplayName}",
                ["url"] = url,
                ["description"] = description,
                ["image"] = string.IsNullOrWhiteSpace(machine.MainImagePath)
                    ? $"{baseUrl}/images/machines/default-machine.webp"
                    : $"{baseUrl}{machine.MainImagePath}",
                ["category"] = machine.CategoryDisplayName,
                ["provider"] = new Dictionary<string, object?> { ["@id"] = providerId },
                ["areaServed"] = new[] { "województwo małopolskie", "województwo śląskie", "województwo świętokrzyskie" },
                ["brand"] = string.IsNullOrWhiteSpace(machine.Brand)
                    ? null
                    : new Dictionary<string, object?> { ["@type"] = "Brand", ["name"] = machine.Brand },
                ["offers"] = new Dictionary<string, object?>
                {
                    ["@type"] = "Offer",
                    ["url"] = url,
                    ["businessFunction"] = "http://purl.org/goodrelations/v1#LeaseOut",
                    ["availability"] = "https://schema.org/InStock",
                    ["description"] = "Stawka godzinowa lub dobowa ustalana indywidualnie – wycena bezpłatna",
                    ["seller"] = new Dictionary<string, object?> { ["@id"] = providerId }
                }
            };
        }
    }
}
