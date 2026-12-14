
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using BookV360.Models;
using BookV360.Data;
using BookV360.Business;
using BookV360.API;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.Cookies;

// Application configuration
var b = WebApplication.CreateBuilder(args);

var cs = b.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(cs))
{
    throw new InvalidOperationException(
        "Configure database connection using user-secrets.");
}

// Database and Identity
b.Services.AddDbContext<AuthDb>(options =>
    options.UseNpgsql(cs));

b.Services.AddIdentityApiEndpoints<IdentityUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AuthDb>();

b.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "BookV360.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});

b.Services.AddAuthorization(options =>
    options.AddPolicy("Admin",
        policy => policy.RequireRole("Admin")));

b.Services.AddSingleton(NpgsqlDataSource.Create(cs));

// Blazor configuration
b.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

b.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(
        b.Configuration["AppUrl"]
        ?? "http://localhost:5080/")
});

// Load stadium seats
var seatsPath = Path.Combine(
    b.Environment.ContentRootPath,
    "Data",
    "seats.json");

var seats = JsonSerializer.Deserialize<Seat[]>(
    await File.ReadAllTextAsync(seatsPath),
    new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    }) ?? throw new InvalidOperationException(
        "Unable to load stadium seats.");

// Register application layers
b.Services.AddSingleton(seats);
b.Services.AddScoped<SqlRepository>();
b.Services.AddScoped<PortalService>();
b.Services.AddScoped<BookingService>();

var app = b.Build();

// Middleware
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if ((context.Request.Method is "POST" or "PUT" or "PATCH" or "DELETE") &&
        context.Request.Cookies.ContainsKey("BookV360.Auth"))
    {
        var origin = context.Request.Headers.Origin.ToString();
        var expected = $"{context.Request.Scheme}://{context.Request.Host}";
        if (!string.Equals(origin, expected, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = 403;
            return;
        }
    }
    await next();
});
app.UseAntiforgery();

// Authentication API
app.MapGroup("/auth")
    .MapIdentityApi<IdentityUser>();

// Initialize Identity database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AuthDb>();

    await db.Database.OpenConnectionAsync();

    try
    {
        await using var check =
            db.Database.GetDbConnection().CreateCommand();

        check.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.tables
            WHERE table_schema = 'public'
            AND table_name IN (
                'AspNetUsers',
                'AspNetRoles',
                'AspNetUserRoles',
                'AspNetUserClaims',
                'AspNetRoleClaims',
                'AspNetUserLogins',
                'AspNetUserTokens'
            )
            """;

        var tableCount = Convert.ToInt32(
            await check.ExecuteScalarAsync());

        if (tableCount == 0)
        {
            await db.GetService<IRelationalDatabaseCreator>()
                .CreateTablesAsync();

            app.Logger.LogInformation(
                "Identity tables created successfully.");
        }
        else if (tableCount == 7)
        {
            app.Logger.LogInformation(
                "Identity tables already exist.");
        }
        else
        {
            throw new InvalidOperationException(
                "Identity database schema is incomplete. " +
                "Check existing tables before continuing.");
        }
    }
    finally
    {
        await db.Database.CloseConnectionAsync();
    }

    // Initialize admin role
    var roles = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    if (!await roles.RoleExistsAsync("Admin"))
    {
        var roleResult = await roles.CreateAsync(
            new IdentityRole("Admin"));

        if (!roleResult.Succeeded)
        {
            throw new Exception(string.Join("; ",
                roleResult.Errors.Select(e => e.Description)));
        }
    }

    // Initialize admin account
    var users = scope.ServiceProvider
        .GetRequiredService<UserManager<IdentityUser>>();

    var email = b.Configuration["Admin:Email"];
    var pass = b.Configuration["Admin:Password"];

    if (!string.IsNullOrWhiteSpace(email) &&
        !string.IsNullOrWhiteSpace(pass))
    {
        var user = await users.FindByEmailAsync(email);

        var createdAdmin = user == null;
        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email
            };

            var result = await users.CreateAsync(user, pass);

            if (!result.Succeeded)
            {
                throw new Exception(string.Join("; ",
                    result.Errors.Select(e => e.Description)));
            }

            app.Logger.LogInformation(
                "Admin account created successfully.");
        }

        if (!await users.IsInRoleAsync(user, "Admin"))
        {
            if (!createdAdmin) throw new InvalidOperationException("Configured admin email belongs to a non-admin account. Assign the role through a trusted administrative process.");
            var result = await users.AddToRoleAsync(
                user, "Admin");

            if (!result.Succeeded)
            {
                throw new Exception(string.Join("; ",
                    result.Errors.Select(e => e.Description)));
            }
        }

        if (app.Environment.IsDevelopment() && b.Configuration.GetValue<bool>("Admin:ResetPassword"))
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var reset = await users.ResetPasswordAsync(user, token, pass);
            if (!reset.Succeeded) throw new InvalidOperationException(string.Join("; ", reset.Errors.Select(e => e.Description)));
            await users.SetLockoutEndDateAsync(user, null);
            await users.ResetAccessFailedCountAsync(user);
            app.Logger.LogInformation("Admin password reset successfully.");
        }
        app.Logger.LogInformation(
            "Admin account initialized successfully.");
    }
}

// Initialize booking database schema
var ds = app.Services.GetRequiredService<NpgsqlDataSource>();

var schemaPath = Path.Combine(
    app.Environment.ContentRootPath,
    "Data",
    "schema.sql");

await using (var cmd = ds.CreateCommand(
    await File.ReadAllTextAsync(schemaPath)))
{
    await cmd.ExecuteNonQueryAsync();
}

// Application endpoints
app.MapPortal();
app.MapAccountEndpoints();
app.MapPost("/auth/logout", async (SignInManager<IdentityUser> signIn) =>
{
    await signIn.SignOutAsync();
    return Results.Ok();
}).RequireAuthorization();
app.MapGet("/portal/{**path}", () => Results.File(
    Path.Combine(app.Environment.WebRootPath, "index.html"), "text/html"));


app.MapRazorComponents<BookV360.Server.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();
