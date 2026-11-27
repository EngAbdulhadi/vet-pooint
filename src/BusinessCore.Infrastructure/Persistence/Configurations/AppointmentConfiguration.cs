using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Customers;
using BusinessCore.Domain.Staff;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BusinessCore.Infrastructure.Persistence.Configurations;

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointment", table =>
        {
            table.HasCheckConstraint("ck_appointment_status", "status IN ('Pending','Confirmed','Rejected','Cancelled','Completed')");
            table.HasCheckConstraint("ck_appointment_version", "status_version >= 1");
            table.HasCheckConstraint("ck_appointment_duration", "duration_minutes BETWEEN 1 AND 1440");
            table.HasCheckConstraint("ck_appointment_period", """
                CASE WHEN isfinite(starts_at) AND isfinite(ends_at)
                     THEN ends_at - starts_at = duration_minutes * interval '1 minute'
                     ELSE false END
                """);
            table.HasCheckConstraint("ck_appointment_created_at", "isfinite(created_at)");
            table.HasCheckConstraint("ck_appointment_price", "price >= 0 AND price < 'Infinity'::numeric");
            table.HasCheckConstraint("ck_appointment_currency", """currency COLLATE "C" ~ '^[A-Z]{3}$'""");
            table.HasCheckConstraint("ck_appointment_time_zone", "booking_time_zone ~ '[^[:space:]]'");
        });
        builder.HasKey(x => new { x.BusinessId, x.Id }).HasName("pk_appointment");
        builder.Property(x => x.BusinessId).HasColumnName("business_id");
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.CustomerId).HasColumnName("customer_id");
        builder.Property(x => x.StaffId).HasColumnName("staff_id");
        builder.Property(x => x.ServiceId).HasColumnName("service_id");
        builder.Property(x => x.StartsAt).HasColumnName("starts_at");
        builder.Property(x => x.EndsAt).HasColumnName("ends_at");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>();
        builder.Property(x => x.StatusVersion).HasColumnName("status_version").IsConcurrencyToken();
        builder.Property(x => x.DurationMinutes).HasColumnName("duration_minutes");
        builder.Property(x => x.Price).HasColumnName("price").HasPrecision(19, 4);
        builder.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3);
        builder.Property(x => x.BookingTimeZone).HasColumnName("booking_time_zone");
        builder.HasOne<Business>().WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => new { x.BusinessId, x.CustomerId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StaffService>().WithMany().HasForeignKey(x => new { x.BusinessId, x.StaffId, x.ServiceId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.BusinessId, x.CustomerId, x.StartsAt }).HasDatabaseName("ix_appointment_customer_start");
        builder.HasIndex(x => new { x.BusinessId, x.StaffId, x.StartsAt }).HasDatabaseName("ix_appointment_staff_start");
    }
}
