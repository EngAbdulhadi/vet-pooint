using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace VetPooint.Web.Localization;

// The UI text is authored in Turkish. For English requests the rendered HTML is translated
// here: text nodes and a few attributes are looked up in a phrase table (whole-word, longest first).
public static class Translator
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Short words that are only translated when they are the entire text node.
    private static readonly Dictionary<string, string> Exact = new()
    {
        ["No"] = "No.", ["Not"] = "Note", ["Ara"] = "Search", ["Ad"] = "Name", ["Saat"] = "Time", ["Tarih"] = "Date", ["Sil"] = "Delete",
        ["Boş"] = "Free", ["Dolu"] = "Booked", ["Seçili"] = "Selected", ["Özet"] = "Summary", ["Ekle"] = "Add",
        ["Hakkımızda"] = "About us", ["Panel"] = "Dashboard", ["Giriş"] = "Sign in", ["Çıkış"] = "Sign out",
        ["Paz"] = "Sun", ["Pzt"] = "Mon", ["Sal"] = "Tue", ["Çar"] = "Wed", ["Per"] = "Thu", ["Cum"] = "Fri", ["Cmt"] = "Sat",
        ["Pazartesi"] = "Monday", ["Salı"] = "Tuesday", ["Çarşamba"] = "Wednesday", ["Perşembe"] = "Thursday", ["Cuma"] = "Friday", ["Cumartesi"] = "Saturday", ["Pazar"] = "Sunday"
    };

    private static readonly Dictionary<string, string> Phrases = new()
    {
        // ---- statuses & actions
        ["Bekliyor"] = "Pending", ["Onaylandı"] = "Confirmed", ["Tamamlandı"] = "Completed", ["Reddedildi"] = "Rejected", ["İptal"] = "Cancelled",
        ["Onayla"] = "Approve", ["Reddet"] = "Reject", ["Tamamla"] = "Complete", ["İptal et"] = "Cancel", ["Detay"] = "Details",
        ["Tümü"] = "All", ["Tümünü yönet"] = "Manage all", ["Kaydet"] = "Save", ["Vazgeç"] = "Discard", ["Düzenle"] = "Edit",
        ["Temizle"] = "Clear", ["Evet, sil"] = "Yes, delete", ["Geri"] = "Back", ["← Geri"] = "← Back",
        ["Dosyayı aç"] = "Open file", ["Dosya"] = "File", ["Aşılar"] = "Vaccines", ["Ana sayfa"] = "Home", ["Ana sayfaya dön"] = "Back to home",
        ["Randevu al"] = "Book appointment", ["Randevularıma dön"] = "Back to my appointments", ["Yeni randevu"] = "New appointment",
        ["Giriş yap"] = "Sign in", ["Çıkış yap"] = "Sign out", ["Üye ol"] = "Sign up", ["Ücretsiz üye ol"] = "Sign up for free",
        ["Hesap oluştur"] = "Create account", ["Panele git"] = "Go to dashboard", ["Siteyi görüntüle"] = "View website",
        ["Bizi arayın"] = "Call us", ["Hemen ara"] = "Call now", ["Onunla randevu al"] = "Book with this vet",
        ["Boş saatleri gör"] = "See free times", ["Fiyat ve süre"] = "Price and duration", ["Saat seç"] = "Choose a time",
        ["Saati değiştir"] = "Change time", ["Randevu saatini değiştir"] = "Change appointment time", ["Reddi kaydet"] = "Save rejection",
        ["Yeni hayvan ekle"] = "Add new pet", ["Hayvan ekle"] = "Add pet", ["Hayvanı kaydet"] = "Save pet", ["Hayvanı düzenle"] = "Edit pet",
        ["Aşı kaydı ekle"] = "Add vaccine record", ["Aşı kaydını düzenle"] = "Edit vaccine record", ["Aşı kaydını kaydet"] = "Save vaccine record",
        ["Notu kaydet"] = "Save note", ["Muayeneyi tamamla"] = "Complete examination", ["Yeni hizmet"] = "New service",
        ["Hizmeti düzenle"] = "Edit service", ["Yeni veteriner"] = "New veterinarian", ["Veteriner düzenle"] = "Edit veterinarian",
        ["← Önceki ay"] = "← Previous month", ["Sonraki ay →"] = "Next month →", ["Randevu talebini gönder"] = "Send appointment request",
        ["Yeni saati kaydet"] = "Save new time", ["İçeriğe geç"] = "Skip to content", ["Menü"] = "Menu", ["Panel menüsü"] = "Dashboard menu",
        ["Randevu al"] = "Book appointment", ["Randevu"] = "Appointment", ["Randevular"] = "Appointments", ["Randevularım"] = "My appointments",
        ["Hayvanlarım"] = "My pets", ["Hastalarım"] = "My patients", ["Bugünüm"] = "My day", ["Veterinerler"] = "Veterinarians",
        ["Hizmetler"] = "Services", ["Hayvanlar"] = "Pets", ["Hayvanlar ve aşılar"] = "Pets and vaccines", ["Klinik tanımı"] = "Clinic profile",
        ["Raporlar"] = "Reports", ["Hekimler"] = "Our vets", ["İletişim"] = "Contact", ["Çıkış"] = "Sign out", ["Giriş"] = "Sign in",

        // ---- table headers (upper-case variants are generated)
        ["Hayvan"] = "Pet", ["Tür · ırk"] = "Species · breed", ["Sahibi"] = "Owner", ["Yaş"] = "Age", ["Aşı durumu"] = "Vaccine status",
        ["İşlemler"] = "Actions", ["Aşı"] = "Vaccine", ["Uygulama"] = "Given on", ["Sonraki"] = "Next due", ["Hekim"] = "Vet",
        ["Hizmet"] = "Service", ["Kategori"] = "Category", ["Süre"] = "Duration", ["Ücret"] = "Fee", ["Açıklama"] = "Description",
        ["Hayvan · sahibi"] = "Pet · owner", ["Durum"] = "Status", ["Randevu sayısı"] = "Appointments", ["Toplam ciro"] = "Total revenue",
        ["Yöntem"] = "Method", ["Uç nokta"] = "Endpoint", ["Yetki"] = "Access", ["Durum kodları"] = "Status codes",

        // ---- roles, species, misc labels
        ["Rol:"] = "Role:", ["Üye"] = "Member", ["Yönetici"] = "Admin", ["Veteriner"] = "Veterinarian", ["Veteriner Hekim"] = "Veterinarian", ["Bakım Uzmanı"] = "Grooming specialist",
        ["Köpek"] = "Dog", ["Kedi"] = "Cat", ["Kuş"] = "Bird", ["Tavşan"] = "Rabbit", ["Diğer"] = "Other",
        ["Belirtilmedi"] = "Not specified", ["Erkek"] = "Male", ["Dişi"] = "Female", ["Tür"] = "Species", ["Irk"] = "Breed", ["Cinsiyet"] = "Gender",
        ["Doğum tarihi"] = "Birth date", ["Kilo (kg)"] = "Weight (kg)", ["Renk"] = "Color", ["Renk / ayırt edici özellik"] = "Color / distinguishing marks",
        ["Adı"] = "Name", ["Ad soyad"] = "Full name", ["Ünvan"] = "Title", ["Uzmanlık"] = "Specialty", ["Kısa tanıtım"] = "Short bio",
        ["Giriş e-postası"] = "Login email", ["İlk şifre"] = "Initial password", ["E-posta"] = "Email", ["Telefon"] = "Phone", ["Adres"] = "Address",
        ["Şifre"] = "Password", ["Şifre tekrar"] = "Confirm password", ["Notlar"] = "Notes", ["Hizmet adı"] = "Service name",
        ["Süre (dakika)"] = "Duration (minutes)", ["Ücret (₺)"] = "Fee (₺)", ["Aşı adı"] = "Vaccine name", ["Uygulama tarihi"] = "Date given",
        ["Sonraki aşı tarihi"] = "Next vaccine date", ["Aşı kaydı"] = "Vaccine record", ["Aşı geçmişi"] = "Vaccine history", ["Aşı kayıtları"] = "Vaccine records",
        ["Klinik adı"] = "Clinic name", ["Çalışma saatleri (görünen metin)"] = "Working hours (display text)", ["Çalışma saatleri"] = "Working hours",
        ["Klinik çalışma saatleri"] = "Clinic working hours", ["Web sitesinde görünüşü"] = "How it looks on the website", ["Hafta içi 09:00 – 18:00"] = "Weekdays 09:00 – 18:00",
        ["Verdiği hizmetler"] = "Services provided", ["Üye"] = "Member", ["Uygulayan:"] = "Given by:", ["· Sonraki:"] = "· Next:",
        ["açılış"] = "opening", ["kapanış"] = "closing", ["başlangıç"] = "start", ["bitiş"] = "end", ["Pazartesi"] = "Monday", ["Salı"] = "Tuesday", ["Çarşamba"] = "Wednesday",
        ["Perşembe"] = "Thursday", ["Cuma"] = "Friday", ["Cumartesi"] = "Saturday", ["Pazar"] = "Sunday",
        ["Ocak"] = "January", ["Şubat"] = "February", ["Mart"] = "March", ["Nisan"] = "April", ["Mayıs"] = "May", ["Haziran"] = "June", ["Temmuz"] = "July",
        ["Ağustos"] = "August", ["Eylül"] = "September", ["Ekim"] = "October", ["Kasım"] = "November", ["Aralık"] = "December",
        ["dakika"] = "minutes", ["dk"] = "min", ["kg"] = "kg", ["Yaş bilinmiyor"] = "Age unknown", ["· Doğum"] = "· Born",

        // ---- page titles & subtitles
        ["Hastalarım"] = "My patients", ["Randevu aldığınız hayvanların dosyaları."] = "Files of the pets booked with you.",
        ["Henüz hastanız yok."] = "You have no patients yet.", ["Aramanızla eşleşen hasta yok."] = "No patients match your search.",
        ["Aramanızla eşleşen hayvan yok."] = "No pets match your search.", ["Hayvan, tür, ırk veya sahip ara"] = "Search by pet, species, breed or owner",
        ["Hayvan, sahip veya hekim ara"] = "Search by pet, owner or vet",
        ["Tüm üyelerin hayvanları. Aşı kaydını veteriner ya da admin ekler."] = "All members' pets. Vaccine records are added by a vet or admin.",
        ["Henüz aşı kaydı yok."] = "No vaccine records yet.", ["Aşı kaydı yok"] = "No vaccine records", ["Aşıları güncel"] = "Vaccines up to date",
        ["Aşısı gecikmiş:"] = "Vaccine overdue:", ["Sıradaki aşı"] = "Next vaccine", ["Hatırlatma gerekiyor"] = "Reminder needed",
        ["Randevular"] = "Appointments", ["Randevu “Bekliyor” olarak oluşur; Admin ya da ilgili veteriner onaylar veya reddeder."] = "An appointment starts as “Pending”; the admin or the vet approves or rejects it.",
        ["Bu filtreyle eşleşen randevu yok."] = "No appointments match this filter.", ["kayıt gösteriliyor (toplam"] = "records shown (total",
        ["Ret nedeni"] = "Rejection reason", ["Ret nedeni yazın (zorunlu)"] = "Write a rejection reason (required)", ["· Reddetme nedeni"] = "· Rejection reason",
        ["Ret nedeni:"] = "Rejection reason:", ["Not:"] = "Note:", ["Hekim:"] = "Vet:", ["· Sahibi:"] = "· Owner:", ["· Ücret:"] = "· Fee:",
        ["Randevu iptal edilsin mi?"] = "Cancel this appointment?", ["Aşı kaydı silinsin mi?"] = "Delete this vaccine record?", ["silinsin mi?"] = "be deleted?",
        ["silinsin mi? Hesabı kapatılır."] = "be deleted? Their account will be closed.",
        ["Klinik özeti: bugünkü işler, bekleyen onaylar ve son bir haftanın yoğunluğu."] = "Clinic overview: today's work, pending approvals and the last week's activity.",
        ["Bugünkü randevu"] = "Appointments today", ["Kayıtlı üye"] = "Registered members", ["Son 7 günde randevu"] = "Appointments in the last 7 days",
        ["Günlük toplam (iptal ve reddedilenler hariç). Bugün koyu kırmızı."] = "Daily total (excluding cancelled and rejected). Today is dark red.",
        ["Onay bekleyenler"] = "Awaiting approval", ["Onay bekleyen randevu yok."] = "No appointments awaiting approval.", ["Bugünün randevuları"] = "Today's appointments",
        ["Bugün için randevu yok."] = "No appointments today.", ["Bugünün programı"] = "Today's schedule", ["Bugün randevunuz yok."] = "You have no appointments today.",
        ["Kararlarınızı bekleyen randevular ve günün programı. Sadece sizin randevularınızı görürsünüz."] = "Appointments waiting for your decision and today's schedule. You only see your own appointments.",
        ["Sıradaki"] = "Up next", ["Muayene notu"] = "Examination note", ["Sahibinin notu:"] = "Owner's note:", ["Bulgular, tanı, tedavi…"] = "Findings, diagnosis, treatment…",
        ["Klinik adı kurulumda belirlenir."] = "The clinic name is set during setup.",
        ["Randevu saatleri bu aralıklar ve hekimin kendi saatleriyle sınırlanır. Boş gün = kapalı."] = "Appointment times are limited to these ranges and to each vet's own hours. Empty day = closed.",
        ["Klinik bilgileri hem web sitesinde hem randevu kurallarında kullanılır."] = "Clinic details are used on the website and in the appointment rules.",
        ["Hizmete göre randevu sayısı"] = "Appointments by service", ["Bu ay için tamamlanmış randevu yok."] = "No completed appointments this month.",
        ["LINQ sorgusu"] = "LINQ query", ["Uç nokta: GET /api/raporlar/hizmetler · yalnızca Admin"] = "Endpoint: GET /api/raporlar/hizmetler · Admin only",
        ["· hizmet bazında randevu sayısı ve ciro."] = "· appointments and revenue per service.",
        ["Ad, süre ve ücret tanımları."] = "Name, duration and fee definitions.",
        ["Süre, randevu çakışma kontrolünde kullanılır. Randevu oluşturulurken ücret ve süre randevuya kopyalanır; sonradan fiyat değişse eski randevular değişmez."] = "The duration is used for overlap checks. The fee and duration are copied onto the appointment when it is created; later price changes do not affect existing appointments.",
        ["Hekim kayıtları ve verdikleri hizmetler."] = "Vet records and the services they provide.", ["Hizmet atanmamış"] = "No services assigned",
        ["En az 8 karakter; büyük/küçük harf ve rakam."] = "At least 8 characters; upper and lower case letters and a digit.",
        ["Boş bırakılan gün kapalı sayılır. Saat biçimi SS:dd (örn. 09:00)."] = "A day left empty counts as closed. Time format HH:mm (e.g. 09:00).",
        ["Hesap ‘Veteriner’ rolüyle oluşturulur; hekim yalnızca kendi randevularını görür."] = "The account is created with the ‘Veterinarian’ role; a vet only sees their own appointments.",
        ["Her hayvanın ayrı bir dosyası var. Sadece sizin hayvanlarınızı görürsünüz."] = "Every pet has its own file. You only see your own pets.",
        ["Henüz hayvan eklemediniz. Aşağıdaki formdan ilk hayvanınızı ekleyin."] = "You have not added a pet yet. Add your first pet with the form below.",
        ["Henüz hayvan eklemediniz."] = "You have not added a pet yet.",
        ["Hayvan listenizden kaldırılır. Bu işlem geri alınamaz."] = "The pet is removed from your list. This cannot be undone.",
        ["Yaklaşan randevu"] = "Upcoming appointment", ["Yaklaşan randevu yok."] = "No upcoming appointment.", ["Son muayene notu"] = "Latest examination note",
        ["Yaklaşan"] = "Upcoming", ["Geçmiş"] = "Past", ["Yaklaşan randevunuz yok."] = "You have no upcoming appointments.",
        ["Randevularınızın durumunu buradan izleyin. İptal etmek için “İptal et”e basın."] = "Follow the status of your appointments here. Press “Cancel” to cancel one.",
        ["Başka bir üyenin randevu numarasını adres satırına yazsanız bile açılmaz; sistem 403 yanıtı verir."] = "Even if you type another member's appointment number in the address bar it will not open; the system answers 403.",
        ["Randevu bilgisi"] = "Appointment details",

        // ---- booking page
        ["1. Hizmet"] = "1. Service", ["2. Hayvan"] = "2. Pet", ["3. Hekim"] = "3. Vet", ["Fark etmez"] = "No preference", ["Ne zaman uygun?"] = "When suits you?",
        ["Yalnızca süreye sığan saatler seçilebilir."] = "Only times that fit the duration can be selected.", ["Bu hizmeti veren hekim bulunamadı."] = "No vet provides this service.",
        ["Bu gün boş saat kalmadı"] = "No free times left on this day", ["Yukarıdan başka bir gün seçin."] = "Pick another day above.",
        ["Not (isteğe bağlı)"] = "Note (optional)", ["Örn. İştahsızlık, aşı kontrolü…"] = "E.g. loss of appetite, vaccine check…", ["Saat ve hekim"] = "Time and vet",
        ["Saat seçin"] = "Pick a time", ["Talebiniz “Bekliyor” durumuna düşer; hekim onayından sonra kesinleşir."] = "Your request becomes “Pending” and is final once the vet approves.",
        ["Önce bir üye seçin; üyenin kayıtlı hayvanı olmalı."] = "Select a member first; the member must have a registered pet.", ["Üye:"] = "Member:",

        // ---- auth
        ["Randevularınıza ve hayvanlarınızın kayıtlarına ulaşın."] = "Access your appointments and your pets' records.", ["Hesabınız yok mu?"] = "Don't have an account?",
        ["Demo hesapları (yalnızca geliştirme)"] = "Demo accounts (development only)", ["Admin:"] = "Admin:", ["Veteriner:"] = "Veterinarian:", ["Üye:"] = "Member:", ["Şifre:"] = "Password:",
        ["Tekrar hoş geldiniz."] = "Welcome back.", ["Hayvanlarınızın aşı takvimi ve randevuları sizi bekliyor."] = "Your pets' vaccine schedule and appointments are waiting for you.",
        ["Hesap açın, hayvanlarınızı ekleyin ve randevu alın. Rolünüz otomatik olarak “Üye” olur."] = "Create an account, add your pets and book appointments. Your role automatically becomes “Member”.",
        ["En az 8 karakter; büyük harf, küçük harf ve rakam içermeli."] = "At least 8 characters, with an upper case letter, a lower case letter and a digit.",
        ["KVKK aydınlatma metnini okudum ve kabul ediyorum."] = "I have read and accept the data protection notice (KVKK).", ["Zaten üye misiniz?"] = "Already a member?",
        ["Patinin dosyası burada başlar."] = "Your pet's file starts here.", ["Kayıt olun; aşı geçmişi, muayene notları ve randevular tek hesapta."] = "Sign up; vaccine history, examination notes and appointments in one account.",
        ["Erişim yok"] = "No access", ["Bu sayfaya erişim yetkiniz yok"] = "You do not have access to this page", ["Yalnızca kendi hayvanlarınızı ve randevularınızı görebilirsiniz."] = "You can only see your own pets and appointments.",
        ["403 – Erişim reddedildi. Aradığınız kayıt başka bir hesaba ait."] = "403 – Access denied. The record you are looking for belongs to another account.",
        ["Bir sorun oluştu"] = "Something went wrong", ["İsteğiniz tamamlanamadı. Ana sayfaya dönüp tekrar deneyin; sorun sürerse kliniği arayın."] = "Your request could not be completed. Go back to the home page and try again; if the problem continues, call the clinic.",

        // ---- public site
        ["Patili dostunuz güvenli ellerde."] = "Your furry friend is in safe hands.",
        ["Adapazarı’nda kedi ve köpekler için muayene, aşı, cerrahi ve bakım. Randevunuzu telefonla uğraşmadan, boş saatleri görerek ayırın."] = "Examinations, vaccines, surgery and grooming for cats and dogs in Adapazarı. Book without phone calls, by seeing the free times.",
        ["Hızlı randevu"] = "Quick booking", ["Hizmeti seçin, boş saati görün."] = "Choose a service, see the free times.", ["Randevunuz hekim onayından sonra kesinleşir."] = "Your appointment is final after the vet approves it.",
        ["Hangi hekim ne zaman boş?"] = "Which vet is free when?", ["Telefonda sıra beklemeyin. Gri saatler dolu, açık olanlar sizin için ayrılabilir."] = "No waiting on the phone. Grey times are taken; the open ones can be reserved for you.",
        ["Bu hafta için boş saat görünmüyor. Lütfen bizi arayın:"] = "No free times are visible this week. Please call us:", ["Bu hafta boş saat yok"] = "No free times this week",
        ["Kapıdan girdikleri andan taburcu olana kadar."] = "From the moment they walk in until they go home.", ["Her patinin kendi dosyası var."] = "Every paw has its own file.",
        ["Üye olun, hayvanlarınızı ekleyin. Aşı geçmişi, muayene notları ve randevular tek yerde durur; hekim de aynı kayda bakar."] = "Sign up and add your pets. Vaccine history, examination notes and appointments stay in one place, and the vet reads the same record.",
        ["Aşı tarihi yaklaşınca hesabınızda görünür"] = "Shown in your account when a vaccine is due", ["Birden fazla hayvan, her biri için ayrı kayıt"] = "Several pets, a separate record for each",
        ["Randevunuzu istediğiniz zaman iptal edin"] = "Cancel your appointment any time", ["Tanıdık bir yüz, aynı hekim."] = "A familiar face, the same vet.", ["Kapımız size açık."] = "Our door is open to you.",
        ["VET POOINT logosu"] = "VET POOINT logo", ["Her hizmetin süresi ve ücreti açık. Randevu alırken ücret ve süre değişmez."] = "The duration and fee of every service are clear. They do not change once you book.",
        ["Bu kategoride hizmet yok."] = "There are no services in this category.",
        ["Süre, randevu çakışması kontrolünde kullanılır: 30 dakikalık bir muayene, hekimin o aralıktaki diğer randevusuyla çakışamaz."] = "The duration is used in the overlap check: a 30-minute examination cannot overlap another appointment of the same vet.",

        // ---- technical pages
        ["REST API"] = "REST API", ["Uç noktalar, yetkiler ve durum kodları."] = "Endpoints, permissions and status codes.", ["MCP sunucusu"] = "MCP server", ["Araçlar ve örnek çağrılar."] = "Tools and example calls.",
        ["Veri modeli"] = "Data model", ["Teknik dokümantasyon"] = "Technical documentation", ["Veri modeli, REST API ve MCP sunucusunun kısa özeti."] = "A short summary of the data model, the REST API and the MCP server.",
        ["Aynı hekimin randevu aralıkları kesişemez (süre dahil; PostgreSQL exclusion constraint)."] = "A vet's appointment intervals cannot overlap (duration included; PostgreSQL exclusion constraint).",
        ["Üye yalnızca kendi hayvan ve randevularını görür (aksi 403)."] = "A member only sees their own pets and appointments (otherwise 403).",
        ["Durumlar: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal."] = "Statuses: Pending, Confirmed, Rejected, Completed, Cancelled.",
        ["Altı araç, ikisi yazma. Araçlar REST ile aynı servis katmanını ve yetki kurallarını kullanır; kuralları atlamaz."] = "Six tools, two of them write. The tools use the same service layer and permission rules as REST and never bypass them.",
        ["Hizmetleri, sürelerini ve ücretlerini listeler."] = "Lists the services with their durations and fees.", ["hizmet_id, tarih, (hekim_id) → hekim bazında boş saatler."] = "hizmet_id, tarih, (hekim_id) → free times per vet.",
        ["Oturum sahibinin erişebildiği hayvanlar."] = "Pets the signed-in user can access.", ["Oturum sahibinin erişebildiği randevular."] = "Appointments the signed-in user can access.",
        ["hizmet_id, hekim_id, hayvan_id, baslangic → “Bekliyor” randevu; çakışmada hata döner."] = "hizmet_id, hekim_id, hayvan_id, baslangic → a “Pending” appointment; an overlap returns an error.",
        ["Üye (kendi) · Veteriner (hastaları) · Admin"] = "Member (own) · Veterinarian (patients) · Admin", ["Üye · Admin"] = "Member · Admin",
        ["Bu saat dolu; başka bir saat seçin."] = "This time is taken; pick another time.",
        ["DTO kullanılır; entity doğrudan dönmez. Sorgular LINQ ile yazılır, durum kodları anlamına uygun, oturum çerezle taşınır."] = "DTOs are used; entities are never returned directly. Queries are written with LINQ, status codes match their meaning, and the session is carried by a cookie.",

        ["Tarih ve saat"] = "Date and time", ["API anahtarı"] = "API key",
        ["Business → Staff (Veteriner), Customer (Üye), Service (Hizmet), Appointment (Randevu), kullanıcı/üyelik tabloları BusinessCore çekirdeğinden gelir. Ürün katmanı:"] = "Business → Staff (Veterinarian), Customer (Member), Service, Appointment; the user and membership tables come from the BusinessCore core. Product layer:",
        ["(Evcil Hayvan),"] = "(Pet),", ["(Aşı Kaydı),"] = "(Vaccine record),", ["(hayvan, sebep, ret nedeni, muayene notu),"] = "(pet, reason, rejection reason, examination note),",
        [". Randevu oluşturulduğu andaki ücret ve süreyi kopyalar; zaman UTC saklanır."] = ". It copies the fee and duration at the time of booking; time is stored in UTC.",
        ["Kliniğin sunduğu hizmetleri, sürelerini ve ücretlerini listeler."] = "Lists the services the clinic offers with their durations and fees.",
        ["Bir hizmet için belirli bir günde hekim bazında boş randevu saatlerini döndürür."] = "Returns the free appointment times per vet for a service on a given day.",
        ["Oturum sahibinin erişebildiği evcil hayvanları listeler."] = "Lists the pets the signed-in user can access.", ["Oturum sahibinin erişebildiği randevuları listeler."] = "Lists the appointments the signed-in user can access.",
        ["YAZMA: Yeni randevu talebi oluşturur (durum: Bekliyor). Çakışma varsa hata döner."] = "WRITE: Creates a new appointment request (status: Pending). Returns an error on overlap.",
        ["Hizmet kimliği (GUID)"] = "Service id (GUID)", ["Gün, yyyy-MM-dd"] = "Day, yyyy-MM-dd", ["İsteğe bağlı hekim kimliği"] = "Optional vet id", ["Hizmet kimliği"] = "Service id",
        ["Hekim kimliği"] = "Vet id", ["Hayvan kimliği"] = "Pet id", ["İsteğe bağlı sebep"] = "Optional reason", ["Yalnızca Admin için üye kimliği"] = "Member id (Admin only)", ["Randevu kimliği"] = "Appointment id",
        ["UTC başlangıç, ISO 8601"] = "UTC start, ISO 8601", ["Hizmet atamaları okunamadı."] = "Service assignments could not be read.",

        ["Veteriner hesabı panel içindir; randevu almak için üye hesabıyla giriş yapın."] = "A veterinarian account is for the dashboard; sign in with a member account to book an appointment.",

        // ---- demo data
        ["Muayene"] = "Examination", ["Kısırlaştırma"] = "Neutering", ["Cerrahi"] = "Surgery", ["Diş temizliği"] = "Dental cleaning", ["Tıraş ve bakım"] = "Grooming", ["Bakım"] = "Grooming",
        ["Laboratuvar"] = "Laboratory", ["Beslenme danışmanlığı"] = "Nutrition counselling", ["Acil muayene"] = "Emergency examination",
        ["Genel kontrol ve tedavi planı"] = "General check-up and treatment plan", ["Karma, kuduz ve parazit aşıları"] = "Combination, rabies and parasite vaccines",
        ["Ameliyat ve kontrol muayenesi"] = "Surgery and follow-up examination", ["Tartar temizliği ve ağız bakımı"] = "Tartar removal and oral care",
        ["Banyo, tıraş ve tırnak bakımı"] = "Bathing, trimming and nail care", ["Kan ve idrar tahlili"] = "Blood and urine tests", ["Yaşa ve kiloya uygun mama planı"] = "Food plan suited to age and weight",
        ["Önce arayın, hazırlıklı bekleyelim"] = "Call first so we can be ready", ["Genel veteriner hekim"] = "General veterinarian", ["Cerrahi"] = "Surgery",
        ["Kedi ve köpeklerde koruyucu hekimlik ve genel muayene."] = "Preventive care and general examination for cats and dogs.", ["Kısırlaştırma ve planlı operasyonlar."] = "Neutering and planned operations.",
        ["Tıraş, banyo ve tırnak bakımı."] = "Trimming, bathing and nail care.", ["Karma aşı (FVRCP) — yıllık"] = "Combination vaccine (FVRCP) — annual", ["Kuduz aşısı"] = "Rabies vaccine",
        ["İç ve dış parazit"] = "Internal and external parasites", ["Karma aşı (DHPP)"] = "Combination vaccine (DHPP)", ["Karma aşı (FVRCP)"] = "Combination vaccine (FVRCP)",
        ["Şeker Mah. Sedat Kirtetepe Cad. No:57/B, Adapazarı / Sakarya"] = "Şeker Mah. Sedat Kirtetepe Cad. No:57/B, Adapazarı / Sakarya",
        ["Genel durum iyi. Kilo stabil. Diş taşı başlangıç düzeyinde, altı ayda bir kontrol önerildi."] = "General condition is good. Weight is stable. Tartar is at an early stage; a check every six months was advised.",
        ["Aşı sonrası tepki yok."] = "No reaction after the vaccine.", ["Tartar temizlendi, iki gün yumuşak mama önerildi."] = "Tartar removed; soft food advised for two days.",
        ["Hafif sindirim şikâyeti, diyet düzenlendi."] = "Mild digestive complaint; diet adjusted.", ["Operasyon sorunsuz. Kontrol 10 gün sonra."] = "The operation went well. Follow-up in 10 days.",
        ["Kan değerleri normal."] = "Blood values are normal.", ["Bu saatte ameliyat vardı, lütfen başka bir gün seçin."] = "There was a surgery at this time; please pick another day.",
        ["Kontrol muayenesi tamamlandı."] = "Follow-up examination completed.", ["Topallama şikâyeti"] = "Limping", ["Yıllık karma aşı"] = "Annual combination vaccine", ["Kaşıntı"] = "Itching",
        ["Yemek yemiyor"] = "Not eating", ["Altın sarısı"] = "Golden", ["Sarı"] = "Yellow", ["Sarman"] = "Ginger tabby", ["Tekir"] = "Tabby",

        // ---- messages from the server
        ["Randevu onaylandı."] = "Appointment approved.", ["Randevu reddedildi."] = "Appointment rejected.", ["Randevu tamamlandı."] = "Appointment completed.", ["Randevu iptal edildi."] = "Appointment cancelled.",
        ["İşlem yapılamadı."] = "The action could not be completed.", ["Giriş e-postası gerekli"] = "Login email is required", ["İlk şifre gerekli"] = "Initial password is required",
        ["Veteriner bilgileri güncellendi."] = "Veterinarian details updated.", ["Kayıt yapılamadı."] = "The record could not be saved.", ["Hizmet güncellendi."] = "Service updated.",
        ["Sonraki tarih uygulama tarihinden önce olamaz"] = "The next date cannot be before the date given", ["Sonraki tarih uygulama tarihinden önce olamaz."] = "The next date cannot be before the date given.",
        ["Aşı kaydı eklendi."] = "Vaccine record added.", ["Aşı kaydı güncellendi."] = "Vaccine record updated.", ["Aşı kaydı kaydedilemedi."] = "The vaccine record could not be saved.",
        ["Aşı kaydı silindi."] = "Vaccine record deleted.", ["Hayvan silindi."] = "Pet deleted.", ["Girilen bilgiler geçersiz."] = "The information entered is not valid.",
        ["Hayvan eklenemedi."] = "The pet could not be added.", ["Kayıt geçersiz."] = "The record is not valid.", ["Hayvan bilgileri güncellendi."] = "Pet details updated.",
        ["Hayvan silinemedi."] = "The pet could not be deleted.", ["Aşı kaydı eklenemedi."] = "The vaccine record could not be added.", ["Aşı kaydı silinemedi."] = "The vaccine record could not be deleted.",
        ["Çok fazla hatalı deneme. Hesap 15 dakika kilitlendi."] = "Too many failed attempts. The account is locked for 15 minutes.", ["Devam etmek için KVKK metnini kabul edin"] = "Accept the KVKK notice to continue",
        ["Hesap oluşturulamadı."] = "The account could not be created.", ["Hoş geldiniz! Hesabınız oluşturuldu. Şimdi hayvanınızı ekleyebilirsiniz."] = "Welcome! Your account has been created. You can add your pet now.",
        ["Lütfen hizmet, hayvan, hekim ve saat seçin."] = "Please choose a service, a pet, a vet and a time.", ["Randevu oluşturulamadı."] = "The appointment could not be created.",
        ["Randevu talebiniz alındı. Hekim onayladığında kesinleşir."] = "Your appointment request was received. It becomes final when the vet approves it.",
        ["Randevunuz yeni saate taşındı. Hekim onayı bekleniyor."] = "Your appointment was moved to the new time. Waiting for the vet's approval.", ["Randevu iptal edilemedi."] = "The appointment could not be cancelled.",
        ["Muayene tamamlandı olarak işaretlendi."] = "Examination marked as completed.", ["Not kaydedildi."] = "Note saved.", ["Not kaydedilemedi."] = "The note could not be saved.",
        ["E-posta ve şifre gerekli."] = "Email and password are required.", ["E-posta veya şifre hatalı."] = "Incorrect email or password.",
        ["Geçmiş bir saat seçilemez."] = "A time in the past cannot be selected.", ["Klinik bu saatte kapalı."] = "The clinic is closed at this time.", ["Hekim bu saatte çalışmıyor."] = "The vet does not work at this time.",
        ["Klinik bu tarihte kapalı."] = "The clinic is closed on this date.", ["Hekim bu tarihte izinli."] = "The vet is on leave on this date.",
        ["Bu saat, hekimin başka bir randevusuyla çakışıyor. Lütfen başka bir saat seçin."] = "This time overlaps another appointment of the vet. Please pick another time.",
        ["Bu hekim seçilen hizmeti vermiyor."] = "This vet does not provide the selected service.", ["Hekim bulunamadı."] = "Vet not found.", ["Bu saat seçilemez."] = "This time cannot be selected.",
        ["Bu işlem için yetkiniz yok."] = "You are not allowed to do this.", ["Üye kaydı bulunamadı."] = "Member record not found.", ["Bu randevu üzerinde işlem yapma yetkiniz yok."] = "You are not allowed to act on this appointment.",
        ["Randevu bu sırada başkası tarafından değiştirildi. Sayfayı yenileyin."] = "The appointment was changed by someone else in the meantime. Refresh the page.",
        ["Randevunun mevcut durumu bu işleme izin vermiyor."] = "The appointment's current status does not allow this action.",
        ["Bu işlem şu an için zaman kurallarına uymuyor (geçmiş randevu onaylanamaz/iptal edilemez; gelecekteki randevu tamamlanamaz)."] = "This action does not fit the time rules right now (a past appointment cannot be approved or cancelled; a future appointment cannot be completed).",
        ["İşlem tamamlanamadı."] = "The action could not be completed.", ["Kayıt bulunamadı."] = "Record not found.", ["Kayıt arşivlenmiş."] = "The record is archived.",
        ["Bekleyen veya onaylı randevuları olduğu için silinemez."] = "It cannot be deleted because it has pending or confirmed appointments.", ["Bu isimde bir hizmet zaten var."] = "A service with this name already exists.",
        ["Hizmet zaten atanmış."] = "The service is already assigned.", ["Atama zaten kapalı."] = "The assignment is already closed.", ["Çalışma saatleri geçersiz."] = "The working hours are not valid.",
        ["Aynı gün için çalışma saatleri çakışıyor."] = "Working hours overlap on the same day.", ["Bu değişiklik mevcut randevularla çakışıyor."] = "This change conflicts with existing appointments.",
        ["Hekim kullanılamıyor."] = "The vet is not available.", ["Çalışma saatleri kaydedilemedi."] = "The working hours could not be saved.",
        ["Bu e-posta adresiyle zaten bir hesap var."] = "An account with this email address already exists.", ["Yeni veteriner için giriş e-postası ve ilk şifre gerekli."] = "A login email and initial password are required for a new veterinarian.",
        ["Üye kaydı yok."] = "No member record.", ["Şifre en az 8 karakter olmalı."] = "The password must be at least 8 characters.", ["Şifre en az bir rakam içermeli."] = "The password must contain at least one digit.",
        ["Şifre en az bir büyük harf içermeli."] = "The password must contain at least one upper case letter.", ["Şifre en az bir küçük harf içermeli."] = "The password must contain at least one lower case letter.",
        ["E-posta adresi geçersiz."] = "The email address is not valid.", ["Çalışma saatleri geçersiz: her gün için başlangıç bitişten önce olmalı (SS:dd)."] = "The working hours are not valid: for each day the start must be before the end (HH:mm).",
        ["Bu randevuya erişim yetkiniz yok."] = "You do not have access to this appointment.", ["Randevu okunamadı."] = "The appointment could not be read.", ["Üye kaydınız bulunamadı."] = "Your member record was not found.",
        ["Üye seçin."] = "Select a member.", ["Randevu oluşturma yetkiniz yok."] = "You are not allowed to create appointments.", ["Seçilen hayvan bu üyeye ait değil."] = "The selected pet does not belong to this member.",
        ["Ret nedeni yazmadan randevu reddedilemez."] = "An appointment cannot be rejected without a reason.", ["Randevu ayrıntısı bulunamadı."] = "Appointment details not found.", ["Bu randevu artık değiştirilemez."] = "This appointment can no longer be changed.",
        ["Randevuda hayvan bilgisi yok."] = "The appointment has no pet information.", ["Eski randevu iptal edilemedi."] = "The old appointment could not be cancelled.",
        ["Hayvan bulunamadı."] = "Pet not found.", ["Bu hayvanın dosyasına erişim yetkiniz yok."] = "You do not have access to this pet's file.", ["Hayvan sahibini seçin."] = "Select the pet's owner.",
        ["Hayvan sahibi bulunamadı."] = "Pet owner not found.", ["Hayvan ekleme yetkiniz yok."] = "You are not allowed to add pets.", ["Hayvan düzenleme yetkiniz yok."] = "You are not allowed to edit pets.",
        ["Hayvan bulunamadı veya erişim yetkiniz yok."] = "Pet not found or you have no access.", ["Hayvan silme yetkiniz yok."] = "You are not allowed to delete pets.",
        ["Bu hayvanın yaklaşan randevusu var. Önce randevuyu iptal edin."] = "This pet has an upcoming appointment. Cancel the appointment first.", ["Aşı kaydı ekleme yetkiniz yok."] = "You are not allowed to add vaccine records.",
        ["Aşı kaydı düzenleme yetkiniz yok."] = "You are not allowed to edit vaccine records.", ["Aşı kaydı bulunamadı."] = "Vaccine record not found.", ["Bu kayda erişim yetkiniz yok."] = "You do not have access to this record.",
        ["Aşı kaydı silme yetkiniz yok."] = "You are not allowed to delete vaccine records.", ["Randevu bulunamadı."] = "Appointment not found.", ["Hizmet bulunamadı."] = "Service not found.", ["Veteriner bulunamadı."] = "Veterinarian not found.",

        // ---- form validation messages
        ["Hayvanın adını yazın"] = "Enter the pet's name", ["Kilo 0’dan büyük ve 200 kg’dan küçük olmalı"] = "Weight must be above 0 and below 200 kg", ["Aşı adını yazın"] = "Enter the vaccine name",
        ["Aşı adı en fazla 120 karakter olabilir"] = "The vaccine name can be at most 120 characters", ["E-posta adresinizi yazın"] = "Enter your email address",
        ["Geçerli bir e-posta adresi girin, örneğin ayse@ornek.com"] = "Enter a valid email address, for example ayse@example.com", ["Şifrenizi yazın"] = "Enter your password", ["Ad soyad yazın"] = "Enter your full name",
        ["Geçerli bir telefon numarası girin"] = "Enter a valid phone number", ["Şifre belirleyin"] = "Choose a password", ["Şifre en az 8 karakter olmalı"] = "The password must be at least 8 characters",
        ["Şifreyi tekrar yazın"] = "Re-enter the password", ["Şifreler aynı değil"] = "The passwords do not match", ["Hizmet adını yazın"] = "Enter the service name",
        ["Süre 5 ile 240 dakika arasında olmalı"] = "The duration must be between 5 and 240 minutes", ["Ücret 0 veya daha büyük olmalı"] = "The fee must be 0 or more",
        ["Açıklama en fazla 300 karakter olabilir"] = "The description can be at most 300 characters", ["Geçerli bir e-posta girin"] = "Enter a valid email", ["Klinik adını yazın"] = "Enter the clinic name",
        ["Telefon numarasını yazın"] = "Enter the phone number", ["Adresi yazın"] = "Enter the address", ["Girilen bilgiler geçersiz"] = "The information entered is not valid",
    };

    private static readonly Regex PhraseRegex;
    private static readonly Dictionary<string, string> Lookup;

    static Translator()
    {
        Lookup = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (k, v) in Phrases)
        {
            Lookup[k] = v;
            var up = k.ToUpper(Tr);
            if (up != k && !Phrases.ContainsKey(up)) Lookup[up] = v.ToUpperInvariant();
        }
        var keys = Lookup.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape);
        PhraseRegex = new Regex(@"(?<!\p{L})(?:" + string.Join("|", keys) + @")(?!\p{L})", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    }

    private static readonly Dictionary<string, string> MonthAbbr = new()
    {
        ["Oca"] = "Jan", ["Şub"] = "Feb", ["Mar"] = "Mar", ["Nis"] = "Apr", ["May"] = "May", ["Haz"] = "Jun",
        ["Tem"] = "Jul", ["Ağu"] = "Aug", ["Eyl"] = "Sep", ["Eki"] = "Oct", ["Kas"] = "Nov", ["Ara"] = "Dec"
    };

    private static readonly Regex MonthAbbrRegex = new(@"(\d{1,2}) (Oca|Şub|Mar|Nis|May|Haz|Tem|Ağu|Eyl|Eki|Kas|Ara)(?!\p{L})", RegexOptions.Compiled);
    private static readonly Regex AgeYears = new(@"(\d+) yaş(?!\p{L})", RegexOptions.Compiled);
    private static readonly Regex AgeMonths = new(@"(\d+) aylık(?!\p{L})", RegexOptions.Compiled);
    private static readonly Regex TextNode = new(@">([^<>]+)<", RegexOptions.Compiled);
    private static readonly Regex Attr = new(@"\b(placeholder|title|alt|aria-label|data-val-[a-z]+)=""([^""]*)""", RegexOptions.Compiled);
    private static readonly Regex Confirm = new(@"confirm\('([^']*)'\)", RegexOptions.Compiled);

    public static string TranslateText(string text)
    {
        var decoded = WebUtility.HtmlDecode(text);
        var trimmed = decoded.Trim();
        if (trimmed.Length == 0) return text;

        string result;
        if (Exact.TryGetValue(trimmed, out var ex)) result = decoded.Replace(trimmed, ex);
        else
        {
            result = MonthAbbrRegex.Replace(decoded, m => m.Groups[1].Value + " " + MonthAbbr[m.Groups[2].Value]);
            result = AgeYears.Replace(result, m => m.Groups[1].Value + (m.Groups[1].Value == "1" ? " yr" : " yrs"));
            result = AgeMonths.Replace(result, m => m.Groups[1].Value + (m.Groups[1].Value == "1" ? " month" : " months"));
            result = PhraseRegex.Replace(result, m => Lookup[m.Value]);
        }
        if (result == decoded) return text;
        return result.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private static string TranslateAttr(string value)
    {
        var t = TranslateText(value);
        return t == value ? value : t.Replace("\"", "&quot;");
    }

    public static string TranslateHtml(string html)
    {
        var sb = new StringBuilder(html.Length);
        var last = 0;
        foreach (Match m in TextNode.Matches(html))
        {
            var g = m.Groups[1];
            sb.Append(html, last, g.Index - last).Append(TranslateText(g.Value));
            last = g.Index + g.Length;
        }
        sb.Append(html, last, html.Length - last);
        var step = sb.ToString();
        step = Attr.Replace(step, m => $"{m.Groups[1].Value}=\"{TranslateAttr(m.Groups[2].Value)}\"");
        step = Confirm.Replace(step, m => $"confirm('{TranslateText(m.Groups[1].Value)}')");
        return step.Replace("<html lang=\"tr\">", "<html lang=\"en\">");
    }
}
