using BusinessCore.Domain.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Controllers;

[Authorize(Roles = "Admin")]
[Route("Admin")]
public sealed class AdminController(AppointmentFacade appointments, ReportService reports, CatalogQueries catalog,
    AdminService admin, AccountService accounts, PetService pets, ClinicContext clinicContext) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index() => View(new VetPanelVm { Dash = await reports.DashboardAsync(UserId) });

    // ---------- Appointments
    [HttpGet("Randevular")]
    public async Task<IActionResult> Randevular(AppointmentStatus? durum, string? ara, Guid? reddet)
    {
        var all = await appointments.ListAsync(UserId, new AppointmentQuery(Status: durum, Text: ara));
        var pending = await appointments.ListAsync(UserId, new AppointmentQuery(Status: AppointmentStatus.Pending, PageSize: 1));
        return View("~/Views/Shared/AppointmentList.cshtml", new AppointmentListVm
        {
            Items = all.Items.OrderByDescending(a => a.StartUtc).ToList(), Status = durum, Text = ara, Total = all.Total,
            PendingCount = pending.Total, Rejecting = reddet is { } id ? all.Items.FirstOrDefault(a => a.Id == id) : null
        });
    }

    [HttpPost("Onayla/{id:guid}")]
    public Task<IActionResult> Onayla(Guid id, int version) => Change(id, AppointmentStatus.Confirmed, version, null, "Randevu onaylandı.");

    [HttpPost("Reddet/{id:guid}")]
    public Task<IActionResult> Reddet(Guid id, int version, string? neden) => Change(id, AppointmentStatus.Rejected, version, neden, "Randevu reddedildi.");

    [HttpPost("Tamamla/{id:guid}")]
    public Task<IActionResult> Tamamla(Guid id, int version) => Change(id, AppointmentStatus.Completed, version, null, "Randevu tamamlandı.");

    [HttpPost("Iptal/{id:guid}")]
    public Task<IActionResult> Iptal(Guid id, int version) => Change(id, AppointmentStatus.Cancelled, version, null, "Randevu iptal edildi.");

    private async Task<IActionResult> Change(Guid id, AppointmentStatus target, int version, string? reason, string ok)
    {
        var result = await appointments.ChangeStatusAsync(UserId, id, target, version, reason);
        if (result.Ok) FlashOk(ok); else FlashError(result.Message ?? "İşlem yapılamadı.");
        return LocalRedirect("/Admin/Randevular");
    }

    // ---------- Vets
    [HttpGet("Veterinerler")]
    public async Task<IActionResult> Veterinerler() => View(new VetListVm { Vets = await catalog.VetsAsync() });

    [HttpGet("Veterinerler/Yeni")]
    public async Task<IActionResult> VeterinerYeni() => View("VeterinerDuzenle", new VetEditVm { IsNew = true, Services = await catalog.ServicesAsync() });

    [HttpGet("Veterinerler/Duzenle/{id:guid}")]
    public async Task<IActionResult> VeterinerDuzenle(Guid id)
    {
        var vet = await catalog.VetAsync(id);
        if (vet == null) return NotFound();
        var (start, end) = await admin.GetHoursAsync(UserId, id);
        return View(new VetEditVm
        {
            Services = await catalog.ServicesAsync(),
            Form = new VetForm
            {
                Id = id, Name = vet.Name, Title = vet.Title, Specialty = vet.Specialty, Phone = vet.Phone, Bio = vet.Bio,
                Email = vet.Email, ServiceIds = vet.ServiceIds.ToList(), HoursStart = start, HoursEnd = end
            }
        });
    }

    [HttpPost("Veterinerler/Kaydet")]
    public async Task<IActionResult> VeterinerKaydet([Bind(Prefix = "Form")] VetForm form)
    {
        var isNew = form.Id is null;
        if (isNew && string.IsNullOrWhiteSpace(form.Email)) ModelState.AddModelError("Form.Email", "Giriş e-postası gerekli");
        if (isNew && string.IsNullOrWhiteSpace(form.Password)) ModelState.AddModelError("Form.Password", "İlk şifre gerekli");
        if (!ModelState.IsValid) return View("VeterinerDuzenle", new VetEditVm { Form = form, IsNew = isNew, Services = await catalog.ServicesAsync() });

        Guid staffId;
        if (isNew)
        {
            var created = await accounts.CreateVetAsync(form);
            if (!created.Ok) return await Fail(form, isNew, created.Message);
            staffId = created.Value;
        }
        else
        {
            staffId = form.Id!.Value;
            var saved = await accounts.SaveVetProfileAsync(staffId, form);
            if (!saved.Ok) return await Fail(form, isNew, saved.Message);
        }
        var synced = await admin.SyncVetServicesAsync(UserId, staffId, form.ServiceIds);
        if (!synced.Ok) return await Fail(form, isNew, synced.Message);
        var hours = await admin.SaveHoursAsync(UserId, staffId, form.HoursStart, form.HoursEnd);
        if (!hours.Ok) return await Fail(form, isNew, hours.Message);
        FlashOk(isNew ? "Veteriner eklendi." : "Veteriner bilgileri güncellendi.");
        return LocalRedirect("/Admin/Veterinerler");
    }

    private async Task<IActionResult> Fail(VetForm form, bool isNew, string? message)
    {
        ModelState.AddModelError("", message ?? "Kayıt yapılamadı.");
        return View("VeterinerDuzenle", new VetEditVm { Form = form, IsNew = isNew, Services = await catalog.ServicesAsync() });
    }

    [HttpPost("Veterinerler/Sil/{id:guid}")]
    public async Task<IActionResult> VeterinerSil(Guid id)
    {
        var result = await admin.ArchiveVetAsync(UserId, id);
        if (result.Ok) FlashOk("Veteriner silindi."); else FlashError(result.Message ?? "Veteriner silinemedi.");
        return LocalRedirect("/Admin/Veterinerler");
    }

    // ---------- Services
    [HttpGet("Hizmetler")]
    public async Task<IActionResult> Hizmetler(Guid? duzenle)
    {
        var all = await catalog.ServicesAsync();
        var editing = all.FirstOrDefault(s => s.Id == duzenle);
        return View(new ServicesAdminVm
        {
            Services = all, Editing = editing != null,
            Form = editing == null ? new ServiceForm() : new ServiceForm
            {
                Id = editing.Id, Name = editing.Name, DurationMinutes = editing.DurationMinutes, Price = editing.Price,
                Description = editing.Description, Category = editing.Category
            }
        });
    }

    [HttpPost("Hizmetler/Kaydet")]
    public async Task<IActionResult> HizmetKaydet([Bind(Prefix = "Form")] ServiceForm form)
    {
        if (!ModelState.IsValid)
            return View("Hizmetler", new ServicesAdminVm { Services = await catalog.ServicesAsync(), Form = form, Editing = form.Id != null });
        var result = await admin.SaveServiceAsync(UserId, form);
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Message ?? "Hizmet kaydedilemedi.");
            return View("Hizmetler", new ServicesAdminVm { Services = await catalog.ServicesAsync(), Form = form, Editing = form.Id != null });
        }
        FlashOk(form.Id == null ? "Hizmet eklendi." : "Hizmet güncellendi.");
        return LocalRedirect("/Admin/Hizmetler");
    }

    [HttpPost("Hizmetler/Sil/{id:guid}")]
    public async Task<IActionResult> HizmetSil(Guid id)
    {
        var result = await admin.ArchiveServiceAsync(UserId, id);
        if (result.Ok) FlashOk("Hizmet silindi."); else FlashError(result.Message ?? "Hizmet silinemedi.");
        return LocalRedirect("/Admin/Hizmetler");
    }

    // ---------- Pets & vaccinations
    [HttpGet("Hayvanlar")]
    public async Task<IActionResult> Hayvanlar(Guid? secili, Guid? asiDuzenle, string? ara)
    {
        var all = await pets.ListAsync(UserId, Role);
        var summaries = await pets.SummariesAsync(all.Select(p => p.Id));
        var selected = all.FirstOrDefault(p => p.Id == secili) ?? all.FirstOrDefault();
        var vaccines = selected == null ? new List<VaccinationDto>() : await pets.VaccinesAsync(selected.Id);
        var form = new VaccineForm { PetId = selected?.Id ?? Guid.Empty };
        if (asiDuzenle is { } vid && vaccines.FirstOrDefault(v => v.Id == vid) is { } v)
            form = new VaccineForm { Id = v.Id, PetId = v.PetId, VaccineName = v.VaccineName, AdministeredOn = v.AdministeredOn, NextDueOn = v.NextDueOn, Notes = v.Notes };
        return View(new PetsAdminVm
        {
            Text = ara, Pets = all.Where(p => Ui.Matches(ara, p.Name, p.Breed, p.OwnerName, p.SpeciesLabel)).ToList(), LastVaccine = summaries.ToDictionary(k => k.Key, k => k.Value.Text), Selected = selected, Vaccines = vaccines, Form = form
        });
    }

    [HttpPost("Hayvanlar/Asi")]
    public async Task<IActionResult> AsiKaydet(VaccineForm form)
    {
        if (form.NextDueOn is { } next && form.AdministeredOn is { } given && next < given)
            ModelState.AddModelError(nameof(form.NextDueOn), "Sonraki tarih uygulama tarihinden önce olamaz");
        if (!ModelState.IsValid)
        {
            FlashError(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return LocalRedirect($"/Admin/Hayvanlar?secili={form.PetId}");
        }
        Result result;
        if (form.Id is { } id) result = await pets.UpdateVaccineAsync(UserId, Role, id, form);
        else
        {
            var added = await pets.AddVaccineAsync(UserId, Role, form.PetId, form);
            result = added.Ok ? Result.Success : Result.Fail(added.Failure, added.Message ?? "Kayıt yapılamadı.");
        }
        if (result.Ok) FlashOk(form.Id == null ? "Aşı kaydı eklendi." : "Aşı kaydı güncellendi.");
        else FlashError(result.Message ?? "Aşı kaydı kaydedilemedi.");
        return LocalRedirect($"/Admin/Hayvanlar?secili={form.PetId}");
    }

    [HttpPost("Hayvanlar/AsiSil/{id:guid}")]
    public async Task<IActionResult> AsiSil(Guid id, Guid petId)
    {
        var result = await pets.DeleteVaccineAsync(UserId, Role, id);
        if (result.Ok) FlashOk("Aşı kaydı silindi."); else FlashError(result.Message ?? "Silinemedi.");
        return LocalRedirect($"/Admin/Hayvanlar?secili={petId}");
    }

    [HttpPost("Hayvanlar/Sil/{id:guid}")]
    public async Task<IActionResult> HayvanSil(Guid id)
    {
        var result = await pets.ArchiveAsync(UserId, Role, id);
        if (result.Ok) FlashOk("Hayvan silindi."); else FlashError(result.Message ?? "Silinemedi.");
        return LocalRedirect("/Admin/Hayvanlar");
    }

    // ---------- Clinic profile + business hours
    [HttpGet("Klinik")]
    public async Task<IActionResult> Klinik()
    {
        var c = await catalog.ClinicAsync();
        var (start, end) = await admin.GetHoursAsync(UserId, null);
        return View(new ClinicVm
        {
            Clinic = c,
            Form = new ClinicForm { Name = c.Name, Phone = c.Phone, Address = c.Address, Email = c.Email, HoursText = c.HoursText, About = c.About, HoursStart = start, HoursEnd = end }
        });
    }

    [HttpPost("Klinik")]
    public async Task<IActionResult> Klinik([Bind(Prefix = "Form")] ClinicForm form)
    {
        if (!ModelState.IsValid) return View(new ClinicVm { Form = form, Clinic = await catalog.ClinicAsync() });
        var saved = await admin.SaveClinicAsync(form);
        var hours = saved.Ok ? await admin.SaveHoursAsync(UserId, null, form.HoursStart, form.HoursEnd) : saved;
        if (!hours.Ok)
        {
            ModelState.AddModelError("", hours.Message ?? "Kaydedilemedi.");
            return View(new ClinicVm { Form = form, Clinic = await catalog.ClinicAsync() });
        }
        FlashOk("Klinik bilgileri kaydedildi.");
        return LocalRedirect("/Admin/Klinik");
    }

    // ---------- Reports (LINQ GroupBy)
    [HttpGet("Raporlar")]
    public async Task<IActionResult> Raporlar(int? yil, int? ay)
    {
        var (from, to, local) = await reports.MonthRangeAsync(yil, ay);
        return View(new ReportVm { Rows = await reports.ByServiceAsync(from, to), Month = local });
    }
}
