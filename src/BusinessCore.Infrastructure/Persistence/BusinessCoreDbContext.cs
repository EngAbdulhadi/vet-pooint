using BusinessCore.Domain.Veterinary;
using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Audit;
using BusinessCore.Domain.Businesses;
using BusinessCore.Domain.Catalog;
using BusinessCore.Domain.Customers;
using BusinessCore.Domain.Scheduling;
using BusinessCore.Domain.Staff;
using BusinessCore.Infrastructure.Identity;
using BusinessCore.Infrastructure.Persistence.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BusinessCore.Infrastructure.Persistence;

public sealed class BusinessCoreDbContext(DbContextOptions<BusinessCoreDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<BusinessSettings> BusinessSettings => Set<BusinessSettings>();
    public DbSet<BusinessMembership> BusinessMemberships => Set<BusinessMembership>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<StaffService> StaffServices => Set<StaffService>();
    public DbSet<BusinessWorkingHour> BusinessWorkingHours => Set<BusinessWorkingHour>();
    public DbSet<StaffWorkingHour> StaffWorkingHours => Set<StaffWorkingHour>();
    public DbSet<ScheduleException> ScheduleExceptions => Set<ScheduleException>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistory => Set<AppointmentStatusHistory>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // VET POOINT product layer
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<AppointmentDetail> AppointmentDetails => Set<AppointmentDetail>();
    public DbSet<ClinicProfile> ClinicProfiles => Set<ClinicProfile>();
    public DbSet<StaffProfile> StaffProfiles => Set<StaffProfile>();
    public DbSet<ServiceProfile> ServiceProfiles => Set<ServiceProfile>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        try { return base.SaveChanges(acceptAllChangesOnSuccess); }
        catch (DbUpdateException ex) when (AppointmentOverlapException.Matches(ex))
        {
            throw new AppointmentOverlapException(ex);
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try { return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken); }
        catch (DbUpdateException ex) when (AppointmentOverlapException.Matches(ex))
        {
            throw new AppointmentOverlapException(ex);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasPostgresExtension("btree_gist");
        IdentityModelConfiguration.Configure(modelBuilder);
        modelBuilder.ApplyConfiguration(new BusinessMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new BusinessConfiguration());
        modelBuilder.ApplyConfiguration(new BusinessSettingsConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.ApplyConfiguration(new StaffMemberConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceConfiguration());
        modelBuilder.ApplyConfiguration(new StaffServiceConfiguration());
        modelBuilder.ApplyConfiguration(new BusinessWorkingHourConfiguration());
        modelBuilder.ApplyConfiguration(new StaffWorkingHourConfiguration());
        modelBuilder.ApplyConfiguration(new ScheduleExceptionConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentStatusHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogConfiguration());
        modelBuilder.ApplyConfiguration(new PetConfiguration());
        modelBuilder.ApplyConfiguration(new VaccinationRecordConfiguration());
        modelBuilder.ApplyConfiguration(new AppointmentDetailConfiguration());
        modelBuilder.ApplyConfiguration(new ClinicProfileConfiguration());
        modelBuilder.ApplyConfiguration(new StaffProfileConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceProfileConfiguration());
    }
}
