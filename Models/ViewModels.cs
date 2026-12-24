using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Restoran.Mvc.Models;

// ----- Anasayfa & Menü -----
public record HomeViewModel(
    List<Dish> SignatureDishes,
    List<Campaign> Campaigns,
    List<FaqItem> Faqs,
    int TotalDishes,
    int TotalTables,
    int TotalReviews,
    double AverageRating);

public record MenuViewModel(
    List<Dish> Dishes,
    List<Category> Categories,
    string SelectedCategory,
    string SearchQuery,
    Dictionary<int, (double Avg, int Count)> Ratings,
    HashSet<int> FavoriteDishIds);

public record ReviewItemViewModel(
    int Id,
    int UserId,
    int DishId,
    string DishSlug,
    string UserName,
    int Rating,
    string Comment,
    DateTime CreatedAt);

public record IngredientDisplayItem(string Name, string? Amount, bool IsAllergen, string? AllergenType);

public record DishDetailViewModel(
    Dish Dish,
    List<IngredientDisplayItem> Ingredients,
    List<ReviewItemViewModel> Reviews,
    double AverageRating,
    ReviewItemViewModel? MyReview,
    bool IsFavorite,
    List<Dish> RelatedDishes);

// ----- Kimlik Doğrulama -----
public class LoginViewModel
{
    [Required(ErrorMessage = "Gmail / e-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Gmail / E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2-100 karakter olmalı.")]
    [Display(Name = "Ad soyad")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Gmail / e-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Gmail / E-posta")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [MaxLength(25)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre tekrarı")]
    public string ConfirmPassword { get; set; } = "";
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Gmail / e-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Gmail / E-posta")]
    public string Email { get; set; } = "";
}

public class ResetPasswordViewModel
{
    [Required, EmailAddress]
    [Display(Name = "Gmail / E-posta")]
    public string Email { get; set; } = "";

    [Required, StringLength(6, MinimumLength = 6)]
    [Display(Name = "Doğrulama kodu")]
    public string Code { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string Password { get; set; } = "";
}

public class ProfileViewModel
{
    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Ad soyad")]
    public string Name { get; set; } = "";

    [Display(Name = "Gmail / E-posta")]
    public string Email { get; set; } = "";

    [Phone, MaxLength(25)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Display(Name = "Rol")]
    public string Role { get; set; } = "User";

    [StringLength(100, MinimumLength = 8, ErrorMessage = "Yeni şifre en az 8 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre (isteğe bağlı)")]
    public string? NewPassword { get; set; }

    public int ReservationCount { get; set; }
    public int ReviewCount { get; set; }
    public List<Dish> FavoriteDishes { get; set; } = [];
}

// ----- Saat Başı Rezervasyon Slot Modelleri -----
public record TableAvailabilityDto(int TableId, string TableNo, int Capacity, string Location, bool IsFull);

public record HourAvailabilityDto(
    int HourId,
    string Label,
    bool IsPast,
    bool IsFull,
    int FreeTableCount,
    int TotalSuitableCount,
    List<TableAvailabilityDto> Tables);

public record DayAvailabilityResponse(
    int DayId,
    string Date,
    string DayName,
    bool IsOpen,
    string? Note,
    List<HourAvailabilityDto> Hours);

public class ReservationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public int HourId { get; set; }

    [Display(Name = "Masa (boş bırakırsanız otomatik atanır)")]
    public int? TableId { get; set; }

    [Range(1, 12, ErrorMessage = "Kişi sayısı 1 ile 12 arasında olmalı.")]
    [Display(Name = "Kişi sayısı")]
    public int Guests { get; set; } = 2;

    [MaxLength(300)]
    [Display(Name = "Özel not / Alerjen / Kutlama")]
    public string? Notes { get; set; }

    public string Status { get; set; } = "Beklemede";
}

