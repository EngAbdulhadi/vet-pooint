using BusinessCore.Application.Appointments;
using BusinessCore.Application.Catalog;
using BusinessCore.Application.Scheduling;

namespace VetPooint.Web.Models;

// Turkish messages for the failure codes BusinessCore reports.
public static class Messages
{
    public static string Describe(AvailabilityStatus status) => status switch
    {
        AvailabilityStatus.StartNotInFuture => "Geçmiş bir saat seçilemez.",
        AvailabilityStatus.OutsideBusinessHours => "Klinik bu saatte kapalı.",
        AvailabilityStatus.OutsideStaffHours => "Hekim bu saatte çalışmıyor.",
        AvailabilityStatus.BusinessClosure => "Klinik bu tarihte kapalı.",
        AvailabilityStatus.StaffAbsence => "Hekim bu tarihte izinli.",
        AvailabilityStatus.AppointmentConflict => "Bu saat, hekimin başka bir randevusuyla çakışıyor. Lütfen başka bir saat seçin.",
        AvailabilityStatus.StaffNotQualified => "Bu hekim seçilen hizmeti vermiyor.",
        AvailabilityStatus.ServiceInactive or AvailabilityStatus.ServiceMissing => "Hizmet bulunamadı.",
        AvailabilityStatus.StaffInactive or AvailabilityStatus.StaffMissing => "Hekim bulunamadı.",
        _ => "Bu saat seçilemez."
    };

    public static (Failure, string) Describe(BookingResult.Failed failed) => failed.Reason switch
    {
        BookingFailure.Forbidden => (Failure.Forbidden, "Bu işlem için yetkiniz yok."),
        BookingFailure.CustomerUnavailable => (Failure.Invalid, "Üye kaydı bulunamadı."),
        BookingFailure.AppointmentConflict => (Failure.Conflict, Describe(AvailabilityStatus.AppointmentConflict)),
        BookingFailure.Unavailable when failed.Availability is { } a =>
            (a == AvailabilityStatus.AppointmentConflict ? Failure.Conflict : Failure.Invalid, Describe(a)),
        _ => (Failure.Invalid, "Randevu oluşturulamadı.")
    };

    public static (Failure, string) Describe(AppointmentStatusFailure reason) => reason switch
    {
        AppointmentStatusFailure.Forbidden => (Failure.Forbidden, "Bu randevu üzerinde işlem yapma yetkiniz yok."),
        AppointmentStatusFailure.NotFound => (Failure.NotFound, "Randevu bulunamadı."),
        AppointmentStatusFailure.VersionConflict => (Failure.Conflict, "Randevu bu sırada başkası tarafından değiştirildi. Sayfayı yenileyin."),
        AppointmentStatusFailure.InvalidTransition => (Failure.Conflict, "Randevunun mevcut durumu bu işleme izin vermiyor."),
        AppointmentStatusFailure.OutsideTimeWindow => (Failure.Conflict, "Bu işlem şu an için zaman kurallarına uymuyor (geçmiş randevu onaylanamaz/iptal edilemez; gelecekteki randevu tamamlanamaz)."),
        _ => (Failure.Invalid, "İşlem tamamlanamadı.")
    };

    public static string Describe(CatalogFailure reason) => reason switch
    {
        CatalogFailure.Forbidden => "Bu işlem için yetkiniz yok.",
        CatalogFailure.InvalidInput => "Girilen bilgiler geçersiz.",
        CatalogFailure.NotFound => "Kayıt bulunamadı.",
        CatalogFailure.Archived => "Kayıt arşivlenmiş.",
        CatalogFailure.OutstandingAppointments => "Bekleyen veya onaylı randevuları olduğu için silinemez.",
        CatalogFailure.DuplicateServiceName => "Bu isimde bir hizmet zaten var.",
        CatalogFailure.AssignmentAlreadyActive => "Hizmet zaten atanmış.",
        CatalogFailure.AssignmentAlreadyDisabled => "Atama zaten kapalı.",
        _ => "İşlem tamamlanamadı."
    };

    public static string Describe(CalendarFailure reason) => reason switch
    {
        CalendarFailure.Forbidden => "Bu işlem için yetkiniz yok.",
        CalendarFailure.InvalidInput => "Çalışma saatleri geçersiz.",
        CalendarFailure.WorkingHoursOverlap => "Aynı gün için çalışma saatleri çakışıyor.",
        CalendarFailure.AppointmentConflict => "Bu değişiklik mevcut randevularla çakışıyor.",
        CalendarFailure.StaffUnavailable => "Hekim kullanılamıyor.",
        _ => "Çalışma saatleri kaydedilemedi."
    };
}
