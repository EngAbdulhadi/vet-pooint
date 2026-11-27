using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "appointment",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    starts_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    status_version = table.Column<int>(type: "integer", nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<decimal>(type: "numeric(19,4)", precision: 19, scale: 4, nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    booking_time_zone = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_appointment", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_appointment_created_at", "isfinite(created_at)");
                    table.CheckConstraint("ck_appointment_currency", "currency COLLATE \"C\" ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_appointment_duration", "duration_minutes BETWEEN 1 AND 1440");
                    table.CheckConstraint("ck_appointment_period", "CASE WHEN isfinite(starts_at) AND isfinite(ends_at)\n     THEN ends_at - starts_at = duration_minutes * interval '1 minute'\n     ELSE false END");
                    table.CheckConstraint("ck_appointment_price", "price >= 0 AND price < 'Infinity'::numeric");
                    table.CheckConstraint("ck_appointment_status", "status IN ('Pending','Confirmed','Rejected','Cancelled','Completed')");
                    table.CheckConstraint("ck_appointment_time_zone", "booking_time_zone ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_appointment_version", "status_version >= 1");
                    table.ForeignKey(
                        name: "FK_appointment_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointment_customer_business_id_customer_id",
                        columns: x => new { x.business_id, x.customer_id },
                        principalTable: "customer",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointment_staff_service_business_id_staff_id_service_id",
                        columns: x => new { x.business_id, x.staff_id, x.service_id },
                        principalTable: "staff_service",
                        principalColumns: new[] { "business_id", "staff_id", "service_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "audit_log",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    target_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    target_key = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_log", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_audit_log_key", "jsonb_typeof(target_key) = 'object' AND target_key <> '{}'::jsonb");
                    table.CheckConstraint("ck_audit_log_names", "action ~ '[^[:space:]]' AND target_type ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_audit_log_time", "isfinite(occurred_at)");
                    table.ForeignKey(
                        name: "FK_audit_log_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_audit_log_business_membership_business_id_actor_user_id",
                        columns: x => new { x.business_id, x.actor_user_id },
                        principalTable: "business_membership",
                        principalColumns: new[] { "business_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "appointment_status_history",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: true),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_appointment_status_history", x => new { x.business_id, x.appointment_id, x.sequence });
                    table.CheckConstraint("ck_appointment_history_time", "isfinite(changed_at)");
                    table.CheckConstraint("ck_appointment_history_transition", "(sequence = 1 AND from_status IS NULL AND to_status = 'Pending') OR\n(sequence > 1 AND from_status IS NOT NULL AND (\n    (from_status = 'Pending' AND to_status IN ('Confirmed','Rejected','Cancelled')) OR\n    (from_status = 'Confirmed' AND to_status IN ('Cancelled','Completed'))))");
                    table.ForeignKey(
                        name: "FK_appointment_status_history_appointment_business_id_appointm~",
                        columns: x => new { x.business_id, x.appointment_id },
                        principalTable: "appointment",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointment_status_history_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointment_status_history_business_membership_business_id_~",
                        columns: x => new { x.business_id, x.actor_user_id },
                        principalTable: "business_membership",
                        principalColumns: new[] { "business_id", "user_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_business_id_staff_id_service_id",
                table: "appointment",
                columns: new[] { "business_id", "staff_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "ix_appointment_customer_start",
                table: "appointment",
                columns: new[] { "business_id", "customer_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "ix_appointment_staff_start",
                table: "appointment",
                columns: new[] { "business_id", "staff_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_status_history_business_id_actor_user_id",
                table: "appointment_status_history",
                columns: new[] { "business_id", "actor_user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_actor",
                table: "audit_log",
                columns: new[] { "business_id", "actor_user_id", "occurred_at" },
                filter: "actor_user_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_timeline",
                table: "audit_log",
                columns: new[] { "business_id", "occurred_at", "id" });

            // AddSchedulingPersistence provisions btree_gist for UUID equality.
            migrationBuilder.Sql("""
                ALTER TABLE appointment ADD CONSTRAINT ex_appointment_staff_overlap
                    EXCLUDE USING gist (business_id WITH =, staff_id WITH =,
                        tstzrange(starts_at, ends_at, '[)') WITH &&)
                    WHERE (status IN ('Pending', 'Confirmed', 'Completed'));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appointment_status_history");

            migrationBuilder.DropTable(
                name: "audit_log");

            migrationBuilder.DropTable(
                name: "appointment");
        }
    }
}
