using BusinessCore.Domain.Appointments;
using BusinessCore.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Controllers.Api;

public sealed record LoginRequest(string Email, string Password);
public sealed record CreateAppointmentRequest(Guid HizmetId, Guid HekimId, Guid HayvanId, DateTime Baslangic, string? Sebep, Guid? UyeId);
public sealed record RejectRequest(string? Neden);
public sealed record CompleteRequest(string? Notlar);
public sealed record VersionRequest(int Surum);
public sealed record AsiRequest(string AsiAdi, DateOnly UygulamaTarihi, DateOnly? SonrakiTarih, string? Not);

// Cookie-based session shared with the MVC pages.
[Route("api/auth")]
public sealed class AuthApiController(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users,
    AccountService accounts, IClaimsTransformationAccessor roleAccessor) : ApiBase
{
    [HttpPost("giris")]
    public async Task<IActionResult> Giris([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { hata = "E-posta ve şifre gerekli." });
        var result = await signIn.PasswordSignInAsync(request.Email.Trim(), request.Password, false, true);
        if (!result.Succeeded) return Unauthorized(new { hata = "E-posta veya şifre hatalı." });
        var user = await users.FindByEmailAsync(request.Email.Trim());
        var role = await roleAccessor.RoleOfAsync(user!);
        return Ok(new { id = user!.Id, eposta = user.Email, rol = role });
    }

    [HttpPost("kayit")]
    public async Task<IActionResult> Kayit([FromBody] RegisterForm form)
    {
        if (!ModelState.IsValid) return Invalid();
        var result = await accounts.RegisterMemberAsync(form);
        return result.Ok ? Created("/api/auth/ben", new { id = result.Value, rol = Roles.Member }) : Problem(result);
    }

    [HttpPost("cikis")]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    [HttpGet("ben")]
    [Authorize]
    public IActionResult Ben() => Ok(new { id = UserId, ad = User.DisplayName(), rol = Role });
}

public interface IClaimsTransformationAccessor
{
    Task<string?> RoleOfAsync(ApplicationUser user);
}

public sealed class ClaimsTransformationAccessor(SignInManager<ApplicationUser> signIn,
    Microsoft.AspNetCore.Authentication.IClaimsTransformation transformation) : IClaimsTransformationAccessor
{
    public async Task<string?> RoleOfAsync(ApplicationUser user)
    {
        var principal = await signIn.CreateUserPrincipalAsync(user);
        return (await transformation.TransformAsync(principal)).GetRole();
    }
}

