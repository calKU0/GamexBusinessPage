# Gamex Olkusz - Business Website

> 💼 **Commercial Project**

Corporate website for **Gamex Olkusz**, built with **ASP.NET Core Razor Pages (.NET 10)**.  
The project combines a public offer website and online machine booking with an authenticated
admin area for the catalog and the bookings.

## Overview

The application presents:

- machine rental offer with online booking,
- road and construction services,
- transport offer,
- realizations and company information,
- a protected contact form with anti-spam safeguards,
- SEO-oriented metadata and structured data,
- a Markdown version of the content for AI agents.

## Main Capabilities

### Public website

- SEO-friendly, lowercase routes (e.g. `/oferta/wypozyczenie-maszyn/{slug}`, `/kontakt`).
- Dynamic offer pages based on the catalog in SQL Server (or the JSON files in `Data/`, see [Database](#database)).
- Machine details pages with per-machine schema data and contact preselection.
- Dedicated pages for `Oferta`, `Transport`, `Usługi`, `Realizacje`, `Rezerwacje` and `Dotacja`.
- Generated `sitemap.xml` endpoint including static and dynamic machine URLs.
- `/llms.txt` and a `.md` version of the content pages for AI agents (`Services/Seo/SiteMarkdown.cs`).

### Contact flow

- Contact form endpoint in `Pages/Contact.cshtml.cs`.
- Server-side message sending through SMTP (`ContactEmailService`).
- Form hardening via `ContactFormProtectionService`:
  - honeypot field,
  - protected form token with expiration,
  - per-IP rate limiting,
  - per-email submission cooldown.

### Admin panel

- Cookie-based admin authentication (`/Admin/Login`).
- Authorization policy protecting the whole `/Admin` area except the login page.
- Catalog management for:
  - machines,
  - services,
  - transport,
  - manufacturers and their logos (the strip on the home page),
  - display order (`/admin/order`).
- Booking management, described [below](#machine-bookings).
- Image processing pipeline (`ImageService`, SkiaSharp) with:
  - upload validation by content, not extension; rejected files are named in the panel,
  - resize,
  - WebP conversion,
  - main image selection,
  - physical file deletion.

### Machine bookings

- `/rezerwacje`: availability calendar (month, week, day) and the booking form.
- Every machine page has a compact month calendar that passes the picked days to the form.
- `/rezerwacja/{token}`: the customer's booking, with cancelling, `.ics` and Google Calendar.
- `/admin/bookings`: list and calendar with filters, sorting, notes, confirming, editing and cancelling.
- REST API under `/api` (`Services/Booking/BookingEndpoints.cs`); the admin part needs the panel login and an antiforgery header.
- A slot is held as soon as it is sent; the office then confirms it. A row lock per
  machine keeps two simultaneous requests from taking the same slot.
- E-mails go through the `OutboxEmails` table and a background worker, so a mail
  server outage only delays them. Attempts are repeated for about a day and a half;
  the panel lists messages that failed and can send them again. Reminders go out
  24 h before the start.
- The panel sends PUT and DELETE as POST with `X-HTTP-Method-Override`, because IIS
  with the WebDAV module refuses those two methods before the site sees them.

### Protection against abuse

- Booking form: hidden trap field, signed opening time (sent within 3 s means a script),
  limits per address and per e-mail. Contact form: the same signed time, limits and a cooldown.
- Admin login: 10 attempts per 15 minutes from one address, then status 429.
- An IPv6 visitor is counted by the /64 network, not by the single address.
- Every response forbids framing by other sites and content sniffing (`Services/Security/SecurityHeaders.cs`).
- The limits are kept in memory, so an application restart clears them.

## Database

SQL Server is **optional**. Without `ConnectionStrings:Gamex` the site serves the JSON
files from `Data/` and hides everything about bookings. With it, the first start creates
the tables (EF Core migrations) and imports the JSON catalog. Every later save in the
admin panel goes to the database and is mirrored to `Data/`, which the site falls back
to when the database is unreachable.

```json
{
  "ConnectionStrings": { "Gamex": "Server=...;Database=Gamex;..." },
  "Booking": {
    "PublicBaseUrl": "https://gamex-olkusz.pl",
    "MailPickupDirectory": ""
  }
}
```

`MailPickupDirectory` is for local work: messages are written there as `.eml` files
instead of being sent. The remaining `Booking` settings and their defaults are in
`Models/Booking/BookingSettings.cs`.

A new migration after changing the model:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --output-dir Database/Migrations
```

### Tests

They run the whole site against a temporary database on `localhost\SQLEXPRESS`; set
`GAMEX_TEST_SQL` to use another server.

```bash
dotnet test Tests/GamexBusinessPage.Tests.csproj
```

## Screenshots

The customers and bookings shown are made up.

### Home page

![Home page](Screenshots/home.png)

### Machine categories

![Machine categories](Screenshots/machine-categories.png)

### Machine page

Parameters and description next to a calendar of free days, which leads straight to the booking form.

![Machine page with the availability calendar](Screenshots/machine-details.png)

### Booking a machine

The customer picks free days in the calendar and leaves contact details.

![Booking calendar and form](Screenshots/booking.png)

### The customer's booking

Opened with the link from the e-mail: status, calendar export and cancelling.

![Booking details for the customer](Screenshots/booking-details.png)

### Confirmation e-mail

![Confirmation e-mail](Screenshots/booking-mail.png)

### On a phone

![Home page, machine calendar and booking form on a phone](Screenshots/mobile.png)

### Admin panel: machines

The list of machines, where the company edits its own offer.

![Admin panel, list of machines](Screenshots/admin-panel.png)

### Admin panel: bookings

The list, with statistics, filters and confirming in one click.

![Admin panel, list of bookings](Screenshots/admin-bookings.png)

The same bookings in a calendar: confirmed ones in green, waiting ones in orange, cancelled ones struck through.

![Admin panel, calendar of bookings](Screenshots/admin-bookings-calendar.png)

## Front-end

Bootstrap and Font Awesome were replaced with project-owned equivalents on the
public pages. What still comes from another origin:

- the Google tag, in production only and never on a customer's own booking page,
- the Google map on the contact page,
- Swiper, only on machine pages with more than one photo.

- **Styles** are authored in `Styles/`, split into 17 topic files (tokens, base,
  primitives, buttons, layout, navigation, per-page sections, animations,
  accessibility, responsive). They are concatenated into a single
  `wwwroot/css/site.css` at build time, which public pages carry inline
  (`Services/InlineStylesheet.cs`). Booking styles are a separate
  `wwwroot/css/booking.css`, loaded only where there is a calendar.
- **Grid and utilities** (`Styles/00-grid.css`) are a hand-picked subset of the
  Bootstrap classes the markup actually uses. Full Bootstrap and
  Font Awesome are still loaded by `_AdminLayout` only, which is excluded from
  search engines.
- **Icons** come from an inline SVG sprite (`Pages/Shared/_IconSprite.cshtml`,
  23 symbols) used through `<svg class="ico"><use href="#i-name"></use></svg>`.
  They inherit `currentColor` and scale with the font size.
- **Typefaces** (Barlow, Barlow Condensed) are self-hosted from `wwwroot/fonts`
  as 12 subsetted `woff2` files. See [Styles/FONTS.md](Styles/FONTS.md) for the
  licence terms and for how to add a weight.
- **JavaScript** (`wwwroot/js/site.js`) is progressive enhancement only: header
  scroll state, scrollspy, scroll reveal, counters, hero parallax and the mobile
  menu. Without it every page stays fully readable and navigable; only the booking
  calendar needs JavaScript, and it then shows the phone number instead.
- **Booking calendar**: FullCalendar 6, self-hosted in `wwwroot/lib/fullcalendar`.
- **Motion** is limited to `transform` and `opacity` so it cannot cause layout
  shift, and it honours `prefers-reduced-motion`.

### Stylesheet build

`wwwroot/css/site.css` is **generated** and is not tracked in git. The
`BundleGamexStyles` target in `GamexBusinessPage.csproj` concatenates
`Styles/*.css` in filename order and writes the result on every build.

```bash
dotnet build
```

Notes:

- The target is attached through `InitialTargets`, so it runs before the static
  asset pipeline computes fingerprints. It also runs on a fresh clone.
- Editing anything in `Styles/` or `wwwroot/` requires a rebuild and an app
  restart before the change is served.
- Static asset compression is disabled in `Debug` and enabled in `Release`.

## SEO

- Per-page `title`, `description`, `keywords`, canonical URL and Open Graph tags.
- JSON-LD structured data assembled by `Services/Seo/SchemaBuilder.cs` and
  `Services/Seo/SchemaFactory.cs`: `LocalBusiness` + `GeneralContractor`, `WebSite`,
  `WebPage`, `BreadcrumbList`, `FAQPage`, `ItemList`, `Service`, `Offer`,
  `OfferCatalog`, `PostalAddress`, `GeoCoordinates`, `OpeningHoursSpecification`.
- Consistent NAP (name, address, phone) across the contact bar, footer, contact
  page and structured data.
- `areaServed` declared at both voivodeship and city level (małopolskie,
  śląskie, świętokrzyskie).
- Breadcrumbs rendered from `Pages/Shared/_Breadcrumb.cshtml` and mirrored into
  `BreadcrumbList`.
- Unique per-machine descriptions in the catalog; the first sentence
  becomes that page's meta description.
- `wwwroot/robots.txt` keeps `/admin`, `/api`, customers' booking pages and
  `returnUrl` variants away from crawlers while leaving category views crawlable.

## Accessibility

- Skip link to `#tresc` as the first focusable element (WCAG 2.4.1).
- Visible keyboard focus styles (WCAG 2.4.7).
- Touch targets of at least 44x44 px on interactive controls (WCAG 2.5.8).
- Accessibility widget (`wwwroot/js/accessibility-widget.js`) offering font
  scaling, a high-contrast mode and a light-background mode, persisted in
  `localStorage`.
- `prefers-reduced-motion` support throughout `Styles/12-animations.css`.

## Technical Notes

- **Framework:** `ASP.NET Core Razor Pages` on `net10.0`.
- **Caching:** memory cache (`CatalogCache`) plus per-page `[OutputCache]`
  attributes. There is deliberately **no base output-cache policy** - it also
  covered static files and the contact page's antiforgery token. A save in the panel
  clears the cached catalog pages at once.
- **Data source:** SQL Server through EF Core 10, with the JSON files in `Data/`
  as the import source, mirror and fallback (see [Database](#database)).
- **Imaging:** `SkiaSharp`.
- **Routing:** lowercase URL convention enabled globally.
- **Static assets:** served through `MapStaticAssets` with build-time fingerprinting.

## Project Structure

- `Pages/` - Razor Pages (public pages + admin pages).
- `Pages/Shared/` - layout, breadcrumb, contact form and icon sprite partials.
- `Styles/` - CSS source files, bundled into `wwwroot/css/site.css` at build time.
- `Models/` and `Services/` - types and logic, split by feature:
  - `Catalog/` - machines, services, transport and manufacturers: storage, cache and admin edits,
  - `Booking/` - booking rules, REST API and mail,
  - `Contact/` - contact form, spam protection and SMTP settings,
  - `Security/` - login limit, form timing, visitor address and response headers,
  - `Seo/` - structured data, public addresses and the Markdown version of the site.
- `Database/` - EF Core context, tables and migrations.
- `Data/` - JSON copy of the offer catalogs, not deployed: the server keeps its own.
- `Tests/` - xUnit tests of the booking API, mail, catalog, security and running without a database.
- `Screenshots/` - images used in this file.
- `wwwroot/` - static assets (generated CSS, JS, images, self-hosted fonts).

## Configuration

`appsettings.json` and `appsettings.Development.json` are not tracked. The
application expects these sections:

| Section | Purpose |
|---|---|
| `ConnectionStrings` | `Gamex`, the SQL Server database; optional, see [Database](#database) |
| `Booking` | public address for links in e-mails, limits and reminder time |
| `Admin` | admin panel password (`Password`) and optional `MaxLoginAttempts` |
| `Smtp` | outgoing mail server, sender address and `TimeoutSeconds` |
| `ContactForm` | recipient address and name, also used for booking notifications |
| `ContactFormProtection` | rate limits, cooldowns and token lifetime |

## License

This project is developed as a commercial website for Gamex Olkusz. Branding assets and business content remain proprietary.
See the [LICENSE](LICENSE) file for more information.
