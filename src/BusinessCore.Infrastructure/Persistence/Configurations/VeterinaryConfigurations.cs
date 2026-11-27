using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Catalog;
using BusinessCore.Domain.Customers;
using BusinessCore.Domain.Staff;
using BusinessCore.Domain.Veterinary;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class PetConfiguration : IEntityTypeConfiguration<Pet>
{
    public void Configure(EntityTypeBuilder<Pet> builder)
    {
        builder.ToTable("pet", table =>
        {
            table.HasCheckConstraint("ck_pet_name_nonblank", "name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_pet_weight", "weight_kg IS NULL OR (weight_kg > 0 AND weight_kg <= 200)");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_pet");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.CustomerId).HasColumnName("customer_id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
        builder.Property(x => x.Species).HasColumnName("species").HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.Breed).HasColumnName("breed").HasMaxLength(80);
        builder.Property(x => x.BirthDate).HasColumnName("birth_date");
        builder.Property(x => x.Gender).HasColumnName("gender").HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.WeightKg).HasColumnName("weight_kg").HasPrecision(6, 2);
        builder.Property(x => x.Color).HasColumnName("color").HasMaxLength(80);
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(1000);
        builder.Property(x => x.ArchivedAt).HasColumnName("archived_at").HasColumnType("timestamp with time zone");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => new { x.BusinessId, x.CustomerId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.CustomerId }).HasDatabaseName("ix_pet_customer");
    }
}

internal sealed class VaccinationRecordConfiguration : IEntityTypeConfiguration<VaccinationRecord>
{
    public void Configure(EntityTypeBuilder<VaccinationRecord> builder)
    {
        builder.ToTable("vaccination_record", table =>
        {
            table.HasCheckConstraint("ck_vaccination_name_nonblank", "vaccine_name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_vaccination_dates", "next_due_on IS NULL OR next_due_on >= administered_on");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_vaccination_record");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.PetId).HasColumnName("pet_id");
        builder.Property(x => x.VaccineName).HasColumnName("vaccine_name").HasMaxLength(120).IsRequired();
        builder.Property(x => x.AdministeredOn).HasColumnName("administered_on");
        builder.Property(x => x.NextDueOn).HasColumnName("next_due_on");
        builder.Property(x => x.StaffId).HasColumnName("staff_id");
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
        builder.HasOne<Pet>().WithMany().HasForeignKey(x => new { x.BusinessId, x.PetId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffMember>().WithMany().HasForeignKey(x => new { x.BusinessId, x.StaffId })
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.PetId, x.AdministeredOn }).HasDatabaseName("ix_vaccination_pet");
    }
}

internal sealed class AppointmentDetailConfiguration : IEntityTypeConfiguration<AppointmentDetail>
{
    public void Configure(EntityTypeBuilder<AppointmentDetail> builder)
    {
        builder.ToTable("appointment_detail");
        builder.HasKey(x => new { x.BusinessId, x.AppointmentId }).HasName("pk_appointment_detail");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.AppointmentId).HasColumnName("appointment_id");
        builder.Property(x => x.PetId).HasColumnName("pet_id");
        builder.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500);
        builder.Property(x => x.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(500);
        builder.Property(x => x.VetNotes).HasColumnName("vet_notes").HasMaxLength(2000);
        builder.HasOne<Appointment>().WithOne().HasForeignKey<AppointmentDetail>(x => new { x.BusinessId, x.AppointmentId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Pet>().WithMany().HasForeignKey(x => new { x.BusinessId, x.PetId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.PetId }).HasDatabaseName("ix_appointment_detail_pet");
    }
}

internal sealed class ClinicProfileConfiguration : IEntityTypeConfiguration<ClinicProfile>
{
    public void Configure(EntityTypeBuilder<ClinicProfile> builder)
    {
        builder.ToTable("clinic_profile");
        builder.HasKey(x => x.BusinessId).HasName("pk_clinic_profile");
        builder.Property(x => x.BusinessId).HasColumnName("business_id").ValueGeneratedNever();
        builder.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Address).HasColumnName("address").HasMaxLength(300).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(256);
        builder.Property(x => x.HoursText).HasColumnName("hours_text").HasMaxLength(120);
        builder.Property(x => x.About).HasColumnName("about").HasMaxLength(2000);
        builder.HasOne<Business>().WithOne().HasForeignKey<ClinicProfile>(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StaffProfileConfiguration : IEntityTypeConfiguration<StaffProfile>
{
    public void Configure(EntityTypeBuilder<StaffProfile> builder)
    {
        builder.ToTable("staff_profile");
        builder.HasKey(x => new { x.BusinessId, x.StaffId }).HasName("pk_staff_profile");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.StaffId).HasColumnName("staff_id");
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(80);
        builder.Property(x => x.Specialty).HasColumnName("specialty").HasMaxLength(120);
        builder.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(40);
        builder.Property(x => x.Bio).HasColumnName("bio").HasMaxLength(1000);
        builder.HasOne<StaffMember>().WithOne().HasForeignKey<StaffProfile>(x => new { x.BusinessId, x.StaffId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ServiceProfileConfiguration : IEntityTypeConfiguration<ServiceProfile>
{
    public void Configure(EntityTypeBuilder<ServiceProfile> builder)
    {
        builder.ToTable("service_profile");
        builder.HasKey(x => new { x.BusinessId, x.ServiceId }).HasName("pk_service_profile");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.ServiceId).HasColumnName("service_id");
        builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(300);
        builder.Property(x => x.Category).HasColumnName("category").HasMaxLength(40);
        builder.HasOne<Service>().WithOne().HasForeignKey<ServiceProfile>(x => new { x.BusinessId, x.ServiceId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
