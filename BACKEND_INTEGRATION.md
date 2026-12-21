# Dwelio Backend Integration Guide

**For Members 2 and 3 – How to extend the shared backend foundation.**

---

## Overview

Member 1 has built the complete shared backend foundation. You should not create a new project, a new DbContext, or new entity classes. Everything you need already exists. Your job is to add your controllers and services on top of the foundation.

---

## 1. What Already Exists

### All 9 Database Entities (Entities/)

| Entity               | Owner        |
| -------------------- | ------------ |
| `User`               | Member 1     |
| `UnitType`           | Member 1     |
| `Property`           | **Member 2** |
| `RentalUnit`         | **Member 2** |
| `RentalApplication`  | **Member 2** |
| `Lease`              | **Member 3** |
| `Invoice`            | **Member 3** |
| `Payment`            | **Member 3** |
| `MaintenanceRequest` | **Member 3** |

### AppDbContext (Data/AppDbContext.cs)

The single shared DbContext. Use it directly in your services. **Do not create another DbContext.**

```csharp
public DbSet<Property>           Properties          => Set<Property>();
public DbSet<RentalUnit>         RentalUnits         => Set<RentalUnit>();
public DbSet<RentalApplication>  RentalApplications  => Set<RentalApplication>();
public DbSet<Lease>              Leases              => Set<Lease>();
public DbSet<Invoice>            Invoices            => Set<Invoice>();
public DbSet<Payment>            Payments            => Set<Payment>();
public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
```

### Role Constants (Constants/Roles.cs)

```csharp
Roles.Admin  = "Administrator"
Roles.Owner  = "Property Owner"
Roles.Tenant = "Tenant"
```

Always use these constants. Never inline role strings.

---

## 2. How to Add Your Service

### Step 1 – Create your interface in `Services/Interfaces/`

```csharp
// Services/Interfaces/IPropertyService.cs
namespace Dwelio.API.Services.Interfaces;

public interface IPropertyService
{
    Task<PagedResult<PropertyDto>> GetPropertiesAsync(int ownerId, int page, int pageSize, CancellationToken ct = default);
    // ... other methods
}
```

### Step 2 – Implement in `Services/`

```csharp
// Services/PropertyService.cs
namespace Dwelio.API.Services;

public class PropertyService : IPropertyService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public PropertyService(AppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<PropertyDto>> GetPropertiesAsync(...)
    {
        // Use _db.Properties, _db.RentalUnits, etc.
        // Use _currentUser.UserId and _currentUser.Role for identity checks
    }
}
```

### Step 3 – Register in `Program.cs`

Add your service registration **after the existing ones** in `Program.cs`:

```csharp
// Member 2 services
builder.Services.AddScoped<IPropertyService, PropertyService>();
builder.Services.AddScoped<IRentalUnitService, RentalUnitService>();
builder.Services.AddScoped<IRentalApplicationService, RentalApplicationService>();

// Member 3 services
builder.Services.AddScoped<ILeaseService, LeaseService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IMaintenanceRequestService, MaintenanceRequestService>();
```

### Step 4 – Create your controller in `Controllers/`

```csharp
// Controllers/PropertiesController.cs
[ApiController]
[Route("api/v1/properties")]
[Authorize]
public class PropertiesController : ControllerBase
{
    private readonly IPropertyService    _propertyService;
    private readonly ICurrentUserService _currentUser;

    public PropertiesController(IPropertyService propertyService, ICurrentUserService currentUser)
    {
        _propertyService = propertyService;
        _currentUser     = currentUser;
    }

    [HttpGet]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> GetMyProperties(CancellationToken ct)
    {
        var result = await _propertyService.GetPropertiesAsync(_currentUser.UserId, ...);
        return Ok(result);
    }
}
```

---

## 3. Getting the Authenticated User's Identity

**Always** use `ICurrentUserService` to get the current user's ID and role.  
**Never** accept `userId` or `role` from the request body for access control.

```csharp
// Inject via constructor
private readonly ICurrentUserService _currentUser;

// Use in service or controller
int    myUserId = _currentUser.UserId;
string myRole   = _currentUser.Role;
```

---

## 4. Pagination

