using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSchedulingPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "business_working_hour",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    iso_weekday = table.Column<short>(type: "smallint", nullable: false),
                    start_minute = table.Column<short>(type: "smallint", nullable: false),
                    end_minute = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_business_working_hour", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_business_working_hour_minutes", "0 <= start_minute AND start_minute < end_minute AND end_minute <= 1440");
                    table.CheckConstraint("ck_business_working_hour_weekday", "iso_weekday BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_business_working_hour_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "schedule_exception",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kind = table.Column<string>(type: "text", nullable: false),
                    starts_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_schedule_exception", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_schedule_exception_period", "isfinite(starts_at) AND isfinite(ends_at) AND ends_at > starts_at");
                    table.CheckConstraint("ck_schedule_exception_scope", "(staff_id IS NULL AND kind IN ('Holiday', 'Closure')) OR (staff_id IS NOT NULL AND kind = 'Absence')");
                    table.ForeignKey(
                        name: "FK_schedule_exception_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_schedule_exception_staff_member_business_id_staff_id",
                        columns: x => new { x.business_id, x.staff_id },
                        principalTable: "staff_member",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_working_hour",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    iso_weekday = table.Column<short>(type: "smallint", nullable: false),
                    start_minute = table.Column<short>(type: "smallint", nullable: false),
                    end_minute = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_working_hour", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_staff_working_hour_minutes", "0 <= start_minute AND start_minute < end_minute AND end_minute <= 1440");
                    table.CheckConstraint("ck_staff_working_hour_weekday", "iso_weekday BETWEEN 1 AND 7");
                    table.ForeignKey(
                        name: "FK_staff_working_hour_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_staff_working_hour_staff_member_business_id_staff_id",
                        columns: x => new { x.business_id, x.staff_id },
                        principalTable: "staff_member",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_exception_business_id_staff_id",
                table: "schedule_exception",
                columns: new[] { "business_id", "staff_id" });

            migrationBuilder.CreateIndex(
                name: "IX_staff_working_hour_business_id_staff_id",
                table: "staff_working_hour",
                columns: new[] { "business_id", "staff_id" });

            migrationBuilder.Sql("""
                ALTER TABLE business_working_hour ADD CONSTRAINT ex_business_working_hour_overlap
                    EXCLUDE USING gist (business_id WITH =, iso_weekday WITH =,
                        int4range(start_minute, end_minute, '[)') WITH &&);
                ALTER TABLE staff_working_hour ADD CONSTRAINT ex_staff_working_hour_overlap
                    EXCLUDE USING gist (business_id WITH =, staff_id WITH =, iso_weekday WITH =,
                        int4range(start_minute, end_minute, '[)') WITH &&);
                CREATE INDEX ix_schedule_exception_business_period ON schedule_exception
                    USING gist (business_id, tstzrange(starts_at, ends_at, '[)')) WHERE staff_id IS NULL;
                CREATE INDEX ix_schedule_exception_staff_period ON schedule_exception
                    USING gist (business_id, staff_id, tstzrange(starts_at, ends_at, '[)')) WHERE staff_id IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Dropping the owning tables removes their exclusions and indexes. Keep the shared extension.
            migrationBuilder.DropTable(
                name: "business_working_hour");

            migrationBuilder.DropTable(
                name: "schedule_exception");

            migrationBuilder.DropTable(
                name: "staff_working_hour");

        }
    }
}
