using BookV360.Models;
using BookV360.Data;
using Npgsql;
using Microsoft.AspNetCore.Http;
using System.Security.Cryptography;
namespace BookV360.Business;
public class BookingService(SqlRepository repo, Seat[] seats){
public async Task<IResult> BookAsync(Booking input,string userId){
  if(input.Seats==null||input.Seats.Length<1||input.Seats.Length>8||input.Seats.Distinct().Count()!=input.Seats.Length||input.Seats.Any(i=>i<0||i>=seats.Length)||string.IsNullOrWhiteSpace(input.Reference)||input.Reference.Length>100||string.IsNullOrWhiteSpace(input.CustomerName)||input.CustomerName.Trim().Length>120||string.IsNullOrWhiteSpace(input.CustomerPhone)||input.CustomerPhone.Trim().Length>40||string.IsNullOrWhiteSpace(input.CustomerEmail)||input.CustomerEmail.Trim().Length>320||!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(input.CustomerEmail)||string.IsNullOrEmpty(input.Proof)||input.Proof.Length>1400000||!(input.Proof.StartsWith("data:image/png;base64,")||input.Proof.StartsWith("data:image/jpeg;base64,")))return Results.BadRequest("Enter a valid name, phone, email, seats, and payment proof.");
 await using var conn=await repo.OpenConnectionAsync();await using var tx=await conn.BeginTransactionAsync();

 try{await using var lockCmd=BookingRepository.LockEvent(conn,tx,input.Event);var result=await lockCmd.ExecuteScalarAsync();if(result is not decimal[] prices)return Results.BadRequest("Event unavailable.");
 await using var count=BookingRepository.CountTickets(conn,tx,input.Event,userId);if((long)(await count.ExecuteScalarAsync())!+input.Seats.Length>8)return Results.Conflict("Eight ticket limit.");
  var id=Guid.NewGuid();var total=input.Seats.Sum(i=>prices[seats[i].Category]);var bookingNumber=CreateBookingNumber();await using var insert=BookingRepository.InsertBooking(conn,tx,id,input.Event,userId,input.Reference.Trim(),input.Proof,total,bookingNumber,input.CustomerName.Trim(),input.CustomerPhone.Trim(),input.CustomerEmail.Trim());await insert.ExecuteNonQueryAsync();foreach(var i in input.Seats){await using var ticket=BookingRepository.InsertTicket(conn,tx,id,input.Event,i,seats[i].Label,prices[seats[i].Category]);await ticket.ExecuteNonQueryAsync();}await tx.CommitAsync();return Results.Ok(new{id,total,status="Pending",bookingNumber});}catch(PostgresException ex) when(ex.SqlState=="23505"){return Results.Conflict("A seat is already reserved or the booking number was duplicated. Please try again.");}
}
 private static string CreateBookingNumber(){const string letters="ABCDEFGHIJKLMNOPQRSTUVWXYZ";const string digits="0123456789";var value=new string(Enumerable.Range(0,3).Select(_=>letters[RandomNumberGenerator.GetInt32(letters.Length)]).Concat(Enumerable.Range(0,3).Select(_=>digits[RandomNumberGenerator.GetInt32(digits.Length)])).ToArray());return value[..3]+"-"+value[3..];}
}
