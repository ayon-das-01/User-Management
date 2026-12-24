User Management App

A full-stack User Management web application built with ASP.NET Core (.NET 11.0), Entity Framework Core, SQL Server, and a Bootstrap 5 / vanilla JavaScript frontend. It implements cookie-based authentication, account lifecycle states, database-enforced email uniqueness, and a toolbar-driven administration table without per-row action buttons.

Key Features

Database-Enforced Uniqueness: Models users with Guid primary keys, UserStatus (Unverified, Active, Blocked), RegisteredAt, LastLoginAt, and VerificationToken, backed by EF Core migrations and a unique SQL index (UX_Users_Email) on Email.

Authentication & Request Guards: Uses ASP.NET Core cookie authentication with 401 Unauthorized responses on /api routes and ActiveUserMiddleware to verify on every request (except login/registration/verification) that the user still exists and is not blocked.

Toolbar-Driven Admin Table: Displays selectable records with a label-free select-all checkbox, Bootstrap tooltips, banner status messages (no browser alerts), and toolbar actions (Block, Unblock, Delete, and Delete unverified).

Registration & Email Verification: Supports immediate registration feedback, asynchronous email verification that transitions Unverified accounts to Active while keeping Blocked accounts blocked, hard deletion so deleted emails can re-register, and self-blocking/self-deletion.

Accurate Timestamps: Stores UTC login timestamps (DateTime.UtcNow) on the backend and formats them in the user's local timezone on the frontend.

Project Structure

UserManagement/
├── Controllers/
├── Data/                   # AppDbContext and database configuration
├── Middleware/             # ActiveUserMiddleware
├── Migrations/             # EF Core migrations (including UX_Users_Email)
├── Models/                 # User entity and UserStatus enum
├── Properties/
├── wwwroot/                # Bootstrap 5 UI and app.js
├── .dockerignore
├── .gitignore
├── appsettings.json
├── appsettings.Development.json
├── Dockerfile              # Multi-stage .NET 11.0 build & runtime image
├── Program.cs
├── README.md
└── UserManagement.csproj

Getting Started (Local Development)

Prerequisites

.NET 11.0 SDK

SQL Server / SQL Server Express (e.g., localhost\SQLEXPRESS)

dotnet-ef tool (dotnet tool install --global dotnet-ef)

Setup & Run

Configure the connection string in appsettings.Development.json (or appsettings.json):

"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=UserManagementDb;Trusted_Connection=True;TrustServerCertificate=True;"
}

Apply database migrations (creates UserManagementDb, dbo.Users, and the UX_Users_Email unique index):

dotnet ef database update

Run the application:

dotnet run

Docker Deployment

The repository includes a multi-stage Dockerfile targeting .NET 11.0 (mcr.microsoft.com/dotnet/sdk:11.0 and mcr.microsoft.com/dotnet/aspnet:11.0).

Build & Run Locally with Docker

docker build -t user-management .
docker run -p 8080:8080 `
  -e ConnectionStrings__DefaultConnection="<your-remote-sql-connection-string>" `
  user-management

Hosting Notes

Connection string: Because localhost\SQLEXPRESS is inaccessible inside a container, provide a remotely reachable SQL Server connection string via the ConnectionStrings__DefaultConnection environment variable.

Port: The container listens on http://+:8080 (ASPNETCORE_URLS). Override it if your host injects a custom PORT.

Docker context: If Dockerfile is inside the UserManagement/ subfolder, set your host's root directory / build context to UserManagement.

Secrets: Keep SMTP credentials and production connection strings in host environment variables rather than committing them to appsettings.json.
