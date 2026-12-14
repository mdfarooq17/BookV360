using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using BookV360.Business;
using BookV360.Models;
namespace BookV360.API;
public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/account").RequireAuthorization();
        group.MapGet("/profile", async (ClaimsPrincipal principal, UserManager<IdentityUser> users) =>
        {
            var user = await users.GetUserAsync(principal);
            return user == null ? Results.Unauthorized() : Results.Ok(new { email = user.Email, phone = user.PhoneNumber, username = user.UserName });
        });
        group.MapPost("/profile", async (ProfileUpdate input, ClaimsPrincipal principal, UserManager<IdentityUser> users) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user == null) return Results.Unauthorized();
            var phone = input.Phone?.Trim() ?? "";
            if (phone.Length > 30 || phone.Any(c => !char.IsDigit(c) && !"+- ()".Contains(c))) return Results.BadRequest(new { error = "Enter a valid phone number." });
            var result = await users.SetPhoneNumberAsync(user, phone);
            return result.Succeeded ? Results.Ok() : Results.BadRequest(new { error = string.Join("; ", result.Errors.Select(e => e.Description)) });
        });
        group.MapPost("/password", async (PasswordUpdate input, ClaimsPrincipal principal, UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn) =>
        {
            var user = await users.GetUserAsync(principal);
            if (user == null) return Results.Unauthorized();
            if (string.IsNullOrEmpty(input.CurrentPassword) || string.IsNullOrEmpty(input.NewPassword) || input.NewPassword.Length > 128) return Results.BadRequest(new { error = "Enter valid passwords." });
            var result = await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
            if (!result.Succeeded) return Results.BadRequest(new { error = string.Join("; ", result.Errors.Select(e => e.Description)) });
            await signIn.RefreshSignInAsync(user);
            return Results.Ok();
        });
        group.MapGet("/requests", (ClaimsPrincipal principal, PortalService service) => service.MyRequests(principal.FindFirstValue(ClaimTypes.NameIdentifier)!));
    }
}
