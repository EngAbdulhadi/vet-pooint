using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingPermissions : Migration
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
                    { -7, "permission", "appointments.create.self", new Guid("8cdb65e3-19f2-436b-ab51-f1c9bd928c9a") },
                    { -6, "permission", "appointments.create", new Guid("51495660-07bc-475d-91eb-e96370d4b50c") },
                    { -5, "permission", "appointments.create", new Guid("d9130ad6-3483-4a5c-a0a1-07ec20c73bf1") }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims",
                sql: "\"ClaimType\" = 'permission' AND \"ClaimValue\" IN ('business.settings.read', 'business.settings.manage', 'business.memberships.manage', 'appointments.create', 'appointments.create.self')");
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
                keyValue: -7);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -6);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -5);

            migrationBuilder.AddCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims",
                sql: "\"ClaimType\" = 'permission' AND \"ClaimValue\" IN ('business.settings.read', 'business.settings.manage', 'business.memberships.manage')");
        }
    }
}
