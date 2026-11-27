using System.Text.Json;
using System.Text.Json.Nodes;
using BusinessCore.Domain.Appointments;
using BusinessCore.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using VetPooint.Web.Controllers.Api;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Mcp;

// Minimal MCP server over HTTP (JSON-RPC 2.0). Every tool goes through the same services as the web app,
// so permissions, ownership checks and conflict detection are identical. Auth: "Authorization: Bearer <api key>".
public sealed class McpHandler(IConfiguration configuration, UserManager<ApplicationUser> users, IClaimsTransformationAccessor roles,
    CatalogQueries catalog, SlotService slots, PetService pets, AppointmentFacade appointments)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    public async Task HandleAsync(HttpContext http)
    {
        JsonNode? request;
        try { request = await JsonNode.ParseAsync(http.Request.Body); }
        catch (JsonException) { await Write(http, 400, Error(null, -32700, "Geçersiz JSON.")); return; }
        if (request is not JsonObject call) { await Write(http, 400, Error(null, -32600, "Geçersiz istek.")); return; }

        var id = call["id"]?.DeepClone();
        var method = call["method"]?.GetValue<string>();
        switch (method)
        {
            case "initialize":
                await Write(http, 200, Ok(id, new JsonObject
                {
                    ["protocolVersion"] = "2025-03-26",
                    ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
                    ["serverInfo"] = new JsonObject { ["name"] = "vet-pooint-mcp", ["version"] = "1.0.0" }
                }));
                return;
            case "notifications/initialized":
                http.Response.StatusCode = 202;
                return;
            case "ping":
                await Write(http, 200, Ok(id, new JsonObject()));
                return;
            case "tools/list":
                await Write(http, 200, Ok(id, new JsonObject { ["tools"] = Tools() }));
                return;
            case "tools/call":
                await CallTool(http, id, call["params"] as JsonObject);
                return;
            default:
                await Write(http, 200, Error(id, -32601, $"Bilinmeyen yöntem: {method}"));
                return;
        }
    }

    private async Task CallTool(HttpContext http, JsonNode? id, JsonObject? p)
    {
        var (user, role) = await AuthenticateAsync(http);
        if (user == null)
        {
            await Write(http, 401, Error(id, -32001, "Geçersiz veya eksik API anahtarı."));
            return;
        }
        var name = p?["name"]?.GetValue<string>();
        var args = p?["arguments"] as JsonObject ?? new JsonObject();
        try
        {
            object? data = name switch
            {
                "hizmetleri_listele" => await catalog.ServicesAsync(),
                "musait_saatleri_getir" => await Slots(args),
                "hayvanlarimi_listele" => await pets.ListAsync(user.Id, role),
                "randevularimi_listele" => (await appointments.ListAsync(user.Id, new AppointmentQuery())).Items,
                "randevu_olustur" => await Book(user.Id, role, args),
                "randevu_iptal_et" => await Cancel(user.Id, args),
                _ => null
            };
            if (data is null) { await Write(http, 200, Error(id, -32602, $"Bilinmeyen araç: {name}")); return; }
            if (data is ToolError failed) { await Write(http, 200, Ok(id, Content(failed.Message, true))); return; }
            await Write(http, 200, Ok(id, Content(JsonSerializer.Serialize(data, Json), false)));
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException or KeyNotFoundException)
        {
            await Write(http, 200, Ok(id, Content("Geçersiz araç parametresi: " + ex.Message, true)));
        }
    }

    private sealed record ToolError(string Message);

    private async Task<object> Slots(JsonObject args)
    {
        var service = Guid.Parse(args["hizmet_id"]!.GetValue<string>());
        var date = DateOnly.Parse(args["tarih"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture);
        Guid? vet = args["hekim_id"] is { } v && !string.IsNullOrEmpty(v.GetValue<string>()) ? Guid.Parse(v.GetValue<string>()) : null;
        var days = await slots.GetDayAsync(service, vet, date);
        return days.Select(d => new
        {
            hekim_id = d.StaffId, hekim = d.StaffName,
            bos_saatler = d.Slots.Where(s => s.Free).Select(s => s.StartUtc.ToString("yyyy-MM-ddTHH:mm:ssZ"))
        });
    }

    private async Task<object> Book(Guid user, string? role, JsonObject args)
    {
        var start = DateTime.Parse(args["baslangic"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
        Guid? member = args["uye_id"] is { } m && !string.IsNullOrEmpty(m.GetValue<string>()) ? Guid.Parse(m.GetValue<string>()) : null;
        var result = await appointments.BookAsync(user, role, member, Guid.Parse(args["hayvan_id"]!.GetValue<string>()),
            Guid.Parse(args["hizmet_id"]!.GetValue<string>()), Guid.Parse(args["hekim_id"]!.GetValue<string>()),
            DateTime.SpecifyKind(start, DateTimeKind.Utc), args["sebep"]?.GetValue<string>());
        if (!result.Ok) return new ToolError(result.Message ?? "Randevu oluşturulamadı.");
        return (await appointments.GetAsync(result.Value, user)).Value!;
    }

    private async Task<object> Cancel(Guid user, JsonObject args)
    {
        var id = Guid.Parse(args["randevu_id"]!.GetValue<string>());
        var current = await appointments.GetAsync(id, user);
        if (!current.Ok) return new ToolError(current.Message ?? "Randevu bulunamadı.");
        var result = await appointments.ChangeStatusAsync(user, id, AppointmentStatus.Cancelled, current.Value!.StatusVersion);
        return result.Ok ? new { randevu_id = id, durum = "Iptal" } : new ToolError(result.Message ?? "Randevu iptal edilemedi.");
    }

    private async Task<(ApplicationUser? User, string? Role)> AuthenticateAsync(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return (null, null);
        var key = header["Bearer ".Length..].Trim();
        var email = configuration.GetSection("Mcp:ApiKeys").GetChildren()
            .FirstOrDefault(c => c["Key"] == key)?["Email"];
        if (string.IsNullOrEmpty(email)) return (null, null);
        var user = await users.FindByEmailAsync(email);
        return user == null ? (null, null) : (user, await roles.RoleOfAsync(user));
    }

    private static JsonArray Tools() =>
    [
        Tool("hizmetleri_listele", "Kliniğin sunduğu hizmetleri, sürelerini ve ücretlerini listeler.", new JsonObject()),
        Tool("musait_saatleri_getir", "Bir hizmet için belirli bir günde hekim bazında boş randevu saatlerini döndürür.",
            Props(("hizmet_id", "Hizmet kimliği (GUID)"), ("tarih", "Gün, yyyy-MM-dd"), ("hekim_id", "İsteğe bağlı hekim kimliği")), "hizmet_id", "tarih"),
        Tool("hayvanlarimi_listele", "Oturum sahibinin erişebildiği evcil hayvanları listeler.", new JsonObject()),
        Tool("randevularimi_listele", "Oturum sahibinin erişebildiği randevuları listeler.", new JsonObject()),
        Tool("randevu_olustur", "YAZMA: Yeni randevu talebi oluşturur (durum: Bekliyor). Çakışma varsa hata döner.",
            Props(("hizmet_id", "Hizmet kimliği"), ("hekim_id", "Hekim kimliği"), ("hayvan_id", "Hayvan kimliği"),
                ("baslangic", "UTC başlangıç, ISO 8601"), ("sebep", "İsteğe bağlı sebep"), ("uye_id", "Yalnızca Admin için üye kimliği")),
            "hizmet_id", "hekim_id", "hayvan_id", "baslangic"),
        Tool("randevu_iptal_et", "YAZMA: Kendi randevusunu iptal eder.", Props(("randevu_id", "Randevu kimliği")), "randevu_id")
    ];

    private static JsonObject Props(params (string Name, string Description)[] fields)
    {
        var props = new JsonObject();
        foreach (var (name, description) in fields)
            props[name] = new JsonObject { ["type"] = "string", ["description"] = description };
        return props;
    }

    private static JsonObject Tool(string name, string description, JsonObject properties, params string[] required) => new()
    {
        ["name"] = name,
        ["description"] = description,
        ["inputSchema"] = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = new JsonArray(required.Select(r => (JsonNode)JsonValue.Create(r)!).ToArray())
        }
    };

    private static JsonObject Content(string text, bool isError) => new()
    {
        ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }),
        ["isError"] = isError
    };

    private static JsonObject Ok(JsonNode? id, JsonNode result) => new() { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result };

    private static JsonObject Error(JsonNode? id, int code, string message) => new()
    {
        ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = new JsonObject { ["code"] = code, ["message"] = message }
    };

    private static async Task Write(HttpContext http, int status, JsonObject body)
    {
        http.Response.StatusCode = status;
        http.Response.ContentType = "application/json";
        await http.Response.WriteAsync(body.ToJsonString());
    }
}
