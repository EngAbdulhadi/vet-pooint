using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Controllers;

public sealed class HomeController(CatalogQueries catalog, SlotService slots, ClinicContext clinic) : AppController
{
    public async Task<IActionResult> Index(Guid? hizmet)
    {
        var services = await catalog.ServicesAsync();
        var vets = await catalog.VetsAsync();
        var service = services.FirstOrDefault(s => s.Id == hizmet) ?? services.FirstOrDefault(s => s.Name == "Muayene") ?? services.FirstOrDefault();
        var today = DateOnly.FromDateTime(await clinic.NowLocalAsync());
        DateOnly? date = null;
        var grid = new List<StaffSlots>();
        if (service != null)
        {
            // First day within a week that still has a free slot for this service.
            for (var i = 0; i < 7; i++)
            {
                var day = today.AddDays(i);
                var found = await slots.GetDayAsync(service.Id, null, day);
                if (found.Any(f => f.Slots.Any(s => s.Free)))
                {
                    date = day;
                    grid = found;
                    break;
                }
            }
        }
        return View(new HomeVm { Clinic = await catalog.ClinicAsync(), Vets = vets, Services = services, Service = service, Date = date, Slots = grid });
    }

    public async Task<IActionResult> Hizmetler(string? kategori)
    {
        var all = await catalog.ServicesAsync();
        var categories = all.Select(s => s.Category).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!).Distinct().OrderBy(c => c).ToList();
        var shown = string.IsNullOrWhiteSpace(kategori) ? all : all.Where(s => s.Category == kategori).ToList();
        return View(new ServicesVm { Services = shown, Categories = categories, Category = kategori });
    }

    public async Task<IActionResult> Hata()
    {
        ViewData["Clinic"] = await catalog.ClinicAsync();
        return View();
    }
}
