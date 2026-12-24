# User Management Web App

An ASP.NET Core 11.0 User Management application with SQL Server, Entity Framework Core, custom active-user security middleware, and Docker support for containerized deployment.

## Features

- User registration and authentication with email verification
- Role/status administration controls (block, unblock, delete)
- Database-level unique email indexing via Entity Framework Core migrations
- Custom `ActiveUserMiddleware` to enforce active-user security checks
- Multi-stage Docker build targeting `.NET 11.0`

## Tech Stack

- **Backend:** ASP.NET Core 11.0
- **Database:** SQL Server (`UserManagementDb`) with Entity Framework Core
- **Containerization:** Docker (`.NET 11.0` SDK & ASP.NET Core runtime)

## Project Structure

```text
UserManagement/
├── Controllers/
├── Data/
├── Middleware/
├── Migrations/
├── Models/
├── Properties/
├── wwwroot/
├── .dockerignore
├── .gitignore
├── Dockerfile
├── Program.cs
├── UserManagement.csproj
├── appsettings.json
├── appsettings.Development.json
└── README.md
