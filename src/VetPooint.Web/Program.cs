using System.Text.Json.Serialization;
using BusinessCore.Application.Identity;
using BusinessCore.Infrastructure.Identity;
using BusinessCore.Infrastructure.Persistence;
using BusinessCore.Infrastructure.Provisioning;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Mcp;
using VetPooint.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHttpContextAccessor();
builder.Services.AddOpenApi();

// BusinessCore: database, Identity, booking / status / availability / catalog services.
builder.Services.AddBusinessCorePersistence(builder.Configuration);
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IClaimsTransformation, RoleClaimsTransformation>();

// Product password rule (shown on the sign-up form): 8+ characters with a lowercase letter, an uppercase letter and a digit.
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/Yetkisiz";
    options.LogoutPath = "/Hesap/Cikis";
    options.Cookie.Name = "VetPooint.Session";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddScoped<ClinicContext>();
builder.Services.AddScoped<CatalogQueries>();
builder.Services.AddScoped<SlotService>();
builder.Services.AddScoped<AppointmentFacade>();
builder.Services.AddScoped<PetService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<DemoSeeder>();
builder.Services.AddScoped<McpHandler>();
builder.Services.AddScoped<VetPooint.Web.Controllers.Api.IClaimsTransformationAccessor, VetPooint.Web.Controllers.Api.ClaimsTransformationAccessor>();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
    await db.Database.MigrateAsync();
    if (app.Configuration.GetValue<bool>("Seed:Demo"))
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync();
}

var turkish = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkish),
    SupportedCultures = [turkish],
    SupportedUICultures = [turkish]
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseExceptionHandler("/Home/Hata");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseMiddleware<VetPooint.Web.Localization.EnglishMiddleware>();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/Dil/{code}", (string code, string? r, HttpContext context) =>
{
    context.Response.Cookies.Append(VetPooint.Web.Localization.EnglishMiddleware.CookieName, code == "en" ? "en" : "tr", new CookieOptions
    {
        Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax, Secure = context.Request.IsHttps
    });
    var target = !string.IsNullOrEmpty(r) && r.StartsWith('/') && !r.StartsWith("//") && !r.StartsWith("/\\") ? r : "/";
    return Results.LocalRedirect(target);
});

app.MapControllers();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapPost("/mcp", (HttpContext context, McpHandler handler) => handler.HandleAsync(context));

app.Run();

public partial class Program;
