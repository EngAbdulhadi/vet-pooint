using BusinessCore.Application.Appointments;
using BusinessCore.Application.Catalog;
using BusinessCore.Application.Memberships;
using BusinessCore.Application.Scheduling;
using BusinessCore.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BusinessCore.Infrastructure.Persistence;

public static class PersistenceRegistration
{
    public static IServiceCollection AddBusinessCorePersistence(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddLogging();
        services.AddScoped(sp => new BusinessSession(sp.GetRequiredService<BusinessCoreDbContext>(),
            Guid.TryParse(configuration["BusinessCore:BusinessId"], out var id) ? id : Guid.Empty, sp.GetRequiredService<TimeProvider>()));
        services.AddScoped<IMembershipManagementService>(sp => new MembershipManagementService(sp.GetRequiredService<IServiceScopeFactory>(),
            configuration["BusinessCore:BusinessId"]));
        services.AddScoped(sp => new CatalogManagementService(sp.GetRequiredService<IServiceScopeFactory>(),
            configuration["BusinessCore:BusinessId"]));
        services.AddScoped<ICustomerManagementService>(sp => sp.GetRequiredService<CatalogManagementService>());
        services.AddScoped<IStaffManagementService>(sp => sp.GetRequiredService<CatalogManagementService>());
        services.AddScoped<IServiceCatalogManagementService>(sp => sp.GetRequiredService<CatalogManagementService>());
        services.AddScoped<IStaffServiceManagementService>(sp => sp.GetRequiredService<CatalogManagementService>());
        services.AddScoped<IBookingService>(sp => new BookingService(sp.GetRequiredService<IServiceScopeFactory>(),
            configuration["BusinessCore:BusinessId"]));
        services.AddScoped<IAppointmentReadService>(sp => new AppointmentReadService(sp.GetRequiredService<IServiceScopeFactory>(),
            configuration["BusinessCore:BusinessId"]));
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<ICalendarManagementService>(sp => new CalendarManagementService(sp.GetRequiredService<IServiceScopeFactory>(),
            configuration["BusinessCore:BusinessId"]));
        services.AddScoped<IAppointmentStatusService>(sp => new AppointmentStatusService(sp.GetRequiredService<IServiceScopeFactory>(),
            configuration["BusinessCore:BusinessId"]));
        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version2;
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = true;
            options.Password.RequiredLength = 12;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<BusinessCoreDbContext>()
        .AddClaimsPrincipalFactory<SessionPrincipalFactory>()
        .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(30));

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-BusinessCore.Session";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = false;
            options.Events.OnValidatePrincipal = BusinessSession.ValidateCookieAsync;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        return services.AddDbContext<BusinessCoreDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("BusinessCore");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Configure ConnectionStrings:BusinessCore to use PostgreSQL.");
            }

            options.UseNpgsql(connectionString);
        });
    }
}
