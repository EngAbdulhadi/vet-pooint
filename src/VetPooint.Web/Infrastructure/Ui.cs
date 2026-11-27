using System.Globalization;
using BusinessCore.Domain.Appointments;
using Microsoft.AspNetCore.Html;

namespace VetPooint.Web.Infrastructure;

// Small view helpers shared by all Razor views (icons from the design sprite, badges, formatting).
public static class Ui
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static IHtmlContent Icon(string id, int size = 18, string? style = null) =>
        new HtmlString($"<svg class=\"i\" width=\"{size}\" height=\"{size}\" style=\"{style}\" aria-hidden=\"true\"><use href=\"#{id}\"/></svg>");

    public static string Money(decimal value, string currency = "TRY") =>
        value.ToString("#,0.##", Tr) + (currency == "TRY" ? " ₺" : " " + currency);

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Replace("Dr.", "", StringComparison.OrdinalIgnoreCase).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1 ? parts[0][..1].ToUpper(Tr) : (parts[0][..1] + parts[^1][..1]).ToUpper(Tr);
    }

    public static string StatusText(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Confirmed => "Onaylandı",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Rejected => "Reddedildi",
        _ => "İptal"
    };

    public static IHtmlContent Status(AppointmentStatus s)
    {
        var css = s switch
        {
            AppointmentStatus.Pending => "b-p",
            AppointmentStatus.Confirmed => "b-o",
            AppointmentStatus.Completed => "b-t",
            AppointmentStatus.Rejected => "b-r",
            _ => "b-i"
        };
        return new HtmlString($"<span class=\"bd {css}\">{StatusText(s)}</span>");
    }

    public static string ServiceIcon(string? name, string? category)
    {
        var key = (name ?? "").ToLower(Tr);
        if (key.Contains("aşı")) return "syr";
        if (key.Contains("acil")) return "alr";
        if (key.Contains("diş")) return "tth";
        if (key.Contains("lab")) return "flk";
        if (key.Contains("beslen")) return "lef";
        if (key.Contains("kısır") || key.Contains("tıraş") || key.Contains("bakım")) return "sci";
        return "act";
    }

    public static bool Matches(string? text, params string?[] fields)
    {
        if (string.IsNullOrWhiteSpace(text)) return true;
        var needle = text.Trim().ToLower(Tr);
        return fields.Any(f => f != null && f.ToLower(Tr).Contains(needle));
    }

    public static string Day(DateTime d) => d.ToString("d MMMM dddd", Tr);
    public static string DayShort(DateTime d) => d.ToString("d MMM", Tr);
    public static string DayName(DateOnly d) => d.ToString("ddd", Tr);
    public static string Time(DateTime d) => d.ToString("HH:mm", Tr);
    public static string Phone(string phone) => phone;
    public static string TelHref(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith('0')) digits = "9" + digits;
        return "tel:+" + digits;
    }
    public static string Value(TimeOnly t) => t.ToString("HH:mm");

    public static readonly string[] AvatarColors = ["var(--red)", "var(--ink)", "var(--deep)"];
    public static string Color(int index) => AvatarColors[index % AvatarColors.Length];
}
