using GamexBusinessPage.Models.Booking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GamexBusinessPage.Services.Booking;

/// <summary>
/// Answers 404 on a booking page while no database is configured. A resource filter
/// runs before the page model is created, so its services need not even exist.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RequiresBookingAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (!context.HttpContext.RequestServices.GetRequiredService<BookingFeature>().IsEnabled)
        {
            context.Result = new NotFoundResult();
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
