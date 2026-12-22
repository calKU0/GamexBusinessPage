using GamexBusinessPage.Models.Booking;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Security;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text;

namespace GamexBusinessPage.Services.Booking;

/// <summary>
/// The REST API behind the booking calendar (/api) and the admin panel (/api/admin).
/// </summary>
public static class BookingEndpoints
{
    public const string RateLimitPolicy = "booking";

    /// <summary>Name the booking form signs its opening time under.</summary>
    public const string FormName = "GamexBusinessPage.BookingForm";

    private const int MaxBodyBytes = 16 * 1024;

    public static void MapBookingApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));

        api.MapGet("/machines", GetMachines);
        api.MapGet("/machines/{id:int}/availability", GetAvailabilityAsync);
        api.MapPost("/bookings", CreateAsync).RequireRateLimiting(RateLimitPolicy);
        api.MapGet("/bookings/{token}/calendar.ics", GetCalendarFileAsync);

        var admin = api.MapGroup("/admin/bookings")
            .RequireAuthorization("AdminPolicy")
            .AddEndpointFilter(RequireAntiforgeryTokenAsync);

        admin.MapGet("/", (BookingService bookings, [AsParameters] BookingQuery query, CancellationToken cancellationToken)
            => bookings.SearchAsync(query, cancellationToken));
        admin.MapGet("/statistics", (BookingService bookings, CancellationToken cancellationToken)
            => bookings.GetStatisticsAsync(cancellationToken));
        admin.MapGet("/failed-mails", (BookingService bookings, CancellationToken cancellationToken)
            => bookings.GetFailedMailsAsync(cancellationToken));
        admin.MapPost("/failed-mails/{id:int}/retry", async (BookingService bookings, int id)
            => await bookings.RetryMailAsync(id)
                ? Results.NoContent()
                : Results.Problem("Ten mail został już wysłany albo jest właśnie wysyłany.", statusCode: StatusCodes.Status409Conflict));
        admin.MapGet("/{id:int}", async (BookingService bookings, int id)
            => await bookings.FindAsync(id) is { } booking ? Results.Ok(BookingRow.From(booking)) : Problem(BookingResult.NotFound()));
        admin.MapPost("/", async (BookingService bookings, SaveBookingRequest request)
            => ToResponse(await bookings.CreateByOfficeAsync(request), isNew: true));
        admin.MapPut("/{id:int}", async (BookingService bookings, int id, SaveBookingRequest request)
            => ToResponse(await bookings.UpdateAsync(id, request)));
        admin.MapPost("/{id:int}/confirm", async (BookingService bookings, int id)
            => ToResponse(await bookings.ConfirmAsync(id)));
        // Cancelling keeps the row: the office needs the history, and the statistics
        // count it.
        admin.MapDelete("/{id:int}", async (BookingService bookings, int id)
            => ToResponse(await bookings.CancelByOfficeAsync(id)));
    }

    private static IResult GetMachines(CatalogCache catalog)
    {
        return Results.Ok(catalog.GetMachineCatalog().Machines.Where(machine => machine.Id > 0).Select(machine => new
        {
            machine.Id,
            Name = machine.DisplayName,
            Category = machine.CategoryDisplayName,
            Url = $"{SiteMarkdown.MachinesPath}/{machine.Slug}",
            Image = machine.MainImagePath
        }));
    }

    private static async Task<IResult> GetAvailabilityAsync(
        int id,
        DateTime from,
        DateTime to,
        CatalogCache catalog,
        BookingService bookings,
        CancellationToken cancellationToken)
    {
        if (catalog.GetMachineCatalog().Machines.All(machine => machine.Id != id))
        {
            return Results.Problem("Nie znaleziono maszyny.", statusCode: StatusCodes.Status404NotFound);
        }

        // A calendar month with its edges is six weeks. More than a quarter at once
        // is not something the page asks for.
        if (to <= from || (to - from).TotalDays > 100)
        {
            return Results.Problem("Nieprawidłowy zakres dat.", statusCode: StatusCodes.Status400BadRequest);
        }

        return Results.Ok(await bookings.GetBusyAsync(id, from, to, cancellationToken));
    }

    private static async Task<IResult> CreateAsync(
        CreateBookingRequest request,
        BookingService bookings,
        FormTimestamp formTimestamp,
        IOptions<BookingSettings> settings,
        ILogger<BookingService> logger)
    {
        if (!string.IsNullOrWhiteSpace(request.Website))
        {
            logger.LogWarning("Booking form honeypot field was filled. Request refused.");
            return Results.Problem("Nie udało się wysłać rezerwacji. Zadzwoń: 601 450 146.", statusCode: StatusCodes.Status400BadRequest);
        }

        var formAge = formTimestamp.Age(FormName, request.FormToken);
        if (formAge < TimeSpan.FromSeconds(settings.Value.MinimumFormSeconds))
        {
            return Results.Problem("Formularz został wysłany za szybko. Odczekaj chwilę i kliknij jeszcze raz.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (formAge is null || formAge > TimeSpan.FromHours(settings.Value.FormMaxAgeHours))
        {
            // The tab was open for very long, or the server restarted with new keys.
            // A fresh token lets the visitor send again without retyping the form.
            return Results.Problem(
                "Formularz był długo otwarty. Sprawdź termin i kliknij „Zarezerwuj” jeszcze raz.",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["formToken"] = formTimestamp.Create(FormName) });
        }

        var result = await bookings.CreateAsync(request);
        if (result.Outcome != BookingOutcome.Ok)
        {
            return Problem(result);
        }

        var url = $"/rezerwacja/{result.Booking!.Token}";
        return Results.Created(url, new CreatedBooking(result.Booking.Reference, url));
    }

    private static async Task<IResult> GetCalendarFileAsync(string token, BookingService bookings, BookingEmails emails)
    {
        var booking = await bookings.FindByTokenAsync(token);
        return booking is null
            ? Problem(BookingResult.NotFound())
            : Results.File(
                Encoding.UTF8.GetBytes(BookingCalendarFile.Build(booking, emails.ManageUrl(booking))),
                "text/calendar; charset=utf-8",
                $"rezerwacja-{booking.Reference}.ics");
    }

    /// <summary>
    /// The admin API is authorized by a cookie, which a browser attaches to requests
    /// made by other sites as well. Changes therefore also need the token that only
    /// the admin page itself can read.
    /// </summary>
    private static async ValueTask<object?> RequireAntiforgeryTokenAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (!HttpMethods.IsGet(context.HttpContext.Request.Method))
        {
            var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            if (!await antiforgery.IsRequestValidAsync(context.HttpContext))
            {
                return Results.Problem("Sesja wygasła. Odśwież stronę.", statusCode: StatusCodes.Status400BadRequest);
            }
        }

        return await next(context);
    }

    private static IResult ToResponse(BookingResult result, bool isNew = false)
    {
        if (result.Outcome != BookingOutcome.Ok)
        {
            return Problem(result);
        }

        var row = BookingRow.From(result.Booking!);
        return isNew ? Results.Created($"/api/admin/bookings/{row.Id}", row) : Results.Ok(row);
    }

    private static IResult Problem(BookingResult result) => result.Outcome switch
    {
        BookingOutcome.Invalid => Results.ValidationProblem(
            result.Errors!.ToDictionary(error => error.Key, error => new[] { error.Value }),
            detail: "Popraw zaznaczone pola."),
        BookingOutcome.Conflict => Results.Problem(result.Message, statusCode: StatusCodes.Status409Conflict),
        _ => Results.Problem(result.Message, statusCode: StatusCodes.Status404NotFound)
    };
}
