using BusinessCore.Domain.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Controllers;

[Authorize(Roles = "Uye,Admin")]
[Route("Randevu")]
public sealed class RandevuController(AppointmentFacade appointments, CatalogQueries catalog, SlotService slotService,
    PetService pets, AdminService admin, ClinicContext clinic) : AppController
{
    [HttpGet("Yeni")]
    public async Task<IActionResult> Yeni(Guid? hizmet, Guid? hayvan, Guid? hekim, Guid? uye, DateOnly? tarih, Guid? degistir)
    {
        if (degistir is { } oldId)
        {
            var old = await appointments.GetAsync(oldId, UserId);
            if (!old.Ok) return Denied(Result.Fail(old.Failure, old.Message ?? ""));
            hizmet ??= old.Value!.ServiceId;
            hayvan ??= old.Value!.PetId;
            hekim ??= old.Value!.StaffId;
            uye ??= old.Value!.CustomerId;
        }

        var isAdmin = Role == Roles.Admin;
        var services = await catalog.ServicesAsync();
        var vetsAll = await catalog.VetsAsync();
        var members = isAdmin ? await admin.MembersAsync() : new List<(Guid Id, string Name, string? Email)>();
        var allPets = await pets.ListAsync(UserId, Role);
        var petList = isAdmin ? allPets.Where(p => uye != null && p.CustomerId == uye).ToList() : allPets;

        var service = services.FirstOrDefault(s => s.Id == hizmet);
        var vets = service == null ? vetsAll : vetsAll.Where(v => v.ServiceIds.Contains(service.Id)).ToList();
        var pet = petList.FirstOrDefault(p => p.Id == hayvan);
        var vet = vets.FirstOrDefault(v => v.Id == hekim);

        var today = DateOnly.FromDateTime(await clinic.NowLocalAsync());
        var date = tarih is { } picked && picked >= today ? picked : today;
        var start = date <= today.AddDays(6) ? today : date;
        var days = Enumerable.Range(0, 7).Select(i => start.AddDays(i)).ToList();
        var slots = service != null && pet != null ? await slotService.GetDayAsync(service.Id, vet?.Id, date) : new List<StaffSlots>();

        return View(new BookingVm
        {
            Services = services, Pets = petList, Vets = vets, Members = members, IsAdmin = isAdmin,
            ServiceId = service?.Id, PetId = pet?.Id, StaffId = vet?.Id, CustomerId = uye, RescheduleId = degistir,
            Date = date, Today = today, Days = days, Slots = slots, Service = service, Pet = pet, Vet = vet
        });
    }

    [HttpPost("Olustur")]
    public async Task<IActionResult> Olustur(BookingForm form)
    {
        if (form.Pick is { } pick && pick.Split('|') is [var staff, var when] && Guid.TryParse(staff, out var pickedStaff))
        {
            form.StaffId = pickedStaff;
            form.Start = when;
        }
        var start = ParseStart(form.Start);
        if (start is null || form.ServiceId is null || form.PetId is null || form.StaffId is null)
        {
            FlashError("Lütfen hizmet, hayvan, hekim ve saat seçin.");
            return Back(form);
        }
        var result = form.RescheduleId is { } oldId
            ? await appointments.RescheduleAsync(UserId, Role, oldId, form.ServiceId.Value, form.StaffId.Value, start.Value, form.Reason)
            : await appointments.BookAsync(UserId, Role, form.CustomerId, form.PetId.Value, form.ServiceId.Value, form.StaffId.Value, start.Value, form.Reason);
        if (!result.Ok)
        {
            FlashError(result.Message ?? "Randevu oluşturulamadı.");
            return Back(form);
        }
        FlashOk(form.RescheduleId == null
            ? "Randevu talebiniz alındı. Hekim onayladığında kesinleşir."
            : "Randevunuz yeni saate taşındı. Hekim onayı bekleniyor.");
        return LocalRedirect(Role == Roles.Admin ? "/Admin/Randevular" : "/Randevu/Randevularim");
    }

    private IActionResult Back(BookingForm form) => RedirectToAction(nameof(Yeni), new
    {
        hizmet = form.ServiceId, hayvan = form.PetId, hekim = form.StaffId, uye = form.CustomerId,
        tarih = form.Date?.ToString("yyyy-MM-dd"), degistir = form.RescheduleId
    });

    [HttpGet("Randevularim")]
    public async Task<IActionResult> Randevularim()
    {
        if (Role == Roles.Admin) return LocalRedirect("/Admin/Randevular");
        var all = await appointments.ListAsync(UserId, new AppointmentQuery());
        var now = DateTime.UtcNow;
        var upcoming = all.Items.Where(a => a.StartUtc > now && a.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed)
            .OrderBy(a => a.StartUtc).ToList();
        var past = all.Items.Where(a => !upcoming.Contains(a)).OrderByDescending(a => a.StartUtc).ToList();
        return View(new MyAppointmentsVm { Upcoming = upcoming, Past = past });
    }

    [HttpPost("Iptal/{id:guid}")]
    public async Task<IActionResult> Iptal(Guid id, int version)
    {
        var result = await appointments.ChangeStatusAsync(UserId, id, AppointmentStatus.Cancelled, version);
        if (result.Ok) FlashOk("Randevu iptal edildi.");
        else FlashError(result.Message ?? "Randevu iptal edilemedi.");
        return LocalRedirect(Role == Roles.Admin ? "/Admin/Randevular" : "/Randevu/Randevularim");
    }

    [HttpGet("Detay/{id:guid}")]
    public async Task<IActionResult> Detay(Guid id)
    {
        var result = await appointments.GetAsync(id, UserId);
        if (!result.Ok) return Denied(Result.Fail(result.Failure, result.Message ?? ""));
        return View(result.Value);
    }
}
