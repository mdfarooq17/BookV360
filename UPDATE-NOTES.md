# BookV360 updated source
## Run
Open the existing solution or run `dotnet build BookV360.API` then `dotnet run --project BookV360.API --urls http://localhost:5080`. Configure your rotated database password and admin credentials using Visual Studio Manage User Secrets on BookV360.API. No secrets are intentionally embedded. Open http://localhost:5080/ (browser portal), /portal/admin-login (admin).
## Changes
- PostgreSQL schema converted from SQL Server; added missing prices numeric array.
- Existing scoped endpoint registration retained.
- Responsive browser portal added in wwwroot, with route-based customer/admin screens, cookie login, event filtering, banner carousel, event editing, payment review, booking history and correction submission.
- Original stadium model and Razor/MAUI source retained. Browser portal uses HTML/CSS/JS over existing C# APIs rather than completing the Razor refactor.
- Approval sets ticket numbers and status. Existing booking transaction and unique active seat index retained.
## Verification and limitations
No .NET SDK or live database access in the editing environment. Build and runtime tests are required on Windows. Existing schema may differ; back up before startup. Existing package vulnerability warnings are unresolved. Cloudinary uploads, QR validation, admin correction approval, dedicated stadium management, currency conversion, password reset/email, complete Razor migration, mobile integration and production security review remain incomplete. No claim of production readiness. The admin bootstrap now refuses to promote an existing non-admin account automatically. Browser cookie mutations require matching Origin. Existing MAUI bearer flow was not tested. Manual payment proof is still stored in database; separate payments endpoint and booking proof workflow are not fully unified.
