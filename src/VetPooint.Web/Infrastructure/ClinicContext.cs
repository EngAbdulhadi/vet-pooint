using BusinessCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace VetPooint.Web.Infrastructure;

// Resolves the deployment's single business plus its time zone and currency.
public sealed class ClinicContext(BusinessCoreDbContext db, IConfiguration configuration)
{
    private TimeZoneInfo? zone;
    private string? currency;

    public Guid BusinessId { get; } = Guid.TryParse(configuration["BusinessCore:BusinessId"], out var id) ? id : Guid.Empty;

    public async Task<TimeZoneInfo> GetZoneAsync()
    {
        await LoadAsync();
        return zone!;
    }

    public async Task<string> GetCurrencyAsync()
    {
        await LoadAsync();
        return currency!;
    }

    private async Task LoadAsync()
    {
        if (zone != null) return;
        var settings = await db.BusinessSettings.AsNoTracking().FirstOrDefaultAsync(s => s.BusinessId == BusinessId);
        var zoneId = settings?.TimeZone ?? configuration["Clinic:TimeZone"] ?? "Europe/Istanbul";
        zone = TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var found) ? found : TimeZoneInfo.Utc;
        currency = settings?.Currency ?? configuration["Clinic:Currency"] ?? "TRY";
    }

    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone ?? TimeZoneInfo.Utc);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone ?? TimeZoneInfo.Utc);

    public async Task<DateTime> NowLocalAsync()
    {
        await LoadAsync();
        return ToLocal(DateTime.UtcNow);
    }
}
