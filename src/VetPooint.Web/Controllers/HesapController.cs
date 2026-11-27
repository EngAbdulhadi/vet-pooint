using BusinessCore.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;
using VetPooint.Web.Services;

namespace VetPooint.Web.Controllers;

[Route("Hesap")]
public sealed class HesapController(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users,
    AccountService accounts, CatalogQueries catalog) : AppController
{
    [HttpGet("Giris")]
    public async Task<IActionResult> Giris(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(HomeFor(Role));
        ViewData["Clinic"] = await catalog.ClinicAsync();
        return View(new LoginForm { ReturnUrl = returnUrl });
    }

    [HttpPost("Giris")]
    public async Task<IActionResult> Giris(LoginForm form)
    {
        ViewData["Clinic"] = await catalog.ClinicAsync();
        if (!ModelState.IsValid) return View(form);
        var result = await signIn.PasswordSignInAsync(form.Email.Trim(), form.Password, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            var user = await users.FindByEmailAsync(form.Email.Trim());
            if (!string.IsNullOrEmpty(form.ReturnUrl) && Url.IsLocalUrl(form.ReturnUrl)) return LocalRedirect(form.ReturnUrl);
            var role = await RoleOfAsync(user);
            return LocalRedirect(HomeFor(role));
        }
        ModelState.AddModelError(nameof(form.Password), result.IsLockedOut
            ? "Çok fazla hatalı deneme. Hesap 15 dakika kilitlendi."
            : "E-posta veya şifre hatalı.");
        return View(form);
    }

    private async Task<string?> RoleOfAsync(ApplicationUser? user)
    {
        if (user == null) return null;
        var principal = await signIn.CreateUserPrincipalAsync(user);
        var transformed = await HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Authentication.IClaimsTransformation>()
            .TransformAsync(principal);
        return transformed.GetRole();
    }

    [HttpGet("Kayit")]
    public async Task<IActionResult> Kayit()
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(HomeFor(Role));
        ViewData["Clinic"] = await catalog.ClinicAsync();
        return View(new RegisterForm());
    }

    [HttpPost("Kayit")]
    public async Task<IActionResult> Kayit(RegisterForm form)
    {
        ViewData["Clinic"] = await catalog.ClinicAsync();
        if (!form.AcceptTerms) ModelState.AddModelError(nameof(form.AcceptTerms), "Devam etmek için KVKK metnini kabul edin");
        if (!ModelState.IsValid) return View(form);
        var created = await accounts.RegisterMemberAsync(form);
        if (!created.Ok)
        {
            ModelState.AddModelError(created.Failure == Failure.Conflict ? nameof(form.Email) : nameof(form.Password), created.Message ?? "Hesap oluşturulamadı.");
            return View(form);
        }
        var user = await users.FindByIdAsync(created.Value.ToString());
        await signIn.SignInAsync(user!, isPersistent: false);
        FlashOk("Hoş geldiniz! Hesabınız oluşturuldu. Şimdi hayvanınızı ekleyebilirsiniz.");
        return LocalRedirect("/Hayvanlarim");
    }

    [HttpPost("Cikis")]
    public async Task<IActionResult> Cikis()
    {
        await signIn.SignOutAsync();
        return LocalRedirect("/");
    }

    [HttpGet("Yetkisiz")]
    public async Task<IActionResult> Yetkisiz()
    {
        ViewData["Clinic"] = await catalog.ClinicAsync();
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
