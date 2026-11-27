using System.ComponentModel.DataAnnotations;
using BusinessCore.Domain.Veterinary;

namespace VetPooint.Web.Models;

public sealed class PetForm
{
    [Required(ErrorMessage = "Hayvanın adını yazın")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = "";

    [Display(Name = "Tür")]
    public PetSpecies Species { get; set; } = PetSpecies.Cat;

    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Display(Name = "Cinsiyet")]
    public PetGender Gender { get; set; } = PetGender.Unknown;

    [Range(0.01, 200, ErrorMessage = "Kilo 0’dan büyük ve 200 kg’dan küçük olmalı")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }

    [StringLength(80, ErrorMessage = "En fazla 80 karakter")]
    [Display(Name = "Renk / ayırt edici özellik")]
    public string? Color { get; set; }

    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public Guid? CustomerId { get; set; }
}

public sealed class VaccineForm
{
    public Guid PetId { get; set; }
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Aşı adını yazın")]
    [StringLength(120, ErrorMessage = "Aşı adı en fazla 120 karakter olabilir")]
    [Display(Name = "Aşı adı")]
    public string VaccineName { get; set; } = "";

    [Required(ErrorMessage = "Uygulama tarihini girin")]
    [DataType(DataType.Date)]
    [Display(Name = "Uygulama tarihi")]
    public DateOnly? AdministeredOn { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki aşı tarihi")]
    public DateOnly? NextDueOn { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir")]
    [Display(Name = "Not")]
    public string? Notes { get; set; }
}

public sealed class LoginForm
{
    [Required(ErrorMessage = "E-posta adresinizi yazın")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin, örneğin ayse@ornek.com")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifrenizi yazın")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class RegisterForm
{
    [Required(ErrorMessage = "Ad soyad yazın")]
    [StringLength(160, ErrorMessage = "Ad soyad en fazla 160 karakter olabilir")]
    [Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "E-posta adresinizi yazın")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin, örneğin ayse@ornek.com")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin")]
    [StringLength(40, ErrorMessage = "Telefon en fazla 40 karakter olabilir")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Şifre belirleyin")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalı")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Şifreyi tekrar yazın")]
    [Compare(nameof(Password), ErrorMessage = "Şifreler aynı değil")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre tekrar")]
    public string ConfirmPassword { get; set; } = "";

    public bool AcceptTerms { get; set; }
}

public sealed class ServiceForm
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Hizmet adını yazın")]
    [StringLength(160, ErrorMessage = "Ad en fazla 160 karakter olabilir")]
    [Display(Name = "Hizmet adı")]
    public string Name { get; set; } = "";

    [Range(5, 240, ErrorMessage = "Süre 5 ile 240 dakika arasında olmalı")]
    [Display(Name = "Süre (dakika)")]
    public int DurationMinutes { get; set; } = 30;

    [Range(0, 1000000, ErrorMessage = "Ücret 0 veya daha büyük olmalı")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [StringLength(300, ErrorMessage = "Açıklama en fazla 300 karakter olabilir")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [StringLength(40, ErrorMessage = "Kategori en fazla 40 karakter olabilir")]
    [Display(Name = "Kategori")]
    public string? Category { get; set; }
}

public sealed class VetForm
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Ad soyad yazın")]
    [StringLength(160, ErrorMessage = "Ad soyad en fazla 160 karakter olabilir")]
    [Display(Name = "Ad soyad")]
    public string Name { get; set; } = "";

    [StringLength(80)]
    [Display(Name = "Ünvan")]
    public string? Title { get; set; }

    [StringLength(120)]
    [Display(Name = "Uzmanlık")]
    public string? Specialty { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(1000)]
    [Display(Name = "Kısa tanıtım")]
    public string? Bio { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin")]
    [Display(Name = "Giriş e-postası")]
    public string? Email { get; set; }

    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalı")]
    [DataType(DataType.Password)]
    [Display(Name = "İlk şifre")]
    public string? Password { get; set; }

    public List<Guid> ServiceIds { get; set; } = [];

    // Working hours per ISO weekday (1 = Monday). Blank = closed.
    public string?[] HoursStart { get; set; } = new string?[7];
    public string?[] HoursEnd { get; set; } = new string?[7];
}

public sealed class ClinicForm
{
    [Required(ErrorMessage = "Klinik adını yazın")]
    [StringLength(160)]
    [Display(Name = "Klinik adı")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Telefon numarasını yazın")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Adresi yazın")]
    [StringLength(300)]
    [Display(Name = "Adres")]
    public string Address { get; set; } = "";

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [StringLength(120)]
    [Display(Name = "Çalışma saatleri (görünen metin)")]
    public string? HoursText { get; set; }

    [StringLength(2000)]
    [Display(Name = "Hakkımızda")]
    public string? About { get; set; }

    public string?[] HoursStart { get; set; } = new string?[7];
    public string?[] HoursEnd { get; set; } = new string?[7];
}

public sealed class BookingForm
{
    public Guid? ServiceId { get; set; }
    public Guid? PetId { get; set; }
    public Guid? StaffId { get; set; }
    public Guid? CustomerId { get; set; }
    public DateOnly? Date { get; set; }
    // UTC start encoded as yyyyMMddHHmm so culture settings cannot shift it.
    public string? Start { get; set; }
    // "staffGuid|yyyyMMddHHmm" from the slot picker (radio).
    public string? Pick { get; set; }
    public Guid? RescheduleId { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir")]
    public string? Reason { get; set; }
}
