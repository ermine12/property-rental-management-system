using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dwelio.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UnitTypes",
                columns: table => new
                {
                    UnitTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TypeName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitTypes", x => x.UnitTypeId);
                    table.CheckConstraint("CK_UnitTypes_TypeName", "LEN(TRIM([TypeName])) > 0");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.CheckConstraint("CK_Users_FullName", "LEN(TRIM([FullName])) > 0");
                    table.CheckConstraint("CK_Users_PhoneNumber", "LEN(TRIM([PhoneNumber])) > 0");
                    table.CheckConstraint("CK_Users_Role", "[Role] IN ('Administrator', 'Property Owner', 'Tenant')");
                });

            migrationBuilder.CreateTable(
                name: "Properties",
                columns: table => new
                {
                    PropertyId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    PropertyName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    City = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SubCity = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Properties", x => x.PropertyId);
                    table.CheckConstraint("CK_Properties_Address", "LEN(TRIM([Address])) > 0");
                    table.CheckConstraint("CK_Properties_City", "LEN(TRIM([City])) > 0");
                    table.CheckConstraint("CK_Properties_PropertyName", "LEN(TRIM([PropertyName])) > 0");
                    table.CheckConstraint("CK_Properties_SubCity", "LEN(TRIM([SubCity])) > 0");
                    table.ForeignKey(
                        name: "FK_Properties_Users_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "RentalUnits",
                columns: table => new
                {
                    UnitId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    UnitTypeId = table.Column<int>(type: "int", nullable: false),
                    UnitNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Bedrooms = table.Column<int>(type: "int", nullable: false),
                    MonthlyRent = table.Column<decimal>(type: "DECIMAL(12,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Vacant"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RentalUnits", x => x.UnitId);
                    table.CheckConstraint("CK_RentalUnits_Bedrooms", "[Bedrooms] >= 0");
                    table.CheckConstraint("CK_RentalUnits_MonthlyRent", "[MonthlyRent] > 0");
                    table.CheckConstraint("CK_RentalUnits_Status", "[Status] IN ('Vacant', 'Occupied', 'Under Maintenance')");
                    table.ForeignKey(
                        name: "FK_RentalUnits_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "PropertyId");
                    table.ForeignKey(
                        name: "FK_RentalUnits_UnitTypes_UnitTypeId",
                        column: x => x.UnitTypeId,
                        principalTable: "UnitTypes",
                        principalColumn: "UnitTypeId");
                });

            migrationBuilder.CreateTable(
                name: "RentalApplications",
                columns: table => new
                {
                    ApplicationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    DesiredMoveInDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ApplicantNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    RejectionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RentalApplications", x => x.ApplicationId);
                    table.UniqueConstraint("AK_RentalApplications_ApplicationId_UnitId_TenantId", x => new { x.ApplicationId, x.UnitId, x.TenantId });
                    table.CheckConstraint("CK_Applications_Rejection", "[Status] <> 'Rejected' OR LEN(TRIM([RejectionReason])) > 0");
                    table.CheckConstraint("CK_Applications_Status", "[Status] IN ('Pending', 'Approved', 'Rejected', 'Leased', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_RentalApplications_RentalUnits_UnitId",
                        column: x => x.UnitId,
                        principalTable: "RentalUnits",
                        principalColumn: "UnitId");
                    table.ForeignKey(
                        name: "FK_RentalApplications_Users_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Leases",
                columns: table => new
                {
                    LeaseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MonthlyRent = table.Column<decimal>(type: "DECIMAL(12,2)", nullable: false),
                    SecurityDeposit = table.Column<decimal>(type: "DECIMAL(12,2)", nullable: false, defaultValue: 0m),
                    RentDueDay = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false, defaultValue: "Active"),
                    ActualEndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leases", x => x.LeaseId);
                    table.CheckConstraint("CK_Leases_EndDate", "[EndDate] > [StartDate]");
                    table.CheckConstraint("CK_Leases_MonthlyRent", "[MonthlyRent] > 0");
                    table.CheckConstraint("CK_Leases_RentDueDay", "[RentDueDay] BETWEEN 1 AND 28");
                    table.CheckConstraint("CK_Leases_SecurityDeposit", "[SecurityDeposit] >= 0");
                    table.CheckConstraint("CK_Leases_Status", "[Status] IN ('Active', 'Ended')");
                    table.CheckConstraint("CK_Leases_Status_EndDate", "([Status] = 'Active' AND [ActualEndDate] IS NULL) OR ([Status] = 'Ended' AND [ActualEndDate] >= [StartDate])");
                    table.ForeignKey(
                        name: "FK_Leases_RentalApplications_ApplicationId_UnitId_TenantId",
                        columns: x => new { x.ApplicationId, x.UnitId, x.TenantId },
                        principalTable: "RentalApplications",
                        principalColumns: new[] { "ApplicationId", "UnitId", "TenantId" });
                    table.ForeignKey(
                        name: "FK_Leases_RentalUnits_UnitId",
                        column: x => x.UnitId,
                        principalTable: "RentalUnits",
                        principalColumn: "UnitId");
                    table.ForeignKey(
                        name: "FK_Leases_Users_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    InvoiceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeaseId = table.Column<int>(type: "int", nullable: false),
                    BillingYear = table.Column<short>(type: "smallint", nullable: false),
                    BillingMonth = table.Column<byte>(type: "tinyint", nullable: false),
                    AmountDue = table.Column<decimal>(type: "DECIMAL(12,2)", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Unpaid"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.InvoiceId);
                    table.CheckConstraint("CK_Invoices_AmountDue", "[AmountDue] > 0");
                    table.CheckConstraint("CK_Invoices_BillingMonth", "[BillingMonth] BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_Invoices_BillingYear", "[BillingYear] >= 2000");
                    table.CheckConstraint("CK_Invoices_DueDate_Period", "YEAR([DueDate]) = [BillingYear] AND MONTH([DueDate]) = [BillingMonth]");
                    table.CheckConstraint("CK_Invoices_Status", "[Status] IN ('Unpaid', 'Partially Paid', 'Paid')");
                    table.ForeignKey(
                        name: "FK_Invoices_Leases_LeaseId",
                        column: x => x.LeaseId,
                        principalTable: "Leases",
                        principalColumn: "LeaseId");
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceRequests",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeaseId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                    OwnerNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceRequests", x => x.RequestId);
                    table.CheckConstraint("CK_Maintenance_Description", "LEN(TRIM([Description])) > 0");
                    table.CheckConstraint("CK_Maintenance_Priority", "[Priority] IN ('Low', 'Medium', 'High')");
                    table.CheckConstraint("CK_Maintenance_ResolvedAt", "([Status] = 'Resolved' AND [ResolvedAt] IS NOT NULL) OR ([Status] <> 'Resolved' AND [ResolvedAt] IS NULL)");
                    table.CheckConstraint("CK_Maintenance_Status", "[Status] IN ('Open', 'In Progress', 'Resolved')");
                    table.CheckConstraint("CK_Maintenance_Title", "LEN(TRIM([Title])) > 0");
                    table.ForeignKey(
                        name: "FK_MaintenanceRequests_Leases_LeaseId",
                        column: x => x.LeaseId,
                        principalTable: "Leases",
                        principalColumn: "LeaseId");
                });

            migrationBuilder.CreateTable(
                name: "Payments",
                columns: table => new
                {
                    PaymentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    RecordedByUserId = table.Column<int>(type: "int", nullable: false),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "DECIMAL(12,2)", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payments", x => x.PaymentId);
                    table.CheckConstraint("CK_Payments_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_Payments_PaymentMethod", "[PaymentMethod] IN ('Cash', 'Bank Transfer', 'Mobile Money')");
                    table.ForeignKey(
                        name: "FK_Payments_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "InvoiceId");
                    table.ForeignKey(
                        name: "FK_Payments_Users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateIndex(
                name: "UQ_Invoices_Lease_Period",
                table: "Invoices",
                columns: new[] { "LeaseId", "BillingYear", "BillingMonth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Leases_ApplicationId_UnitId_TenantId",
                table: "Leases",
                columns: new[] { "ApplicationId", "UnitId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Leases_TenantId",
                table: "Leases",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UQ_Leases_ApplicationId",
                table: "Leases",
                column: "ApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Leases_OneActivePerUnit",
                table: "Leases",
                column: "UnitId",
                unique: true,
                filter: "[Status] = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRequests_LeaseId",
                table: "MaintenanceRequests",
                column: "LeaseId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_InvoiceId",
                table: "Payments",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_RecordedByUserId",
                table: "Payments",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Properties_OwnerId",
                table: "Properties",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_RentalApplications_TenantId",
                table: "RentalApplications",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "UQ_Applications_AppUnitTenant",
                table: "RentalApplications",
                columns: new[] { "ApplicationId", "UnitId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Applications_Pending",
                table: "RentalApplications",
                columns: new[] { "UnitId", "TenantId" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_RentalUnits_UnitTypeId",
                table: "RentalUnits",
                column: "UnitTypeId");

            migrationBuilder.CreateIndex(
                name: "UQ_RentalUnits_Prop_UnitNo",
                table: "RentalUnits",
                columns: new[] { "PropertyId", "UnitNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_UnitTypes_TypeName",
                table: "UnitTypes",
                column: "TypeName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaintenanceRequests");

            migrationBuilder.DropTable(
                name: "Payments");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropTable(
                name: "Leases");

            migrationBuilder.DropTable(
                name: "RentalApplications");

            migrationBuilder.DropTable(
                name: "RentalUnits");

            migrationBuilder.DropTable(
                name: "Properties");

            migrationBuilder.DropTable(
                name: "UnitTypes");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
