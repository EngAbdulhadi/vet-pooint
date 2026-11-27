using System.Data;
using System.Data.Common;
using BusinessCore.Application.Catalog;
using BusinessCore.Domain.Appointments;
using BusinessCore.Domain.Audit;
using BusinessCore.Domain.Catalog;
using BusinessCore.Domain.Customers;
using BusinessCore.Domain.Staff;
using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace BusinessCore.Infrastructure.Persistence;

internal sealed class CatalogManagementService(IServiceScopeFactory scopes, string? deploymentBusinessId) :
    ICustomerManagementService, IStaffManagementService, IServiceCatalogManagementService, IStaffServiceManagementService
{
    public Task<CatalogResult> ApplyAsync(CustomerChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default) =>
        RunAsync(CatalogPermissions.Customers, authenticatedActorUserId, edit => change switch
        {
            CustomerChange.Save c => edit.CustomerAsync(c.Id, c),
            CustomerChange.Archive c => edit.CustomerAsync(c.Id, null),
            _ => Task.FromResult(Fail(CatalogFailure.InvalidInput))
        }, cancellationToken);

    public Task<CatalogResult> ApplyAsync(StaffChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default) =>
        RunAsync(CatalogPermissions.Staff, authenticatedActorUserId, edit => change switch
        {
            StaffChange.Save c => edit.StaffAsync(c.Id, c),
            StaffChange.Archive c => edit.StaffAsync(c.Id, null),
            _ => Task.FromResult(Fail(CatalogFailure.InvalidInput))
        }, cancellationToken);

    public Task<CatalogResult> ApplyAsync(ServiceChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default) =>
        RunAsync(CatalogPermissions.Services, authenticatedActorUserId, edit => change switch
        {
            ServiceChange.Save c => edit.ServiceAsync(c.Id, c),
            ServiceChange.Archive c => edit.ServiceAsync(c.Id, null),
            _ => Task.FromResult(Fail(CatalogFailure.InvalidInput))
        }, cancellationToken);

    public Task<CatalogResult> ApplyAsync(AssignmentChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default) =>
        RunAsync(CatalogPermissions.Staff, authenticatedActorUserId, edit => edit.AssignmentAsync(change), cancellationToken);

    public Task<CustomerReadResult> GetAsync(Guid id, Guid authenticatedActorUserId, CancellationToken cancellationToken = default) =>
        ReadCustomersAsync(authenticatedActorUserId, async (db, businessId, token) =>
        {
            var customer = await db.Customers.AsNoTracking()
                .Where(c => c.BusinessId == businessId && c.Id == id && c.ArchivedAt == null)
                .Select(c => new CustomerRecord(c.Id, c.DisplayName, c.Email, c.Phone))
                .SingleOrDefaultAsync(token);
            return customer == null ? new CustomerReadResult.Failed(CatalogFailure.NotFound) : new CustomerReadResult.Found(customer);
        }, cancellationToken);

    public Task<CustomerReadResult> ListAsync(int page, int pageSize, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default) =>
        !ValidPage(page, pageSize)
            ? Task.FromResult<CustomerReadResult>(new CustomerReadResult.Failed(CatalogFailure.InvalidInput))
            : ReadCustomersAsync(authenticatedActorUserId, async (db, businessId, token) =>
            {
                var query = db.Customers.AsNoTracking().Where(c => c.BusinessId == businessId && c.ArchivedAt == null);
                var total = await query.CountAsync(token);
                var customers = await query.OrderBy(c => c.DisplayName).ThenBy(c => c.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .Select(c => new CustomerRecord(c.Id, c.DisplayName, c.Email, c.Phone)).ToListAsync(token);
                return new CustomerReadResult.Listed(customers, total);
            }, cancellationToken);

    Task<StaffReadResult> IStaffManagementService.GetAsync(Guid id, Guid actorId, CancellationToken token) =>
        ReadCatalogAsync<StaffReadResult>(CatalogPermissions.Staff, actorId, async (db, businessId, ct) =>
        {
            var staff = await db.StaffMembers.AsNoTracking()
                .Where(s => s.BusinessId == businessId && s.Id == id && s.ArchivedAt == null)
                .Select(s => new StaffRecord(s.Id, s.DisplayName)).SingleOrDefaultAsync(ct);
            return staff == null ? new StaffReadResult.Failed(CatalogFailure.NotFound) : new StaffReadResult.Found(staff);
        }, reason => new StaffReadResult.Failed(reason), token);

    Task<StaffReadResult> IStaffManagementService.ListAsync(int page, int pageSize, Guid actorId, CancellationToken token) =>
        !ValidPage(page, pageSize)
            ? Task.FromResult<StaffReadResult>(new StaffReadResult.Failed(CatalogFailure.InvalidInput))
            : ReadCatalogAsync<StaffReadResult>(CatalogPermissions.Staff, actorId, async (db, businessId, ct) =>
            {
                var query = db.StaffMembers.AsNoTracking().Where(s => s.BusinessId == businessId && s.ArchivedAt == null);
                var total = await query.CountAsync(ct);
                var staff = await query.OrderBy(s => s.DisplayName).ThenBy(s => s.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .Select(s => new StaffRecord(s.Id, s.DisplayName)).ToListAsync(ct);
                return new StaffReadResult.Listed(staff, total);
            }, reason => new StaffReadResult.Failed(reason), token);

    Task<ServiceReadResult> IServiceCatalogManagementService.GetAsync(Guid id, Guid actorId, CancellationToken token) =>
        ReadCatalogAsync<ServiceReadResult>(CatalogPermissions.Services, actorId, async (db, businessId, ct) =>
        {
            var currency = await db.BusinessSettings.AsNoTracking().Where(s => s.BusinessId == businessId)
                .Select(s => s.Currency).SingleOrDefaultAsync(ct);
            if (currency == null) return new ServiceReadResult.Failed(CatalogFailure.BusinessUnavailable);
            var service = await db.Services.AsNoTracking()
                .Where(s => s.BusinessId == businessId && s.Id == id && s.ArchivedAt == null)
                .Select(s => new ServiceRecord(s.Id, s.Name, s.DurationMinutes, s.Price, currency)).SingleOrDefaultAsync(ct);
            return service == null ? new ServiceReadResult.Failed(CatalogFailure.NotFound) : new ServiceReadResult.Found(service);
        }, reason => new ServiceReadResult.Failed(reason), token);

    Task<ServiceReadResult> IServiceCatalogManagementService.ListAsync(int page, int pageSize, Guid actorId, CancellationToken token) =>
        !ValidPage(page, pageSize)
            ? Task.FromResult<ServiceReadResult>(new ServiceReadResult.Failed(CatalogFailure.InvalidInput))
            : ReadCatalogAsync<ServiceReadResult>(CatalogPermissions.Services, actorId, async (db, businessId, ct) =>
            {
                var currency = await db.BusinessSettings.AsNoTracking().Where(s => s.BusinessId == businessId)
                    .Select(s => s.Currency).SingleOrDefaultAsync(ct);
                if (currency == null) return new ServiceReadResult.Failed(CatalogFailure.BusinessUnavailable);
                var query = db.Services.AsNoTracking().Where(s => s.BusinessId == businessId && s.ArchivedAt == null);
                var total = await query.CountAsync(ct);
                var services = await query.OrderBy(s => s.Name).ThenBy(s => s.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .Select(s => new ServiceRecord(s.Id, s.Name, s.DurationMinutes, s.Price, currency)).ToListAsync(ct);
                return new ServiceReadResult.Listed(services, total);
            }, reason => new ServiceReadResult.Failed(reason), token);

    Task<AssignmentReadResult> IStaffServiceManagementService.ListAsync(Guid staffId, int page, int pageSize,
        Guid actorId, CancellationToken token) =>
        !ValidPage(page, pageSize)
            ? Task.FromResult<AssignmentReadResult>(new AssignmentReadResult.Failed(CatalogFailure.InvalidInput))
            : ReadCatalogAsync<AssignmentReadResult>(CatalogPermissions.Staff, actorId, async (db, businessId, ct) =>
            {
                var staff = await db.StaffMembers.AsNoTracking().Where(s => s.BusinessId == businessId && s.Id == staffId)
                    .Select(s => new { s.ArchivedAt }).SingleOrDefaultAsync(ct);
                if (staff == null) return new AssignmentReadResult.Failed(CatalogFailure.NotFound);
                if (staff.ArchivedAt != null) return new AssignmentReadResult.Failed(CatalogFailure.Archived);
                var query = from assignment in db.StaffServices.AsNoTracking()
                            join service in db.Services.AsNoTracking()
                                on new { assignment.BusinessId, Id = assignment.ServiceId }
                                equals new { service.BusinessId, service.Id }
                            where assignment.BusinessId == businessId && assignment.StaffId == staffId
                            select new { assignment.StaffId, assignment.ServiceId, ServiceName = service.Name,
                                assignment.DisabledAt };
                var total = await query.CountAsync(ct);
                var assignments = await query.OrderBy(a => a.ServiceName).ThenBy(a => a.ServiceId)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .Select(a => new AssignmentRecord(a.StaffId, a.ServiceId, a.ServiceName, a.DisabledAt)).ToListAsync(ct);
                return new AssignmentReadResult.Listed(assignments, total);
            }, reason => new AssignmentReadResult.Failed(reason), token);

    private static bool ValidPage(int page, int pageSize) => page is >= 1 and <= 10000 && pageSize is >= 1 and <= 100;

    private Task<CustomerReadResult> ReadCustomersAsync(Guid actorId,
        Func<BusinessCoreDbContext, Guid, CancellationToken, Task<CustomerReadResult>> read, CancellationToken token) =>
        ReadCatalogAsync(CatalogPermissions.Customers, actorId, read,
            reason => new CustomerReadResult.Failed(reason), token);

    private async Task<T> ReadCatalogAsync<T>(string permission, Guid actorId,
        Func<BusinessCoreDbContext, Guid, CancellationToken, Task<T>> read, Func<CatalogFailure, T> fail, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return fail(CatalogFailure.BusinessNotConfigured);
        if (actorId == Guid.Empty) return fail(CatalogFailure.Forbidden);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, token) != true)
                return fail(CatalogFailure.BusinessUnavailable);
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            var grants = await AppointmentAccess.ReadPermissionsAsync(db, businessId, actorId, now, token);
            if (!grants.Contains(permission)) return fail(CatalogFailure.Forbidden);
            var result = await read(db, businessId, token);
            await tx.CommitAsync(token);
            return result;
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<CatalogManagementService>>()
                .LogError("Catalog read failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return fail(CatalogFailure.StorageFailure);
        }
    }

    private async Task<CatalogResult> RunAsync(string permission, Guid actorId, Func<CatalogEdit, Task<CatalogResult>> stage, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty) return Fail(CatalogFailure.BusinessNotConfigured);
        if (actorId == Guid.Empty) return Fail(CatalogFailure.Forbidden);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, token) != true) return Fail(CatalogFailure.BusinessUnavailable);
            var now = clock.GetUtcNow();
            var grants = await AppointmentAccess.ReadPermissionsAsync(db, businessId, actorId, now, token);
            if (!grants.Contains(permission)) return Fail(CatalogFailure.Forbidden);
            var result = await stage(new CatalogEdit(db, businessId, actorId, now, token));
            if (result is CatalogResult.Failed) return result;
            await db.SaveChangesAsync(token);
            await tx.CommitAsync(token);
            return result;
        }
        catch (ArgumentException ex) when (ex.ParamName is "displayName" or "email" or "phone" or "name" or "durationMinutes" or "price")
        {
            return Fail(CatalogFailure.InvalidInput);
        }
        catch (DbUpdateException ex) when (ex.GetBaseException() is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_service_active_name" })
        {
            return Fail(CatalogFailure.DuplicateServiceName);
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<CatalogManagementService>>()
                .LogError("Catalog persistence failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return Fail(CatalogFailure.StorageFailure);
        }
    }

    private static CatalogResult Fail(CatalogFailure reason) => new CatalogResult.Failed(reason);

    private sealed class CatalogEdit(BusinessCoreDbContext db, Guid businessId, Guid actor, DateTimeOffset now, CancellationToken token)
    {
        private IQueryable<Appointment> Outstanding => db.Appointments.Where(a => a.BusinessId == businessId
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed) && a.EndsAt > now.UtcDateTime);

        internal async Task<CatalogResult> CustomerAsync(Guid? id, CustomerChange.Save? values)
        {
            if (id == null && values != null)
            {
                var created = db.Add(new Customer(businessId, values.DisplayName, values.Email, values.Phone)).Entity;
                return Record(nameof(Customer), created.Id, AuditAction.Created);
            }
            var row = await db.Customers.FindAsync([businessId, id], token);
            if (row == null) return Fail(CatalogFailure.NotFound);
            if (row.ArchivedAt != null) return Fail(CatalogFailure.Archived);
            if (values != null)
            {
                row.Update(values.DisplayName, values.Email, values.Phone);
                return Record(nameof(Customer), row.Id, AuditAction.Updated);
            }
            if (await Outstanding.AnyAsync(a => a.CustomerId == row.Id, token)) return Fail(CatalogFailure.OutstandingAppointments);
            row.Archive(now);
            return Record(nameof(Customer), row.Id, AuditAction.Archived);
        }

        internal async Task<CatalogResult> StaffAsync(Guid? id, StaffChange.Save? values)
        {
            if (id == null && values != null)
            {
                var created = db.Add(new StaffMember(businessId, values.DisplayName)).Entity;
                return Record(nameof(StaffMember), created.Id, AuditAction.Created);
            }
            var row = await db.StaffMembers.FindAsync([businessId, id], token);
            if (row == null) return Fail(CatalogFailure.NotFound);
            if (row.ArchivedAt != null) return Fail(CatalogFailure.Archived);
            if (values != null)
            {
                row.Update(values.DisplayName);
                return Record(nameof(StaffMember), row.Id, AuditAction.Updated);
            }
            if (await Outstanding.AnyAsync(a => a.StaffId == row.Id, token)) return Fail(CatalogFailure.OutstandingAppointments);
            row.Archive(now);
            return Record(nameof(StaffMember), row.Id, AuditAction.Archived);
        }

        internal async Task<CatalogResult> ServiceAsync(Guid? id, ServiceChange.Save? values)
        {
            var row = id.HasValue ? await db.Services.FindAsync([businessId, id.Value], token) : null;
            if (id.HasValue && row == null) return Fail(CatalogFailure.NotFound);
            if (row?.ArchivedAt != null) return Fail(CatalogFailure.Archived);
            if (values != null)
            {
                var settings = await db.BusinessSettings.AsNoTracking().SingleOrDefaultAsync(s => s.BusinessId == businessId, token);
                if (settings == null) return Fail(CatalogFailure.BusinessUnavailable);
                if (!settings.SupportsPricePrecision(values.Price)) return Fail(CatalogFailure.InvalidInput);
                if (row == null)
                {
                    row = db.Add(new Service(businessId, values.Name, values.DurationMinutes, values.Price)).Entity;
                    return Record(nameof(Service), row.Id, AuditAction.Created);
                }
                row.Update(values.Name, values.DurationMinutes, values.Price);
                return Record(nameof(Service), row.Id, AuditAction.Updated);
            }
            if (await Outstanding.AnyAsync(a => a.ServiceId == id, token)) return Fail(CatalogFailure.OutstandingAppointments);
            row!.Archive(now);
            return Record(nameof(Service), row.Id, AuditAction.Archived);
        }

        internal async Task<CatalogResult> AssignmentAsync(AssignmentChange change)
        {
            if (change == null || !Enum.IsDefined(change.Operation)) return Fail(CatalogFailure.InvalidInput);
            var staff = await db.StaffMembers.FindAsync([businessId, change.StaffId], token);
            var service = await db.Services.FindAsync([businessId, change.ServiceId], token);
            if (staff == null || service == null) return Fail(CatalogFailure.NotFound);
            if (staff.ArchivedAt != null || service.ArchivedAt != null) return Fail(CatalogFailure.Archived);
            var row = await db.StaffServices.FindAsync([businessId, staff.Id, service.Id], token);
            AuditAction action;
            if (row == null)
            {
                if (change.Operation != AssignmentOperation.Assign) return Fail(CatalogFailure.NotFound);
                db.Add(new StaffService(businessId, staff.Id, service.Id));
                action = AuditAction.Created;
            }
            else if (change.Operation == AssignmentOperation.Disable)
            {
                if (row.DisabledAt != null) return Fail(CatalogFailure.AssignmentAlreadyDisabled);
                if (await Outstanding.AnyAsync(a => a.StaffId == staff.Id && a.ServiceId == service.Id, token))
                    return Fail(CatalogFailure.OutstandingAppointments);
                row.Disable(now);
                action = AuditAction.Disabled;
            }
            else
            {
                if (row.DisabledAt == null) return Fail(CatalogFailure.AssignmentAlreadyActive);
                row.Reactivate();
                action = AuditAction.Reactivated;
            }
            db.Add(new AuditLog(businessId, action, nameof(StaffService), new Dictionary<string, Guid>
                { ["business_id"] = businessId, ["staff_id"] = staff.Id, ["service_id"] = service.Id }, actor, now));
            return new CatalogResult.AssignmentSaved(staff.Id, service.Id);
        }

        private CatalogResult.Saved Record(string target, Guid id, AuditAction action)
        {
            db.Add(new AuditLog(businessId, action, target,
                new Dictionary<string, Guid> { ["business_id"] = businessId, ["id"] = id }, actor, now));
            return new CatalogResult.Saved(id);
        }
    }
}
