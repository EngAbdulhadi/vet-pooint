using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Controllers;

[AutoValidateAntiforgeryToken]
public abstract class AppController : Controller
{
    protected Guid UserId => User.GetUserId() ?? Guid.Empty;
    protected string? Role => User.GetRole();

    protected void FlashOk(string message) => TempData["flash_ok"] = message;
    protected void FlashError(string message) => TempData["flash_err"] = message;

    protected IActionResult Denied(Result result) => result.Failure switch
    {
        Failure.NotFound => NotFound(),
        Failure.Forbidden => Forbid(),
        _ => BadRequest()
    };

    protected string HomeFor(string? role) => role switch
    {
        Roles.Admin => "/Admin",
        Roles.Vet => "/Vet",
        _ => "/Hayvanlarim"
    };

    protected static DateTime? ParseStart(string? value) =>
        DateTime.TryParseExact(value, "yyyyMMddHHmm", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var parsed)
            ? parsed : null;

    protected static string EncodeStart(DateTime utc) => utc.ToString("yyyyMMddHHmm", System.Globalization.CultureInfo.InvariantCulture);
}
