using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerStaffAndServiceCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customer",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customer", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_customer_archived_at_finite", "isfinite(archived_at)");
                    table.CheckConstraint("ck_customer_name_nonblank", "display_name ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "FK_customer_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_business_membership_business_id_user_id",
                        columns: x => new { x.business_id, x.user_id },
                        principalTable: "business_membership",
                        principalColumns: new[] { "business_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "service",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_service_archived_at_finite", "isfinite(archived_at)");
                    table.CheckConstraint("ck_service_duration", "duration_minutes BETWEEN 1 AND 1440");
                    table.CheckConstraint("ck_service_name_nonblank", "name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_service_price", "price >= 0 AND price < 'Infinity'::numeric");
                    table.ForeignKey(
                        name: "FK_service_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_member",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_member", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_staff_member_archived_at_finite", "isfinite(archived_at)");
                    table.CheckConstraint("ck_staff_member_name_nonblank", "display_name ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "FK_staff_member_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_staff_member_business_membership_business_id_user_id",
                        columns: x => new { x.business_id, x.user_id },
                        principalTable: "business_membership",
                        principalColumns: new[] { "business_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_service",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disabled_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_service", x => new { x.business_id, x.staff_id, x.service_id });
                    table.CheckConstraint("ck_staff_service_disabled_at_finite", "isfinite(disabled_at)");
                    table.ForeignKey(
                        name: "FK_staff_service_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_staff_service_service_business_id_service_id",
                        columns: x => new { x.business_id, x.service_id },
                        principalTable: "service",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_staff_service_staff_member_business_id_staff_id",
                        columns: x => new { x.business_id, x.staff_id },
                        principalTable: "staff_member",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_customer_directory",
                table: "customer",
                columns: new[] { "business_id", "display_name" });

            migrationBuilder.CreateIndex(
                name: "ux_customer_linked_user",
                table: "customer",
                columns: new[] { "business_id", "user_id" },
                unique: true,
                filter: "user_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_staff_member_directory",
                table: "staff_member",
                columns: new[] { "business_id", "display_name" });

            migrationBuilder.CreateIndex(
                name: "ux_staff_member_linked_user",
                table: "staff_member",
                columns: new[] { "business_id", "user_id" },
                unique: true,
                filter: "user_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_staff_service_reverse",
                table: "staff_service",
                columns: new[] { "business_id", "service_id", "staff_id" });

            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX ux_service_active_name
                ON service (business_id, lower(btrim(name)))
                WHERE archived_at IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer");

            migrationBuilder.DropTable(
                name: "staff_service");

            migrationBuilder.DropTable(
                name: "service");

            migrationBuilder.DropTable(
                name: "staff_member");
        }
    }
}
