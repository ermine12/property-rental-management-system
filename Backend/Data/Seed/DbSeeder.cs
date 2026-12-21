using Dwelio.API.Constants;
using Dwelio.API.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Data.Seed;

/// <summary>
/// Seeds development data into an empty database.
/// Only runs if the target tables are empty to avoid duplicate inserts on restart.
/// Passwords are hashed – never stored in plain text.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        // ── 1. USERS ──────────────────────────────────────────────────
        if (!await db.Users.AnyAsync())
        {
            var hasher = new PasswordHasher<User>();

            var admin = new User
            {
                FullName    = "System Admin",
                Email       = "admin@dwelio.com",
                PhoneNumber = "+251911000001",
                Role        = Roles.Admin,
                IsActive    = true,
                CreatedAt   = DateTime.UtcNow
            };
            admin.PasswordHash = hasher.HashPassword(admin, "Admin@1234");

            var owner1 = new User
            {
                FullName    = "Kebede Alemu",
                Email       = "owner1@dwelio.com",
                PhoneNumber = "+251911000002",
                Role        = Roles.Owner,
                IsActive    = true,
                CreatedAt   = DateTime.UtcNow
            };
            owner1.PasswordHash = hasher.HashPassword(owner1, "Owner@1234");

            var owner2 = new User
            {
                FullName    = "Tigist Haile",
                Email       = "owner2@dwelio.com",
                PhoneNumber = "+251911000003",
                Role        = Roles.Owner,
                IsActive    = true,
                CreatedAt   = DateTime.UtcNow
            };
            owner2.PasswordHash = hasher.HashPassword(owner2, "Owner@1234");

            var tenant1 = new User
            {
                FullName    = "Abebe Girma",
                Email       = "tenant1@dwelio.com",
                PhoneNumber = "+251911000004",
                Role        = Roles.Tenant,
                IsActive    = true,
                CreatedAt   = DateTime.UtcNow
            };
            tenant1.PasswordHash = hasher.HashPassword(tenant1, "Tenant@1234");

            var tenant2 = new User
            {
                FullName    = "Hana Bekele",
                Email       = "tenant2@dwelio.com",
                PhoneNumber = "+251911000005",
                Role        = Roles.Tenant,
                IsActive    = true,
                CreatedAt   = DateTime.UtcNow
            };
            tenant2.PasswordHash = hasher.HashPassword(tenant2, "Tenant@1234");

            db.Users.AddRange(admin, owner1, owner2, tenant1, tenant2);
            await db.SaveChangesAsync();
        }

        // ── 2. UNIT TYPES ─────────────────────────────────────────────
        if (!await db.UnitTypes.AnyAsync())
        {
            db.UnitTypes.AddRange(
                new UnitType { TypeName = "Apartment", Description = "Residential apartment unit",  CreatedAt = DateTime.UtcNow },
                new UnitType { TypeName = "House",       Description = "Standalone residential house", CreatedAt = DateTime.UtcNow },
                new UnitType { TypeName = "Shop",        Description = "Commercial shop / retail space", CreatedAt = DateTime.UtcNow },
                new UnitType { TypeName = "Studio",      Description = "Open-plan studio apartment",   CreatedAt = DateTime.UtcNow },
                new UnitType { TypeName = "Office",      Description = "Office space for businesses",  CreatedAt = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();
        }

        // ── 3. PROPERTIES ─────────────────────────────────────────────
        if (!await db.Properties.AnyAsync())
        {
            var owner1 = await db.Users.FirstAsync(u => u.Email == "owner1@dwelio.com");
            var owner2 = await db.Users.FirstAsync(u => u.Email == "owner2@dwelio.com");

            var prop1 = new Property
            {
                OwnerId      = owner1.UserId,
                PropertyName = "Alemu Apartments",
                City         = "Addis Ababa",
                SubCity      = "Bole",
                Address      = "Bole Road, Building 42",
                IsActive     = true,
                CreatedAt    = DateTime.UtcNow
            };

            var prop2 = new Property
            {
                OwnerId      = owner1.UserId,
                PropertyName = "Bole Heights",
                City         = "Addis Ababa",
                SubCity      = "Bole",
                Address      = "Bole Atlas, Near Edna Mall",
                IsActive     = true,
                CreatedAt    = DateTime.UtcNow
            };

            var prop3 = new Property
            {
                OwnerId      = owner2.UserId,
                PropertyName = "Haile Business Center",
                City         = "Addis Ababa",
                SubCity      = "Kirkos",
                Address      = "Kirkos District, Commerce Street 7",
                IsActive     = true,
                CreatedAt    = DateTime.UtcNow
            };

            db.Properties.AddRange(prop1, prop2, prop3);
            await db.SaveChangesAsync();
        }

        // ── 4. RENTAL UNITS ───────────────────────────────────────────
        if (!await db.RentalUnits.AnyAsync())
        {
            var prop1 = await db.Properties.FirstAsync(p => p.PropertyName == "Alemu Apartments");
            var prop2 = await db.Properties.FirstAsync(p => p.PropertyName == "Bole Heights");
            var prop3 = await db.Properties.FirstAsync(p => p.PropertyName == "Haile Business Center");

            var aptType    = await db.UnitTypes.FirstAsync(t => t.TypeName == "Apartment");
            var shopType   = await db.UnitTypes.FirstAsync(t => t.TypeName == "Shop");
            var officeType = await db.UnitTypes.FirstAsync(t => t.TypeName == "Office");

            db.RentalUnits.AddRange(
                new RentalUnit { PropertyId = prop1.PropertyId, UnitTypeId = aptType.UnitTypeId, UnitNumber = "A-101", Bedrooms = 2, MonthlyRent = 8000m,  Status = "Occupied", CreatedAt = DateTime.UtcNow },
                new RentalUnit { PropertyId = prop1.PropertyId, UnitTypeId = aptType.UnitTypeId, UnitNumber = "A-102", Bedrooms = 2, MonthlyRent = 8000m,  Status = "Vacant",   CreatedAt = DateTime.UtcNow },
                new RentalUnit { PropertyId = prop1.PropertyId, UnitTypeId = aptType.UnitTypeId, UnitNumber = "A-201", Bedrooms = 3, MonthlyRent = 12000m, Status = "Vacant",   CreatedAt = DateTime.UtcNow },
                new RentalUnit { PropertyId = prop2.PropertyId, UnitTypeId = aptType.UnitTypeId, UnitNumber = "B-101", Bedrooms = 1, MonthlyRent = 6000m,  Status = "Occupied", CreatedAt = DateTime.UtcNow },
                new RentalUnit { PropertyId = prop2.PropertyId, UnitTypeId = aptType.UnitTypeId, UnitNumber = "B-102", Bedrooms = 1, MonthlyRent = 6000m,  Status = "Vacant",   CreatedAt = DateTime.UtcNow },
                new RentalUnit { PropertyId = prop3.PropertyId, UnitTypeId = shopType.UnitTypeId, UnitNumber = "S-01", Bedrooms = 0, MonthlyRent = 15000m, Status = "Vacant",   CreatedAt = DateTime.UtcNow },
                new RentalUnit { PropertyId = prop3.PropertyId, UnitTypeId = officeType.UnitTypeId, UnitNumber = "O-01", Bedrooms = 0, MonthlyRent = 20000m, Status = "Vacant", CreatedAt = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();
        }

        // ── 5. RENTAL APPLICATIONS ────────────────────────────────────
        if (!await db.RentalApplications.AnyAsync())
        {
            var tenant1 = await db.Users.FirstAsync(u => u.Email == "tenant1@dwelio.com");
            var tenant2 = await db.Users.FirstAsync(u => u.Email == "tenant2@dwelio.com");

            // Unit A-101 is Occupied → there should be an Approved/Leased application for it
            var unitA101 = await db.RentalUnits.FirstAsync(u => u.UnitNumber == "A-101");
            var unitB101 = await db.RentalUnits.FirstAsync(u => u.UnitNumber == "B-101");
            var unitA102 = await db.RentalUnits.FirstAsync(u => u.UnitNumber == "A-102");

            var app1 = new RentalApplication
            {
                UnitId           = unitA101.UnitId,
                TenantId         = tenant1.UserId,
                DesiredMoveInDate = new DateOnly(2026, 1, 1),
                ApplicantNote    = "Looking for a 2-bedroom apartment.",
                Status           = "Leased",
                SubmittedAt      = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                ReviewedAt       = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
            };

            var app2 = new RentalApplication
            {
                UnitId           = unitB101.UnitId,
                TenantId         = tenant2.UserId,
                DesiredMoveInDate = new DateOnly(2026, 3, 1),
                ApplicantNote    = "Requesting 1-bedroom unit.",
                Status           = "Leased",
                SubmittedAt      = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                ReviewedAt       = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc)
            };

            var app3 = new RentalApplication
            {
                UnitId           = unitA102.UnitId,
                TenantId         = tenant2.UserId,
                DesiredMoveInDate = new DateOnly(2027, 1, 1),
                ApplicantNote    = "Interested in A-102.",
                Status           = "Pending",
                SubmittedAt      = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc)
            };

            db.RentalApplications.AddRange(app1, app2, app3);
            await db.SaveChangesAsync();
        }

        // ── 6. LEASES ─────────────────────────────────────────────────
        if (!await db.Leases.AnyAsync())
        {
            var tenant1 = await db.Users.FirstAsync(u => u.Email == "tenant1@dwelio.com");
            var tenant2 = await db.Users.FirstAsync(u => u.Email == "tenant2@dwelio.com");

            var unitA101 = await db.RentalUnits.FirstAsync(u => u.UnitNumber == "A-101");
            var unitB101 = await db.RentalUnits.FirstAsync(u => u.UnitNumber == "B-101");

            var app1 = await db.RentalApplications.FirstAsync(a =>
                a.UnitId == unitA101.UnitId && a.TenantId == tenant1.UserId);
            var app2 = await db.RentalApplications.FirstAsync(a =>
                a.UnitId == unitB101.UnitId && a.TenantId == tenant2.UserId);

            var lease1 = new Lease
            {
                ApplicationId   = app1.ApplicationId,
                UnitId          = unitA101.UnitId,
                TenantId        = tenant1.UserId,
                StartDate       = new DateOnly(2026, 1, 15),
                EndDate         = new DateOnly(2027, 1, 14),
                MonthlyRent     = 8000m,
                SecurityDeposit = 16000m,
                RentDueDay      = 15,
                Status          = "Active",
                CreatedAt       = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc)
            };

            var lease2 = new Lease
            {
                ApplicationId   = app2.ApplicationId,
                UnitId          = unitB101.UnitId,
                TenantId        = tenant2.UserId,
                StartDate       = new DateOnly(2026, 3, 1),
                EndDate         = new DateOnly(2027, 2, 28),
                MonthlyRent     = 6000m,
                SecurityDeposit = 12000m,
                RentDueDay      = 1,
                Status          = "Active",
                CreatedAt       = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            db.Leases.AddRange(lease1, lease2);
            await db.SaveChangesAsync();
        }

        // ── 7. INVOICES ───────────────────────────────────────────────
        if (!await db.Invoices.AnyAsync())
        {
            var lease1 = await db.Leases.Include(l => l.RentalUnit)
                .FirstAsync(l => l.RentalUnit.UnitNumber == "A-101");
            var lease2 = await db.Leases.Include(l => l.RentalUnit)
                .FirstAsync(l => l.RentalUnit.UnitNumber == "B-101");

            db.Invoices.AddRange(
                new Invoice { LeaseId = lease1.LeaseId, BillingYear = 2026, BillingMonth = 2,  AmountDue = 8000m, DueDate = new DateOnly(2026, 2, 15),  Status = "Paid",          CreatedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Invoice { LeaseId = lease1.LeaseId, BillingYear = 2026, BillingMonth = 3,  AmountDue = 8000m, DueDate = new DateOnly(2026, 3, 15),  Status = "Paid",          CreatedAt = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Invoice { LeaseId = lease1.LeaseId, BillingYear = 2026, BillingMonth = 12, AmountDue = 8000m, DueDate = new DateOnly(2026, 12, 15), Status = "Unpaid",        CreatedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Invoice { LeaseId = lease2.LeaseId, BillingYear = 2026, BillingMonth = 4,  AmountDue = 6000m, DueDate = new DateOnly(2026, 4, 1),   Status = "Paid",          CreatedAt = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Invoice { LeaseId = lease2.LeaseId, BillingYear = 2026, BillingMonth = 12, AmountDue = 6000m, DueDate = new DateOnly(2026, 12, 1),  Status = "Partially Paid", CreatedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) }
            );
            await db.SaveChangesAsync();
        }

        // ── 8. PAYMENTS ───────────────────────────────────────────────
        if (!await db.Payments.AnyAsync())
        {
            var owner1 = await db.Users.FirstAsync(u => u.Email == "owner1@dwelio.com");

            var inv1 = await db.Invoices.FirstAsync(i => i.BillingMonth == 2 && i.BillingYear == 2026);
            var inv2 = await db.Invoices.FirstAsync(i => i.BillingMonth == 12 && i.BillingYear == 2026 && i.AmountDue == 6000m);

            db.Payments.AddRange(
                new Payment
                {
                    InvoiceId        = inv1.InvoiceId,
                    RecordedByUserId = owner1.UserId,
                    PaymentDate      = new DateOnly(2026, 2, 15),
                    Amount           = 8000m,
                    PaymentMethod    = "Bank Transfer",
                    ReferenceNumber  = "TXN-20260215-001",
                    RecordedAt       = new DateTime(2026, 2, 15, 10, 0, 0, DateTimeKind.Utc)
                },
                new Payment
                {
                    InvoiceId        = inv2.InvoiceId,
                    RecordedByUserId = owner1.UserId,
                    PaymentDate      = new DateOnly(2026, 12, 5),
                    Amount           = 3000m,
                    PaymentMethod    = "Cash",
                    RecordedAt       = new DateTime(2026, 12, 5, 9, 0, 0, DateTimeKind.Utc)
                }
            );
            await db.SaveChangesAsync();
        }

        // ── 9. MAINTENANCE REQUESTS ───────────────────────────────────
        if (!await db.MaintenanceRequests.AnyAsync())
        {
            var lease1 = await db.Leases.Include(l => l.RentalUnit)
                .FirstAsync(l => l.RentalUnit.UnitNumber == "A-101");
            var lease2 = await db.Leases.Include(l => l.RentalUnit)
                .FirstAsync(l => l.RentalUnit.UnitNumber == "B-101");

            db.MaintenanceRequests.AddRange(
                new MaintenanceRequest
                {
                    LeaseId     = lease1.LeaseId,
                    Title       = "Water heater not working",
                    Description = "The water heater in the bathroom has stopped working.",
                    Priority    = "High",
                    Status      = "Open",
                    SubmittedAt = new DateTime(2026, 12, 18, 8, 0, 0, DateTimeKind.Utc)
                },
                new MaintenanceRequest
                {
                    LeaseId     = lease1.LeaseId,
                    Title       = "Leaking faucet",
                    Description = "Kitchen faucet drips constantly.",
                    Priority    = "Low",
                    Status      = "Resolved",
                    OwnerNotes  = "Fixed and replaced the washer.",
                    SubmittedAt = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc),
                    UpdatedAt   = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc),
                    ResolvedAt  = new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc)
                },
                new MaintenanceRequest
                {
                    LeaseId     = lease2.LeaseId,
                    Title       = "Broken window lock",
                    Description = "The window lock in the bedroom is broken.",
                    Priority    = "Medium",
                    Status      = "In Progress",
                    OwnerNotes  = "Spare part ordered.",
                    SubmittedAt = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc),
                    UpdatedAt   = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc)
                }
            );
            await db.SaveChangesAsync();
        }
    }
}
