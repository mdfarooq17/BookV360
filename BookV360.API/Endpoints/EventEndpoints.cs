using BookV360.Business;
using BookV360.Models;

namespace BookV360.API;

public static class EventEndpoints
{
    public static void MapEventEndpoints(this WebApplication app)
    {
        app.MapGet("/api/events", ([AsParameters] EventQuery query, PortalService service) => service.Events(query));
        app.MapGet("/api/events/{id:guid}", (Guid id, PortalService service) => service.Event(id));
        app.MapGet("/api/events/{id:guid}/occupied", (Guid id, PortalService service) => service.Occupied(id));
        app.MapGet("/api/event-filters", (BookV360.Data.SqlRepository repo) => repo.Query("SELECT DISTINCT sport,country,city FROM events WHERE enabled AND ends>now() ORDER BY sport,country,city"));
        app.MapGet("/api/seats", (PortalService service) => service.Seats());
        app.MapGet("/api/banners", (PortalService service) => service.Banners());
        app.MapGet("/api/payment", (PortalService service) => service.Payment());
    }
}
