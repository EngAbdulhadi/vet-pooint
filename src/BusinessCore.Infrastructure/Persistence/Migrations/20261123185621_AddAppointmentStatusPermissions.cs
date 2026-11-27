using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentStatusPermissions : Migration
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
                    { -11, "permission", "appointments.cancel.self", new Guid("8cdb65e3-19f2-436b-ab51-f1c9bd928c9a") },
                    { -10, "permission", "appointments.manage.assigned", new Guid("2c5d8309-ff12-4bce-a321-7fb7796c9727") },
                    { -9, "permission", "appointments.manage", new Guid("51495660-07bc-475d-91eb-e96370d4b50c") },
                    { -8, "permission", "appointments.manage", new Guid("d9130ad6-3483-4a5c-a0a1-07ec20c73bf1") }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims",
                sql: "\"ClaimType\" = 'permission' AND \"ClaimValue\" IN ('business.settings.read', 'business.settings.manage', 'business.memberships.manage', 'appointments.create', 'appointments.create.self', 'appointments.manage', 'appointments.manage.assigned', 'appointments.cancel.self')");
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
                keyValue: -11);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -10);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -9);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: -8);

            migrationBuilder.AddCheckConstraint(
                name: "ck_role_claim_permission",
                table: "AspNetRoleClaims",
                sql: "\"ClaimType\" = 'permission' AND \"ClaimValue\" IN ('business.settings.read', 'business.settings.manage', 'business.memberships.manage', 'appointments.create', 'appointments.create.self')");
        }
    }
}
