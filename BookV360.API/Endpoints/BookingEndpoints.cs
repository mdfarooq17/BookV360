using System.Security.Claims;
using BookV360.Business;
using BookV360.Models;

namespace BookV360.API;

public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this WebApplication app)
    {
        var customer = app.MapGroup("/api").RequireAuthorization();
        customer.MapGet("/me", (ClaimsPrincipal user) => new
        {
            id = user.FindFirstValue(ClaimTypes.NameIdentifier),
            admin = user.IsInRole("Admin")
        });
        customer.MapGet("/bookings", (ClaimsPrincipal user, PortalService service) => service.MyBookings(UserId(user)));
        customer.MapPost("/bookings", async (Booking input, ClaimsPrincipal user, BookingService booking) =>
            await booking.BookAsync(input, UserId(user)));
        customer.MapPost("/payments", async (PaymentSubmission input, ClaimsPrincipal user, PortalService service) =>
            await service.SubmitPayment(input, UserId(user)));
        customer.MapPost("/requests", (Change input, ClaimsPrincipal user, PortalService service) =>
            service.RequestChange(input, UserId(user)));
    }

    private static string UserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user has no identifier.");
}