[Route("api/hizmetler")]
public sealed class HizmetlerApiController(CatalogQueries catalog, AdminService admin) : ApiBase
{
    [HttpGet]
    public async Task<IActionResult> Liste() => Ok(await catalog.ServicesAsync());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id) =>
        await catalog.ServiceAsync(id) is { } s ? Ok(s) : NotFound(new { hata = "Hizmet bulunamadı." });

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Olustur([FromBody] ServiceForm form)
    {
        if (!ModelState.IsValid) return Invalid();
        form.Id = null;
        var result = await admin.SaveServiceAsync(UserId, form);
        return result.Ok ? CreatedAtAction(nameof(Getir), new { id = result.Value }, await catalog.ServiceAsync(result.Value)) : Problem(result);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Guncelle(Guid id, [FromBody] ServiceForm form)
    {
        if (!ModelState.IsValid) return Invalid();
        if (await catalog.ServiceAsync(id) == null) return NotFound(new { hata = "Hizmet bulunamadı." });
        form.Id = id;
        var result = await admin.SaveServiceAsync(UserId, form);
        return result.Ok ? Ok(await catalog.ServiceAsync(id)) : Problem(result);
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Sil(Guid id)
    {
        if (await catalog.ServiceAsync(id) == null) return NotFound(new { hata = "Hizmet bulunamadı." });
        var result = await admin.ArchiveServiceAsync(UserId, id);
        return result.Ok ? NoContent() : Problem(result);
    }
}

[Route("api/veterinerler")]
public sealed class VeterinerlerApiController(CatalogQueries catalog, AccountService accounts, AdminService admin) : ApiBase
{
    [HttpGet]
    public async Task<IActionResult> Liste([FromQuery] Guid? hizmetId)
    {
        var vets = await catalog.VetsAsync();
        return Ok(hizmetId is { } id ? vets.Where(v => v.ServiceIds.Contains(id)) : vets);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id) =>
        await catalog.VetAsync(id) is { } v ? Ok(v) : NotFound(new { hata = "Veteriner bulunamadı." });

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Olustur([FromBody] VetForm form)
    {
        if (!ModelState.IsValid) return Invalid();
        var created = await accounts.CreateVetAsync(form);
        if (!created.Ok) return Problem(created);
        await admin.SyncVetServicesAsync(UserId, created.Value, form.ServiceIds);
        return CreatedAtAction(nameof(Getir), new { id = created.Value }, await catalog.VetAsync(created.Value));
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Guncelle(Guid id, [FromBody] VetForm form)
    {
        if (!ModelState.IsValid) return Invalid();
        var saved = await accounts.SaveVetProfileAsync(id, form);
        if (!saved.Ok) return Problem(saved);
        await admin.SyncVetServicesAsync(UserId, id, form.ServiceIds);
        return Ok(await catalog.VetAsync(id));
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Sil(Guid id)
    {
        if (await catalog.VetAsync(id) == null) return NotFound(new { hata = "Veteriner bulunamadı." });
        var result = await admin.ArchiveVetAsync(UserId, id);
        return result.Ok ? NoContent() : Problem(result);
    }
}

[Route("api/hayvanlar"), Authorize]
public sealed class HayvanlarApiController(PetService pets) : ApiBase
{
    [HttpGet]
    public async Task<IActionResult> Liste() => Ok(await pets.ListAsync(UserId, Role));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id)
    {
        var result = await pets.GetAsync(id, UserId, Role);
        return result.Ok ? Ok(result.Value) : Problem(result);
    }

    [HttpPost, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Olustur([FromBody] PetForm form)
    {
        if (!ModelState.IsValid) return Invalid();
        var result = await pets.CreateAsync(UserId, Role, form);
        if (!result.Ok) return Problem(result);
        return CreatedAtAction(nameof(Getir), new { id = result.Value }, (await pets.GetAsync(result.Value, UserId, Role)).Value);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = "Uye")]
    public async Task<IActionResult> Guncelle(Guid id, [FromBody] PetForm form)
    {
        if (!ModelState.IsValid) return Invalid();
        var result = await pets.UpdateAsync(UserId, Role, id, form);
        return result.Ok ? Ok((await pets.GetAsync(id, UserId, Role)).Value) : Problem(result);
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Sil(Guid id)
    {
        var result = await pets.ArchiveAsync(UserId, Role, id);
        return result.Ok ? NoContent() : Problem(result);
    }

    [HttpGet("{id:guid}/asilar")]
    public async Task<IActionResult> Asilar(Guid id)
    {
        var pet = await pets.GetAsync(id, UserId, Role);
        return pet.Ok ? Ok(await pets.VaccinesAsync(id)) : Problem(pet);
    }

    [HttpPost("{id:guid}/asilar"), Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiEkle(Guid id, [FromBody] AsiRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.AsiAdi)) return BadRequest(new { hata = "Aşı adı gerekli." });
        if (request.SonrakiTarih is { } next && next < request.UygulamaTarihi)
            return BadRequest(new { hata = "Sonraki tarih uygulama tarihinden önce olamaz." });
        var result = await pets.AddVaccineAsync(UserId, Role, id, new VaccineForm
        {
            PetId = id, VaccineName = request.AsiAdi, AdministeredOn = request.UygulamaTarihi, NextDueOn = request.SonrakiTarih, Notes = request.Not
        });
        return result.Ok ? Created($"/api/hayvanlar/{id}/asilar", await pets.GetVaccineAsync(result.Value)) : Problem(result);
    }

    [HttpDelete("asilar/{asiId:guid}"), Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiSil(Guid asiId)
    {
        var result = await pets.DeleteVaccineAsync(UserId, Role, asiId);
        return result.Ok ? NoContent() : Problem(result);
    }
}

[Route("api/randevular"), Authorize]
public sealed class RandevularApiController(AppointmentFacade appointments, SlotService slots, CatalogQueries catalog) : ApiBase
{
    [HttpGet]
    public async Task<IActionResult> Liste([FromQuery] AppointmentStatus? durum, [FromQuery] string? ara)
    {
        var result = await appointments.ListAsync(UserId, new AppointmentQuery(Status: durum, Text: ara));
        return Ok(new { toplam = result.Total, ogeler = result.Items });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Getir(Guid id)
    {
        var result = await appointments.GetAsync(id, UserId);
        return result.Ok ? Ok(result.Value) : Problem(result);
    }

    // Free slots for a service on a day: GET /api/randevular/musait?hizmetId=..&tarih=2026-12-01[&hekimId=..]
    [HttpGet("musait"), AllowAnonymous]
    public async Task<IActionResult> Musait([FromQuery] Guid hizmetId, [FromQuery] DateOnly tarih, [FromQuery] Guid? hekimId)
    {
        if (await catalog.ServiceAsync(hizmetId) == null) return NotFound(new { hata = "Hizmet bulunamadı." });
        var result = await slots.GetDayAsync(hizmetId, hekimId, tarih);
        return Ok(result.Select(s => new
        {
            hekimId = s.StaffId, hekim = s.StaffName,
            saatler = s.Slots.Where(x => x.Free).Select(x => new { baslangic = x.StartUtc, yerel = x.StartLocal })
        }));
    }

    [HttpPost, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Olustur([FromBody] CreateAppointmentRequest request)
    {
        if (request.Baslangic == default) return BadRequest(new { hata = "Başlangıç zamanı gerekli." });
        var start = DateTime.SpecifyKind(request.Baslangic.ToUniversalTime(), DateTimeKind.Utc);
        var result = await appointments.BookAsync(UserId, Role, request.UyeId, request.HayvanId, request.HizmetId, request.HekimId, start, request.Sebep);
        if (!result.Ok) return Problem(result);
        var created = await appointments.GetAsync(result.Value, UserId);
        return CreatedAtAction(nameof(Getir), new { id = result.Value }, created.Value);
    }

    [HttpPut("{id:guid}/onayla"), Authorize(Roles = "Admin,Veteriner")]
    public Task<IActionResult> Onayla(Guid id, [FromBody] VersionRequest request) => Change(id, AppointmentStatus.Confirmed, request.Surum, null, null);

    [HttpPut("{id:guid}/reddet"), Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Reddet(Guid id, [FromBody] RejectRequest request)
    {
        var current = await appointments.GetAsync(id, UserId);
        if (!current.Ok) return Problem(Result.Fail(current.Failure, current.Message ?? ""));
        return await Change(id, AppointmentStatus.Rejected, current.Value!.StatusVersion, request.Neden, null);
    }

    [HttpPut("{id:guid}/tamamla"), Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Tamamla(Guid id, [FromBody] CompleteRequest request)
    {
        var current = await appointments.GetAsync(id, UserId);
        if (!current.Ok) return Problem(Result.Fail(current.Failure, current.Message ?? ""));
        return await Change(id, AppointmentStatus.Completed, current.Value!.StatusVersion, null, request.Notlar);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Iptal(Guid id)
    {
        var current = await appointments.GetAsync(id, UserId);
        if (!current.Ok) return Problem(Result.Fail(current.Failure, current.Message ?? ""));
        var result = await appointments.ChangeStatusAsync(UserId, id, AppointmentStatus.Cancelled, current.Value!.StatusVersion);
        return result.Ok ? NoContent() : Problem(result);
    }

    private async Task<IActionResult> Change(Guid id, AppointmentStatus target, int version, string? reason, string? notes)
    {
        var current = await appointments.GetAsync(id, UserId);
        if (!current.Ok) return Problem(Result.Fail(current.Failure, current.Message ?? ""));
        var result = await appointments.ChangeStatusAsync(UserId, id, target, version == 0 ? current.Value!.StatusVersion : version, reason, notes);
        if (!result.Ok) return Problem(result);
        return Ok((await appointments.GetAsync(id, UserId)).Value);
    }
}

[Route("api/raporlar"), Authorize(Roles = "Admin")]
public sealed class RaporlarApiController(ReportService reports) : ApiBase
{
    [HttpGet("hizmetler")]
    public async Task<IActionResult> Hizmetler([FromQuery] int? yil, [FromQuery] int? ay)
    {
        var (from, to, local) = await reports.MonthRangeAsync(yil, ay);
        return Ok(new { donem = local.ToString("yyyy-MM"), satirlar = await reports.ByServiceAsync(from, to) });
    }
}
