namespace BookV360.Models;
using System.ComponentModel.DataAnnotations;

public record Seat(int Id,string Label,int Category);
public record Booking(Guid Event,int[] Seats,string Reference,string Proof,string CustomerName = "",string CustomerPhone = "",string CustomerEmail = "");
public record Change([property: Required, StringLength(2000)] string Message);
public record Banner([property: Required, Url] string Image,[property: Required, StringLength(500)] string Link);
public record EventInput(Guid Id,string Title,string Venue,string Sport,string City,string Country,string Tournament,string Image,DateTimeOffset Starts,DateTimeOffset Ends,decimal[] Prices,bool Enabled);
public record EventQuery(string? Search = null,string? Sport = null,string? Country = null,string? City = null,DateOnly? Date = null,int Page = 1,int PageSize = 10);
public record EventPage(IReadOnlyList<Dictionary<string,object?>> Items,int Page,int PageSize,int TotalPages,int TotalItems);
public record PaymentSubmission(Guid BookingId,string Method,string Reference,string Proof);

public record ProfileUpdate(string? Phone);
public record PasswordUpdate(string CurrentPassword,string NewPassword);
