using BusinessCore.Domain.Appointments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Controllers;

[Authorize]
[Route("Hayvanlarim")]
public sealed class HayvanlarimController(PetService pets, AppointmentFacade appointments, CatalogQueries catalog) : AppController
{
    [HttpGet("")]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Index(Guid? sil)
    {
        var list = await pets.ListAsync(UserId, Role);
        var summaries = await pets.SummariesAsync(list.Select(p => p.Id));
        return View(new PetsVm
        {
            Pets = list.Select(p => new PetCardVm { Pet = p, Summary = summaries[p.Id] }).ToList(),
            ConfirmDelete = sil
        });
    }

    [HttpPost("Ekle")]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Ekle([Bind(Prefix = "NewPet")] PetForm form)
    {
        if (!ModelState.IsValid)
        {
            var list = await pets.ListAsync(UserId, Role);
            var summaries = await pets.SummariesAsync(list.Select(p => p.Id));
            return View("Index", new PetsVm
            {
                Pets = list.Select(p => new PetCardVm { Pet = p, Summary = summaries[p.Id] }).ToList(),
                NewPet = form
            });
        }
        var result = await pets.CreateAsync(UserId, Role, form);
        if (!result.Ok) { FlashError(result.Message ?? "Hayvan eklenemedi."); return LocalRedirect("/Hayvanlarim"); }
        FlashOk($"{form.Name} eklendi.");
        return LocalRedirect("/Hayvanlarim");
    }

    [HttpGet("Duzenle/{id:guid}")]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Duzenle(Guid id)
    {
        var pet = await pets.GetAsync(id, UserId, Role);
        if (!pet.Ok) return Denied(Result.Fail(pet.Failure, pet.Message ?? ""));
        var p = pet.Value!;
        return View("Form", new PetFormVm
        {
            PetId = id,
            Form = new PetForm
            {
                Name = p.Name, Species = Enum.Parse<BusinessCore.Domain.Veterinary.PetSpecies>(p.Species), Breed = p.Breed,
                BirthDate = p.BirthDate, Gender = p.Gender switch
                {
                    "Erkek" => BusinessCore.Domain.Veterinary.PetGender.Male,
                    "Dişi" => BusinessCore.Domain.Veterinary.PetGender.Female,
                    _ => BusinessCore.Domain.Veterinary.PetGender.Unknown
                },
                WeightKg = p.WeightKg, Color = p.Color, Notes = p.Notes
            }
        });
    }

    [HttpPost("Duzenle/{id:guid}")]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Duzenle(Guid id, [Bind(Prefix = "Form")] PetForm form)
    {
        if (!ModelState.IsValid) return View("Form", new PetFormVm { PetId = id, Form = form });
        var result = await pets.UpdateAsync(UserId, Role, id, form);
        if (!result.Ok)
        {
            if (result.Failure is Failure.Invalid)
            {
                ModelState.AddModelError("", result.Message ?? "Kayıt geçersiz.");
                return View("Form", new PetFormVm { PetId = id, Form = form });
            }
            return Denied(result);
        }
        FlashOk("Hayvan bilgileri güncellendi.");
        return LocalRedirect($"/Hayvanlarim/Detay/{id}");
    }

    [HttpPost("Sil/{id:guid}")]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Sil(Guid id)
    {
        var result = await pets.ArchiveAsync(UserId, Role, id);
        if (result.Ok) FlashOk("Hayvan silindi.");
        else FlashError(result.Message ?? "Hayvan silinemedi.");
        return LocalRedirect("/Hayvanlarim");
    }

    // Visible to the owner, the treating vet, and admins; everyone else receives 403.
    [HttpGet("Detay/{id:guid}")]
    public async Task<IActionResult> Detay(Guid id)
    {
        var pet = await pets.GetAsync(id, UserId, Role);
        if (!pet.Ok) return Denied(Result.Fail(pet.Failure, pet.Message ?? ""));
        var vaccines = await pets.VaccinesAsync(id);
        var summary = (await pets.SummariesAsync([id]))[id];
        var all = await appointments.ListAsync(UserId, new AppointmentQuery());
        var mine = all.Items.Where(a => a.PetId == id).ToList();
        var next = mine.Where(a => a.StartUtc > DateTime.UtcNow && a.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed)
            .OrderBy(a => a.StartUtc).FirstOrDefault();
        var note = mine.Where(a => a.Status == AppointmentStatus.Completed && !string.IsNullOrWhiteSpace(a.VetNotes))
            .OrderByDescending(a => a.StartUtc).FirstOrDefault();
        var back = Role switch { Roles.Admin => "/Admin/Hayvanlar", Roles.Vet => "/Vet/Hastalar", _ => "/Hayvanlarim" };
        return View(new PetDetailVm
        {
            Pet = pet.Value!, Vaccines = vaccines, Summary = summary, Next = next, LastNote = note,
            CanEdit = Role == Roles.Member, CanAddVaccine = Role is Roles.Admin or Roles.Vet,
            VaccineForm = new VaccineForm { PetId = id }, BackUrl = back
        });
    }

    [HttpPost("AsiEkle")]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiEkle(VaccineForm form)
    {
        if (form.NextDueOn is { } next && form.AdministeredOn is { } given && next < given)
            ModelState.AddModelError(nameof(form.NextDueOn), "Sonraki tarih uygulama tarihinden önce olamaz");
        if (!ModelState.IsValid)
        {
            FlashError(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return LocalRedirect($"/Hayvanlarim/Detay/{form.PetId}");
        }
        var result = await pets.AddVaccineAsync(UserId, Role, form.PetId, form);
        if (result.Ok) FlashOk("Aşı kaydı eklendi.");
        else FlashError(result.Message ?? "Aşı kaydı eklenemedi.");
        return LocalRedirect($"/Hayvanlarim/Detay/{form.PetId}");
    }

    [HttpPost("AsiSil/{id:guid}")]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> AsiSil(Guid id, Guid petId)
    {
        var result = await pets.DeleteVaccineAsync(UserId, Role, id);
        if (result.Ok) FlashOk("Aşı kaydı silindi.");
        else FlashError(result.Message ?? "Aşı kaydı silinemedi.");
        return LocalRedirect($"/Hayvanlarim/Detay/{petId}");
    }
}
