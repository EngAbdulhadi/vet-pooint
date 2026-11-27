using System.Data;
using System.Data.Common;
using System.Linq.Expressions;
using BusinessCore.Application.Appointments;
using BusinessCore.Domain.Appointments;
using BusinessCore.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BusinessCore.Infrastructure.Persistence;

internal sealed class AppointmentReadService(IServiceScopeFactory scopes, string? deploymentBusinessId) : IAppointmentReadService
{
    private static readonly Expression<Func<Appointment, AppointmentRecord>> Projection = a => new AppointmentRecord(
        a.Id, a.CustomerId, a.StaffId, a.ServiceId, a.StartsAt, a.EndsAt, a.CreatedAt,
        a.Status, a.StatusVersion, a.DurationMinutes, a.Price, a.Currency, a.BookingTimeZone);

    public Task<AppointmentReadResult> GetAsync(Guid id, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default) =>
        ReadAsync(authenticatedActorUserId, async (query, token) =>
        {
            var appointment = await query.Where(a => a.Id == id).Select(Projection).SingleOrDefaultAsync(token);
            return appointment == null
                ? new AppointmentReadResult.Failed(AppointmentReadFailure.NotFound)
                : new AppointmentReadResult.Found(appointment);
        }, cancellationToken);

    public Task<AppointmentReadResult> ListAsync(AppointmentFilter filter, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default)
    {
        if (filter.Page is < 1 or > 10000 || filter.PageSize is < 1 or > 100
            || filter.Status is { } status && !Enum.IsDefined(status)
            || filter.CustomerId == Guid.Empty || filter.StaffId == Guid.Empty || filter.ServiceId == Guid.Empty
            || !ValidInstant(filter.FromUtc) || !ValidInstant(filter.ToUtc)
            || filter.FromUtc.HasValue && filter.ToUtc.HasValue && filter.FromUtc >= filter.ToUtc)
            return Task.FromResult<AppointmentReadResult>(new AppointmentReadResult.Failed(AppointmentReadFailure.InvalidFilter));

        return ReadAsync(authenticatedActorUserId, async (query, token) =>
        {
            if (filter.Status is { } byStatus) query = query.Where(a => a.Status == byStatus);
            if (filter.CustomerId is { } customer) query = query.Where(a => a.CustomerId == customer);
            if (filter.StaffId is { } staff) query = query.Where(a => a.StaffId == staff);
            if (filter.ServiceId is { } service) query = query.Where(a => a.ServiceId == service);
            if (filter.FromUtc is { } from) query = query.Where(a => a.StartsAt >= from);
            if (filter.ToUtc is { } to) query = query.Where(a => a.StartsAt < to);
            var total = await query.CountAsync(token);
            var rows = await query.OrderBy(a => a.StartsAt).ThenBy(a => a.Id)
                .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize)
                .Select(Projection).ToListAsync(token);
            return new AppointmentReadResult.Listed(rows, total);
        }, cancellationToken);
    }

    private static bool ValidInstant(DateTime? value) => !value.HasValue ||
        value.Value.Kind == DateTimeKind.Utc && value.Value != DateTime.MinValue && value.Value != DateTime.MaxValue;

    private async Task<AppointmentReadResult> ReadAsync(Guid actorId,
        Func<IQueryable<Appointment>, CancellationToken, Task<AppointmentReadResult>> read, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Guid.TryParse(deploymentBusinessId, out var businessId) || businessId == Guid.Empty)
            return new AppointmentReadResult.Failed(AppointmentReadFailure.BusinessNotConfigured);
        if (actorId == Guid.Empty) return new AppointmentReadResult.Failed(AppointmentReadFailure.Forbidden);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
            if (await AppointmentAccess.LockBusinessAsync(db, businessId, token) != true)
                return new AppointmentReadResult.Failed(AppointmentReadFailure.BusinessUnavailable);
            var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
            var grants = await AppointmentAccess.ReadPermissionsAsync(db, businessId, actorId, now, token);
            var manage = grants.Contains(BookingPermissions.Manage);
            var assigned = grants.Contains(BookingPermissions.ManageAssigned);
            var own = grants.Contains(BookingPermissions.Self) || grants.Contains(BookingPermissions.CancelSelf);
            if (!manage && !assigned && !own)
                return new AppointmentReadResult.Failed(AppointmentReadFailure.Forbidden);
            var query = db.Appointments.AsNoTracking().Where(a => a.BusinessId == businessId);
            if (!manage)
                query = query.Where(a =>
                    assigned && db.StaffMembers.Any(s => s.BusinessId == a.BusinessId && s.Id == a.StaffId
                        && s.UserId == actorId && s.ArchivedAt == null)
                    || own && db.Customers.Any(c => c.BusinessId == a.BusinessId && c.Id == a.CustomerId
                        && c.UserId == actorId && c.ArchivedAt == null));
            var result = await read(query, token);
            await tx.CommitAsync(token);
            return result;
        }
        catch (Exception ex) when (ex is DbException or DbUpdateException)
        {
            scope.ServiceProvider.GetRequiredService<ILogger<AppointmentReadService>>()
                .LogError("Appointment read failed ({ErrorType}, SQLSTATE {SqlState}).",
                    ex.GetType().Name, (ex.GetBaseException() as DbException)?.SqlState);
            return new AppointmentReadResult.Failed(AppointmentReadFailure.StorageFailure);
        }
    }
}
