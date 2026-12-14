# BookV360
Based on the uploaded Visual Studio MAUI project. Original XAML, platform files and resources retained.
## Run
Install .NET 10 SDK, ASP.NET workload and MAUI workload for native builds.
Open BookV360.Web.slnx for web-only or BookV360.slnx for native and server.
From solution directory:
```powershell
dotnet user-secrets set --project BookV360.API "ConnectionStrings:DefaultConnection" "YOUR_CONNECTION_STRING"
dotnet user-secrets set --project BookV360.API "Admin:Email" "admin@bookv360.com"
dotnet user-secrets set --project BookV360.API "Admin:Password" "YOUR_STRONG_PASSWORD"
dotnet run --project BookV360.API --urls http://localhost:5080
```
Use a fresh test database. Rotate previously shared password. Startup initializes schema.
Open http://localhost:5080. Sign in as admin, create an event and payment instructions, then register a separate customer and book.
For MAUI keep server running, select original BookV360 project and Windows Machine or Android emulator. Android emulator uses 10.0.2.2. Physical devices need a reachable server address. Local HTTP is for development only; disable Android cleartext and use HTTPS for release.
The stadium is hosted by the server; native navigation to it may open an external browser depending on WebView behavior. This has not been device-tested.
## Limitations
Reuses previous simple server and shared UI, not exact V7 design. One stadium model, no QR verification, Cloudinary upload, SignalR or complete change approval editing. No live database changes or build tests performed.

## Layers
MAUI and Shared Razor UI -> API endpoints -> Business services -> Data repository -> PostgreSQL. Models contains shared request records. BookingService coordinates the transaction; SQL commands live in BookingRepository and SqlRepository. Identity uses EF Core; booking data uses Npgsql directly. Minimal API endpoints are retained rather than MVC controllers. Six projects including the shared UI library.

CI/CD automatic deployment test.

Automatic CI/CD deployment test.
