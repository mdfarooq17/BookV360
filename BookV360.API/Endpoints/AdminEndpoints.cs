using System.Security.Claims;
using BookV360.Business;
using BookV360.Models;

namespace BookV360.API;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin").RequireAuthorization("Admin");
        admin.MapGet("/events", (PortalService service) => service.AdminEvents());
        admin.MapPost("/events", (EventInput input, PortalService service) => service.SaveEvent(input));
        admin.MapGet("/bookings", (PortalService service) => service.AdminBookings());
        admin.MapGet("/tickets/verify/{bookingNumber}", (string bookingNumber, PortalService service) => service.VerifyTicket(bookingNumber));
        admin.MapPost("/bookings/{id:guid}/{decision}",
            (Guid id, string decision, ClaimsPrincipal user, PortalService service) =>
                service.DecideBooking(id, decision, UserId(user)));
        admin.MapGet("/users", (PortalService service) => service.Users());
        admin.MapGet("/requests", (PortalService service) => service.Requests());
        admin.MapPost("/payment", (Change input, PortalService service) => service.SavePayment(input));
        admin.MapPost("/banners", (Banner input, PortalService service) => service.SaveBanner(input));
    }

    private static string UserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated administrator has no identifier.");
}