// ----- İletişim -----
public class ContactFormViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur."), MaxLength(100)]
    [Display(Name = "Ad soyad")]
    public string SenderName { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress]
    [Display(Name = "Gmail / E-posta")]
    public string Email { get; set; } = "";

    [Phone, MaxLength(25)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Konu zorunludur."), MaxLength(120)]
    [Display(Name = "Konu")]
    public string Subject { get; set; } = "";

    [Required(ErrorMessage = "Mesaj zorunludur."), MaxLength(1000)]
    [Display(Name = "Mesajınız")]
    public string Message { get; set; } = "";
}

// ----- Yemek CRUD (Yönetim) -----
public class DishFormViewModel
{
    public int Id { get; set; }

    [MaxLength(80)]
    [Display(Name = "URL Kısa Adı (Slug — boş bırakılırsa otomatik üretilir)")]
    public string? Slug { get; set; }

    [Required(ErrorMessage = "Yemek adı zorunludur."), MaxLength(120)]
    [Display(Name = "Yemek adı")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Kategori seçin.")]
    [Display(Name = "Kategori")]
    public int CategoryId { get; set; }

    [Range(1, 100000, ErrorMessage = "Fiyat 0'dan büyük olmalı.")]
    [Display(Name = "Fiyat (₺)")]
    public decimal Price { get; set; }

    [Range(1, 600)]
    [Display(Name = "Hazırlık süresi (dk)")]
    public int Minutes { get; set; } = 30;

    [Required(ErrorMessage = "Kısa açıklama zorunludur."), MaxLength(500)]
    [Display(Name = "Kısa açıklama")]
    public string Info { get; set; } = "";

    [Required(ErrorMessage = "Malzemeleri girin (her satıra bir malzeme).")]
    [Display(Name = "Malzemeler (her satıra bir malzeme; örn: Domates | 2 adet)")]
    public string Ingredients { get; set; } = "";

    [Required(ErrorMessage = "Hazırlanış adımlarını girin (her satıra bir adım).")]
    [Display(Name = "Hazırlanış adımları (her satıra bir adım)")]
    public string Steps { get; set; } = "";

    [MaxLength(400)]
    [Display(Name = "Görsel URL")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Yeni görsel yükle (JPG/PNG/WEBP, maks. 5 MB)")]
    public IFormFile? ImageFile { get; set; }

    [Display(Name = "Anasayfada öne çıkar")]
    public bool IsFeatured { get; set; }

    public bool IsActive { get; set; } = true;
}

// ----- Kampanya CRUD -----
public class CampaignFormViewModel
{
    public int Id { get; set; }
    [Required, MaxLength(120), Display(Name = "Başlık")] public string Title { get; set; } = "";
    [Required, MaxLength(500), Display(Name = "Açıklama")] public string Description { get; set; } = "";
    [MaxLength(400), Display(Name = "Görsel URL")] public string? ImageUrl { get; set; }
    [Range(1, 90), Display(Name = "İndirim oranı (%)")] public int? DiscountPercent { get; set; }
    [Required, Display(Name = "Başlangıç tarihi")] public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Required, Display(Name = "Bitiş tarihi")] public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
    [Display(Name = "Aktif")] public bool IsActive { get; set; } = true;
}

// ----- Yönetim Özeti -----
public record AdminDashboardViewModel(
    int DishCount,
    int ReservationCount,
    int PendingReservationCount,
    int ReviewCount,
    int UserCount,
    int UnreadMessagesCount,
    int TableCount,
    int CampaignCount,
    List<Reservation> UpcomingReservations,
    List<Review> RecentReviews);

// ----- REST API DTO -----
public record ApiLoginDto(string Email, string Password);
public record ApiRegisterDto(string Name, string Email, string Password, string? Phone = null);
public record ApiSocialDto(string IdToken, string? Name);
public record ApiDishDto(string Name, int CategoryId, decimal Price, int Minutes, string Info, string Steps, List<string>? Ingredients = null, string? ImageUrl = null, bool IsFeatured = false, string? Slug = null);
public record ApiReservationDto(DateOnly Date, int HourId, int Guests, int? TableId = null, string? Notes = null, string? Status = null);
public record ApiReviewDto(int Rating, string Comment);
