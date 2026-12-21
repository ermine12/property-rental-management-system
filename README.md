# Dwelio – Property Rental Management System

A university software engineering project. Full-stack property rental management system with an ASP.NET Core Web API backend and a React frontend.

---

## Technology Stack

| Layer           | Technology                             |
| --------------- | -------------------------------------- |
| Backend         | ASP.NET Core 8 Web API (C#)            |
| ORM             | Entity Framework Core 8                |
| Database        | Microsoft SQL Server (LocalDB for dev) |
| Auth            | JWT Bearer (HS256)                     |
| Passwords       | `PasswordHasher<User>`                 |
| API Docs        | Swagger / OpenAPI (Swashbuckle)        |
| Frontend        | React (Vite)                           |
| Version Control | Git / GitHub                           |

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server or SQL Server LocalDB (`(localdb)\mssqllocaldb` is the default for development)
- Node.js (for the React frontend)
- EF Core CLI tools: `dotnet tool install --global dotnet-ef`

---

## Backend Folder Structure

```
Backend/
├── Controllers/          HTTP layer – routes, auth attributes, status codes
│   ├── AuthController.cs
│   ├── MeController.cs
│   ├── UsersController.cs
│   ├── UnitTypesController.cs
│   └── ReportsController.cs
├── Services/             Business logic
│   ├── Interfaces/       Service contracts (IAuthService, IUserService, etc.)
│   ├── AuthService.cs
│   ├── UserService.cs
│   ├── UnitTypeService.cs
│   ├── ReportService.cs
│   └── CurrentUserService.cs
├── DTOs/                 Request and response models
│   ├── Auth/
│   ├── Users/
│   ├── UnitTypes/
│   └── Reports/
├── Entities/             EF Core entity classes (all 9 tables)
├── Data/
│   ├── AppDbContext.cs   Single shared DbContext
│   ├── Configurations/   Fluent API entity configurations
│   ├── Migrations/       EF Core migrations
│   └── Seed/             Development seed data
├── Exceptions/           Custom exceptions + global handler
├── Helpers/              PagedResult, PaginationHelper
├── Constants/            Roles constants
├── appsettings.json
├── appsettings.Development.json
└── Program.cs
```

---

## SQL Server Setup

The default connection string uses SQL Server LocalDB, which ships with Visual Studio:

```
Server=(localdb)\mssqllocaldb;Database=DwelioDb;Trusted_Connection=True;
```

To use a different SQL Server instance, update `ConnectionStrings:DefaultConnection` in `appsettings.Development.json` or via User Secrets.

---

## Database Connection Configuration

Connection string is in `appsettings.Development.json`.  
**Do not commit real credentials.** Use User Secrets for production secrets:

```bash
cd Backend
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "your-connection-string"
dotnet user-secrets set "JwtSettings:SecretKey" "your-32+-char-secret"
```

---

## User Secrets / Environment Variables

Required configuration keys:

| Key                                   | Description                                                         |
| ------------------------------------- | ------------------------------------------------------------------- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection string                                        |
| `JwtSettings:SecretKey`               | JWT signing secret (minimum 32 chars)                               |
| `JwtSettings:Issuer`                  | JWT issuer (default: `DwelioAPI`)                                   |
| `JwtSettings:Audience`                | JWT audience (default: `DwelioClient`)                              |
| `JwtSettings:ExpiresInMinutes`        | Token lifetime (default: `60`)                                      |
| `CorsSettings:AllowedOrigins`         | Allowed React origins (default: `localhost:5173`, `localhost:3000`) |

The `SecretKey` in `appsettings.Development.json` is a **development-only placeholder**. Replace it before any deployment.

---

## EF Core Migration Commands

```bash
cd Backend

# Create a new migration
dotnet ef migrations add MigrationName --output-dir Data/Migrations

# Apply pending migrations
dotnet ef database update

# Roll back one migration
dotnet ef migrations remove

# Drop the database (development only)
dotnet ef database drop
```

---

## How to Run the Backend

```bash
cd Backend
dotnet run
```

On first startup in Development mode, the application will:

1. Apply any pending EF Core migrations automatically.
2. Run `DbSeeder` to populate seed data (skips if data already exists).

The API will be available at: `http://localhost:5202` (port may vary; check terminal output).

---

## Swagger URL

```
http://localhost:5202/swagger
```

To test protected endpoints in Swagger:

1. Use `POST /api/v1/auth/login` to get an `accessToken`.
2. Click the **Authorize** button (top right).
3. Enter: `Bearer <your_token>`
4. All subsequent requests will include the token.

---

## Development Login Credentials

> ⚠️ **Development use only. Never use these credentials in production.**

| Role             | Email              | Password    |
| ---------------- | ------------------ | ----------- |
| Administrator    | admin@dwelio.com   | Admin@1234  |
| Property Owner 1 | owner1@dwelio.com  | Owner@1234  |
| Property Owner 2 | owner2@dwelio.com  | Owner@1234  |
| Tenant 1         | tenant1@dwelio.com | Tenant@1234 |
| Tenant 2         | tenant2@dwelio.com | Tenant@1234 |

---

## API Endpoint List (Member 1 – 12 Endpoints)

### Authentication & Profile

| Method | Route                 | Access        | Description                       |
| ------ | --------------------- | ------------- | --------------------------------- |
| POST   | /api/v1/auth/register | Public        | Register Tenant or Property Owner |
| POST   | /api/v1/auth/login    | Public        | Login and receive JWT             |
| POST   | /api/v1/auth/logout   | Authenticated | Client-side token logout          |
| GET    | /api/v1/me            | Authenticated | Get own profile                   |
| PUT    | /api/v1/me/password   | Authenticated | Change own password               |

### User Administration

| Method | Route                     | Access        | Description              |
| ------ | ------------------------- | ------------- | ------------------------ |
| GET    | /api/v1/users             | Administrator | List/search users        |
| PATCH  | /api/v1/users/{id}/status | Administrator | Activate/deactivate user |

### Unit Types

| Method | Route                   | Access        | Description         |
| ------ | ----------------------- | ------------- | ------------------- |
| GET    | /api/v1/unit-types      | Public        | List all unit types |
| POST   | /api/v1/unit-types      | Administrator | Create unit type    |
| PUT    | /api/v1/unit-types/{id} | Administrator | Update unit type    |
| DELETE | /api/v1/unit-types/{id} | Administrator | Delete unit type    |

### Reports

| Method | Route                          | Access        | Description       |
| ------ | ------------------------------ | ------------- | ----------------- |
| GET    | /api/v1/reports/system-summary | Administrator | Dashboard summary |

---

## Base API Path

All endpoints are prefixed with `/api/v1`.

---

## Authentication

The API uses stateless JWT Bearer authentication.

- Include the token in every protected request:  
  `Authorization: Bearer <access_token>`
- Tokens expire after 60 minutes.
- Deactivated accounts are blocked even with a valid unexpired token.
- On logout, the client must delete the token from local storage. The server has no session to invalidate.

---

## Git

Commit often. Suggested message format:

```
feat: add JWT authentication
fix: prevent admin self-deactivation
chore: add seed data for all entities
```
