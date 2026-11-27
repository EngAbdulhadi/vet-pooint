using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BusinessCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinaryProduct : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "clinic_profile",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    hours_text = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    about = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinic_profile", x => x.business_id);
                    table.ForeignKey(
                        name: "FK_clinic_profile_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pet",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    species = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    breed = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                    gender = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    weight_kg = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    color = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    archived_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pet", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_pet_name_nonblank", "name ~ '[^[:space:]]'");
                    table.CheckConstraint("ck_pet_weight", "weight_kg IS NULL OR (weight_kg > 0 AND weight_kg <= 200)");
                    table.ForeignKey(
                        name: "FK_pet_business_business_id",
                        column: x => x.business_id,
                        principalTable: "business",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pet_customer_business_id_customer_id",
                        columns: x => new { x.business_id, x.customer_id },
                        principalTable: "customer",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "service_profile",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_profile", x => new { x.business_id, x.service_id });
                    table.ForeignKey(
                        name: "FK_service_profile_service_business_id_service_id",
                        columns: x => new { x.business_id, x.service_id },
                        principalTable: "service",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_profile",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    specialty = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    bio = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_profile", x => new { x.business_id, x.staff_id });
                    table.ForeignKey(
                        name: "FK_staff_profile_staff_member_business_id_staff_id",
                        columns: x => new { x.business_id, x.staff_id },
                        principalTable: "staff_member",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "appointment_detail",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    rejection_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    vet_notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_appointment_detail", x => new { x.business_id, x.appointment_id });
                    table.ForeignKey(
                        name: "FK_appointment_detail_appointment_business_id_appointment_id",
                        columns: x => new { x.business_id, x.appointment_id },
                        principalTable: "appointment",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointment_detail_pet_business_id_pet_id",
                        columns: x => new { x.business_id, x.pet_id },
                        principalTable: "pet",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "vaccination_record",
                columns: table => new
                {
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vaccine_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    administered_on = table.Column<DateOnly>(type: "date", nullable: false),
                    next_due_on = table.Column<DateOnly>(type: "date", nullable: true),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vaccination_record", x => new { x.business_id, x.id });
                    table.CheckConstraint("ck_vaccination_dates", "next_due_on IS NULL OR next_due_on >= administered_on");
                    table.CheckConstraint("ck_vaccination_name_nonblank", "vaccine_name ~ '[^[:space:]]'");
                    table.ForeignKey(
                        name: "FK_vaccination_record_pet_business_id_pet_id",
                        columns: x => new { x.business_id, x.pet_id },
                        principalTable: "pet",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vaccination_record_staff_member_business_id_staff_id",
                        columns: x => new { x.business_id, x.staff_id },
                        principalTable: "staff_member",
                        principalColumns: new[] { "business_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_appointment_detail_pet",
                table: "appointment_detail",
                columns: new[] { "business_id", "pet_id" });

            migrationBuilder.CreateIndex(
                name: "ix_pet_customer",
                table: "pet",
                columns: new[] { "business_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_vaccination_pet",
                table: "vaccination_record",
                columns: new[] { "business_id", "pet_id", "administered_on" });

            migrationBuilder.CreateIndex(
                name: "IX_vaccination_record_business_id_staff_id",
                table: "vaccination_record",
                columns: new[] { "business_id", "staff_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appointment_detail");

            migrationBuilder.DropTable(
                name: "clinic_profile");

            migrationBuilder.DropTable(
                name: "service_profile");

            migrationBuilder.DropTable(
                name: "staff_profile");

            migrationBuilder.DropTable(
                name: "vaccination_record");

            migrationBuilder.DropTable(
                name: "pet");
        }
    }
}
