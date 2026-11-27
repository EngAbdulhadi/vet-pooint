using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogManagementPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims");

            migrationBuilder.InsertData(
                table: "AspNetRoleClaims",
                columns: new[] { "Id", "ClaimType", "ClaimValue", "RoleId" },
                values: new object[,]
                {
                    { -19, "permission", "services.manage", new Guid("51495660-07bc-475d-91eb-e96370d4b50c") },
                    { -18, "permission", "services.manage", new Guid("d9130ad6-3483-4a5c-a0a1-07ec20c73bf1") },
                    { -17, "permission", "staff.manage", new Guid("51495660-07bc-475d-91eb-e96370d4b50c") },
                    { -16, "permission", "staff.manage", new Guid("d9130ad6-3483-4a5c-a0a1-07ec20c73bf1") },
                    { -15, "permission", "customers.manage", new Guid("51495660-07bc-475d-91eb-e96370d4b50c") },
                    { -14, "permission", "customers.manage", new Guid("d9130ad6-3483-4a5c-a0a1-07ec20c73bf1") }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims",
                sql: "\"ClaimType\" = 'permission' AND \"ClaimValue\" IN ('business.settings.read', 'business.settings.manage', 'business.memberships.manage', 'appointments.create', 'appointments.create.self', 'appointments.manage', 'appointments.manage.assigned', 'appointments.cancel.self', 'calendar.manage', 'customers.manage', 'staff.manage', 'services.manage')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims");

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -19);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -18);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -17);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -16);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -15);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -14);

            migrationBuilder.AddCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims",
                sql: "\"ClaimType\" = 'permission' AND \"ClaimValue\" IN ('business.settings.read', 'business.settings.manage', 'business.memberships.manage', 'appointments.create', 'appointments.create.self', 'appointments.manage', 'appointments.manage.assigned', 'appointments.cancel.self', 'calendar.manage')");
        }
    }
}
