using Microsoft.AspNetCore.Mvc;
using VetPooint.Web.Infrastructure;
using VetPooint.Web.Models;

namespace VetPooint.Web.Controllers.Api;

[ApiController]
[Produces("application/json")]
public abstract class ApiBase : ControllerBase
{
    protected Guid UserId => User.GetUserId() ?? Guid.Empty;
    protected string? Role => User.GetRole();

    protected IActionResult Problem(Result result) => result.Failure switch
    {
        Failure.NotFound => NotFound(new { hata = result.Message }),
        Failure.Forbidden => StatusCode(403, new { hata = result.Message }),
        Failure.Conflict => Conflict(new { hata = result.Message }),
        _ => BadRequest(new { hata = result.Message })
    };

    protected IActionResult Problem<T>(Result<T> result) => Problem(Result.Fail(result.Failure, result.Message ?? ""));

    protected IActionResult Invalid() => BadRequest(new
    {
        hata = "Girilen bilgiler geçersiz.",
        alanlar = ModelState.Where(e => e.Value!.Errors.Count > 0)
            .ToDictionary(e => e.Key, e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray())
    });

    protected static DateTime? ParseStart(string? value) =>
        DateTime.TryParseExact(value, "yyyyMMddHHmm", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var parsed)
            ? parsed : null;
}