Use the shared `PagedResult<T>` and `PaginationHelper.ToPagedResultAsync()` extension:

```csharp
using Dwelio.API.Helpers;

var result = await _db.RentalUnits
    .Where(u => u.PropertyId == propertyId)
    .Select(u => new RentalUnitDto { ... })
    .ToPagedResultAsync(page, pageSize, ct);

return Ok(result);  // Returns { items, page, pageSize, totalCount, totalPages }
```

---

## 5. Throwing Errors

Use the shared custom exceptions. The global handler maps them automatically.

```csharp
using Dwelio.API.Exceptions;

throw new NotFoundException("Property", id);    // → 404
throw new ForbiddenException("Not your property"); // → 403
throw new ConflictException("Unit is occupied");   // → 409
throw new BadHttpRequestException("Invalid input"); // → 400
```

---

## 6. Role-Based Authorization

```csharp
[Authorize(Roles = Roles.Owner)]   // Property Owner only
[Authorize(Roles = Roles.Tenant)]  // Tenant only
[Authorize(Roles = Roles.Admin)]   // Administrator only
[Authorize]                        // Any authenticated user
[AllowAnonymous]                   // Public
```

For multi-role (e.g. Owner or Admin):

```csharp
[Authorize(Roles = $"{Roles.Owner},{Roles.Admin}")]
```

---

## 7. Database Migrations

> ⚠️ **Coordinate with the team before creating migrations.**

The initial migration (`InitialSchema`) establishes all 9 tables and must not be regenerated.

If you add new columns, indexes, or constraints to your entities, create a **new** migration:

```bash
cd Backend
dotnet ef migrations add YourMigrationName --output-dir Data/Migrations
dotnet ef database update
```

**Rules:**

- One migration at a time. Merge conflicts in migrations are hard to resolve.
- Discuss schema changes in the team before generating.
- Do not modify the existing `InitialSchema` migration.
- Do not delete existing entity properties used by other members.

---

## 8. DTOs

Create your DTOs in the matching subfolder under `DTOs/`:

```
DTOs/
├── Properties/      ← Member 2
├── RentalUnits/     ← Member 2
├── Applications/    ← Member 2
├── Leases/          ← Member 3
├── Invoices/        ← Member 3
├── Payments/        ← Member 3
└── Maintenance/     ← Member 3
```

---

## 9. Seed Data

The seed data in `Data/Seed/DbSeeder.cs` already provides:

- 1 Administrator, 2 Property Owners, 2 Tenants (+ the test user registered during testing)
- 5 Unit Types (Apartment, House, Shop, Studio, Office)
- 3 Properties
- 7 Rental Units (2 occupied, 5 vacant)
- 3 Rental Applications (2 Leased, 1 Pending)
- 2 Active Leases
- 5 Invoices
- 2 Payments
- 3 Maintenance Requests

You can extend `DbSeeder.cs` with additional data for your module, following the same pattern.

---

## 10. Quick Reference – Key Namespaces

```csharp
using Dwelio.API.Data;              // AppDbContext
using Dwelio.API.Entities;          // All 9 entity classes
using Dwelio.API.Constants;         // Roles.Admin, Roles.Owner, Roles.Tenant
using Dwelio.API.Exceptions;        // NotFoundException, ForbiddenException, ConflictException
using Dwelio.API.Helpers;           // PagedResult<T>, PaginationHelper
using Dwelio.API.Services.Interfaces; // ICurrentUserService
```

---

## 11. API Conventions

- Base path: `/api/v1`
- Routes: lowercase plural kebab-case (`/api/v1/rental-units`, `/api/v1/maintenance-requests`)
- JSON fields: camelCase
- Dates: `yyyy-MM-dd` (use `DateOnly`)
- Timestamps: UTC ISO 8601 (`DateTime.UtcNow`)
- Monetary amounts: `decimal` in ETB (`DECIMAL(12,2)` column type)
- Pagination: always use `PagedResult<T>` for collection endpoints
- Error responses: RFC 7807 Problem Details (handled automatically by global exception handler)

---

## 12. Running the Backend

```bash
cd Backend
dotnet run
```

Swagger UI: `http://localhost:5202/swagger`

The port may vary; check the terminal output for `Now listening on:`.
