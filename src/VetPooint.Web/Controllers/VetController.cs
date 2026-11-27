using BusinessCore.Domain.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Controllers;

[Authorize(Roles = "Veteriner")]
[Route("Vet")]
public sealed class VetController(AppointmentFacade appointments, ReportService reports, PetService pets) : AppController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(Guid? secili)
    {
        var dash = await reports.DashboardAsync(UserId);
        var selected = secili is { } id ? (await appointments.GetAsync(id, UserId)).Value : dash.Today.FirstOrDefault(a => a.Status == AppointmentStatus.Confirmed)
            ?? dash.Pending.FirstOrDefault();
        return View(new VetPanelVm { Dash = dash, Selected = selected });
    }

    [HttpGet("Randevular")]
    public async Task<IActionResult> Randevular(AppointmentStatus? durum, string? ara, Guid? reddet)
    {
        var all = await appointments.ListAsync(UserId, new AppointmentQuery(Status: durum, Text: ara));
        var pending = await appointments.ListAsync(UserId, new AppointmentQuery(Status: AppointmentStatus.Pending, PageSize: 1));
        var rejecting = reddet is { } id ? all.Items.FirstOrDefault(a => a.Id == id) : null;
        return View("~/Views/Shared/AppointmentList.cshtml", new AppointmentListVm
        {
            Items = all.Items.OrderByDescending(a => a.StartUtc).ToList(), Status = durum, Text = ara, Total = all.Total,
            PendingCount = pending.Total, Rejecting = rejecting
        });
    }

    [HttpGet("Hastalar")]
    public async Task<IActionResult> Hastalar(string? ara)
    {
        var all = await pets.ListAsync(UserId, Role);
        var list = all.Where(p => Ui.Matches(ara, p.Name, p.Breed, p.OwnerName, p.SpeciesLabel)).ToList();
        var summaries = await pets.SummariesAsync(list.Select(p => p.Id));
        return View(new PetsVm { Pets = list.Select(p => new PetCardVm { Pet = p, Summary = summaries[p.Id] }).ToList(), Text = ara, Total = all.Count });
    }

    [HttpPost("Onayla/{id:guid}")]
    public async Task<IActionResult> Onayla(Guid id, int version, string? donus) =>
        await Change(id, AppointmentStatus.Confirmed, version, null, null, "Randevu onaylandı.", donus);

    [HttpPost("Reddet/{id:guid}")]
    public async Task<IActionResult> Reddet(Guid id, int version, string? neden, string? donus) =>
        await Change(id, AppointmentStatus.Rejected, version, neden, null, "Randevu reddedildi.", donus);

    [HttpPost("Tamamla/{id:guid}")]
    public async Task<IActionResult> Tamamla(Guid id, int version, string? notlar, string? donus) =>
        await Change(id, AppointmentStatus.Completed, version, null, notlar, "Muayene tamamlandı olarak işaretlendi.", donus);

    [HttpPost("NotKaydet/{id:guid}")]
    public async Task<IActionResult> NotKaydet(Guid id, string? notlar)
    {
        var result = await appointments.SaveNotesAsync(UserId, id, notlar);
        if (result.Ok) FlashOk("Not kaydedildi."); else FlashError(result.Message ?? "Not kaydedilemedi.");
        return LocalRedirect($"/Vet?secili={id}");
    }

    private async Task<IActionResult> Change(Guid id, AppointmentStatus target, int version, string? reason, string? notes, string ok, string? back)
    {
        var result = await appointments.ChangeStatusAsync(UserId, id, target, version, reason, notes);
        if (result.Ok) FlashOk(ok); else FlashError(result.Message ?? "İşlem yapılamadı.");
        var url = back != null && Url.IsLocalUrl(back) ? back : "/Vet";
        return LocalRedirect(url);
    }
}
