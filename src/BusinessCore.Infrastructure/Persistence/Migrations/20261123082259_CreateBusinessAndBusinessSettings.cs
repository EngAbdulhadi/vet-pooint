using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateBusinessAndBusinessSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "business",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_business", x => x.id);
                    table.CheckConstraint("ck_business_archived_at_finite", "archived_at IS NULL OR isfinite(archived_at)");
                    table.CheckConstraint("ck_business_created_at_finite", "isfinite(created_at)");
                    table.CheckConstraint("ck_business_name_nonblank", "name ~ '[^[:space:]]'");
                });

            migrationBuilder.CreateTable(
                name: "business_settings",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    time_zone = table.Column<string>(type: "text", nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_business_settings", x => x.business_id);
                    table.CheckConstraint("ck_business_settings_currency_format", "currency COLLATE \"C\" ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_business_settings_time_zone_nonblank", "time_zone ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "fk_business_settings_business",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "business_settings");

            migrationBuilder.DropTable(
                name: "business");
        }
    }
}
