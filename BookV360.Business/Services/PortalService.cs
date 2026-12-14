using BookV360.Models;
using BookV360.Data;
using Microsoft.AspNetCore.Http;
namespace BookV360.Business;
public class PortalService(SqlRepository repo,Seat[] seats){
 public Task<EventPage> Events(EventQuery query)=>repo.EventsAsync(query);
public async Task<IResult> Event(Guid id)=> (await repo.EventAsync(id)).FirstOrDefault() is {} e?Results.Ok(e):Results.NotFound();
public async Task<object> Occupied(Guid id)=>(await repo.OccupiedAsync(id)).Select(x=>x["seat_id"]);
public Seat[] Seats()=>seats;
public Task<List<Dictionary<string,object?>>> Banners()=>repo.BannersAsync();
public async Task<object> Payment()=> (await repo.PaymentAsync()).FirstOrDefault() ?? new Dictionary<string,object?> { ["value"] = "Contact the administrator for payment instructions." };
public Task<List<Dictionary<string,object?>>> MyRequests(string userId)=>repo.MyRequestsAsync(userId);
public Task<List<Dictionary<string,object?>>> MyBookings(string userId)=>repo.MyBookingsAsync(userId);
public async Task<IResult> RequestChange(Change x,string userId){if(string.IsNullOrWhiteSpace(x.Message)||x.Message.Length>2000)return Results.BadRequest();await repo.RequestChangeAsync(Guid.NewGuid(),userId,x.Message);return Results.Ok();}
 public async Task<IResult> SubmitPayment(PaymentSubmission x,string userId){if(x.BookingId==Guid.Empty||string.IsNullOrWhiteSpace(x.Method)||x.Method.Length>80||string.IsNullOrWhiteSpace(x.Reference)||x.Reference.Length>120||string.IsNullOrWhiteSpace(x.Proof)||x.Proof.Length>1400000||!(x.Proof.StartsWith("data:image/png;base64,")||x.Proof.StartsWith("data:image/jpeg;base64,")))return Results.BadRequest(new{error="Invalid payment submission."});await repo.SubmitPaymentAsync(Guid.NewGuid(),x.BookingId,x.Method.Trim(),x.Reference.Trim(),x.Proof,userId);return Results.Ok(new{status="Pending"});}
public Task<List<Dictionary<string,object?>>> AdminEvents()=>repo.AdminEventsAsync();
public async Task<IResult> SaveEvent(EventInput e){if(e.Prices.Length!=3||e.Prices.Any(x=>x<0)||e.Ends<=e.Starts||string.IsNullOrWhiteSpace(e.Title))return Results.BadRequest();var id=e.Id==Guid.Empty?Guid.NewGuid():e.Id;await repo.SaveEventAsync(id,e.Title,e.Venue,e.Sport,e.City,e.Country,e.Tournament,e.Image,e.Starts.ToUniversalTime(),e.Ends.ToUniversalTime(),e.Prices,e.Enabled);return Results.Ok(new{id});}
public Task<List<Dictionary<string,object?>>> AdminBookings()=>repo.AdminBookingsAsync();
 public async Task<IResult> VerifyTicket(string bookingNumber){var normalized=bookingNumber.Trim().ToUpperInvariant();if(!System.Text.RegularExpressions.Regex.IsMatch(normalized,"^[A-Z]{3}-[0-9]{3}$"))return Results.BadRequest(new{error="Enter a booking number in ABC-123 format."});var ticket=(await repo.VerifyTicketAsync(normalized)).FirstOrDefault();return ticket is null?Results.NotFound(new{error="Ticket not found."}):Results.Ok(ticket);}
public async Task<IResult> DecideBooking(Guid id,string decision,string userId){if(decision is not ("Approved" or "Rejected"))return Results.BadRequest();await repo.DecideBookingAsync(id,decision);await repo.DecideBookingAsyncAudit(userId,decision+" "+id);return Results.Ok();}
public Task<List<Dictionary<string,object?>>> Users()=>repo.UsersAsync();
public Task<List<Dictionary<string,object?>>> Requests()=>repo.RequestsAsync();
public async Task<IResult> SavePayment(Change x){await repo.SavePaymentAsync(x.Message);return Results.Ok();}
public async Task<IResult> SaveBanner(Banner x){await repo.SaveBannerAsync(Guid.NewGuid(),x.Image,x.Link);return Results.Ok();}
}