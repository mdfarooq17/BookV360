namespace BookV360.API;
public static class PortalEndpoints {
public static void MapPortal(this WebApplication app){
app.MapEventEndpoints();
app.MapBookingEndpoints();
app.MapAdminEndpoints();
}}