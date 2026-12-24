using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restoran.Mvc.Models;

// 1) kullanicilar
public class User
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(256)] public string Email { get; set; } = "";
    [MaxLength(200)] public string? PasswordHash { get; set; }
    [MaxLength(25)] public string? Phone { get; set; }
    [MaxLength(20)] public string Role { get; set; } = "User";
    public bool EmailVerified { get; set; }
    [MaxLength(200)] public string? ResetCodeHash { get; set; }
    public DateTime? ResetExpires { get; set; }
    public int ResetAttempts { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Reservation> Reservations { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
    public ICollection<Favorite> Favorites { get; set; } = [];
}

// 2) kategoriler
public class Category
{
    public int Id { get; set; }
    [MaxLength(60)] public string Name { get; set; } = "";
    [MaxLength(80)] public string Slug { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
    public int SortOrder { get; set; }

    public ICollection<Dish> Dishes { get; set; } = [];
}

// 3) yemekler
public class Dish
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public Category? CategoryNav { get; set; }
    [MaxLength(80)] public string Slug { get; set; } = "";
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(500)] public string Info { get; set; } = "";
    public string Steps { get; set; } = ""; // hazirlanis (her satıra bir adım)
    public decimal Price { get; set; }
    public int Minutes { get; set; } = 30;
    [MaxLength(400)] public string? ImageUrl { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<DishIngredient> DishIngredients { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
    public ICollection<Favorite> Favorites { get; set; } = [];

    private static readonly StringSplitOptions SplitOpts =
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;

    [NotMapped]
    public string CategoryName => CategoryNav?.Name ?? "";

    [NotMapped]
    public string[] StepList => Steps.Split(['\r', '\n'], SplitOpts);
}

// 4) malzemeler
public class Ingredient
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    public bool IsAllergen { get; set; }
    [MaxLength(60)] public string? AllergenType { get; set; }

    public ICollection<DishIngredient> DishIngredients { get; set; } = [];
}

// 5) yemek_malzeme
public class DishIngredient
{
    public int Id { get; set; }
    public int DishId { get; set; }
    public Dish? Dish { get; set; }
    public int IngredientId { get; set; }
    public Ingredient? Ingredient { get; set; }
    [MaxLength(60)] public string? Amount { get; set; }
}

// 6) yorumlar
public class Review
{
    public int Id { get; set; }
    public int DishId { get; set; }
    public Dish? Dish { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    [MaxLength(500)] public string Comment { get; set; } = "";
    public int Rating { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// 7) favoriler
public class Favorite
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int DishId { get; set; }
    public Dish? Dish { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// 8) masalar
public class DiningTable
{
    public int Id { get; set; }
    [MaxLength(20)] public string TableNo { get; set; } = "";
    public int Capacity { get; set; }
    [MaxLength(50)] public string Location { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

// 9) gunler
public class ServiceDay
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    [MaxLength(20)] public string DayName { get; set; } = "";
    public bool IsOpen { get; set; } = true;
    [MaxLength(120)] public string? Note { get; set; }
}

// 10) saatler
public class ServiceHour
{
    public int Id { get; set; }
    public TimeOnly Time { get; set; }
    [MaxLength(10)] public string Label { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

// 11) rezervasyonlar
public class Reservation
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int DayId { get; set; }
    public ServiceDay? Day { get; set; }
    public int HourId { get; set; }
    public ServiceHour? Hour { get; set; }
    public int TableId { get; set; }
    public DiningTable? Table { get; set; }
    public int Guests { get; set; }
    [MaxLength(30)] public string Status { get; set; } = "Beklemede";
    [MaxLength(300)] public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// 12) rezervasyon_slotlari
public class ReservationSlot
{
    public int Id { get; set; }
    public int DayId { get; set; }
    public ServiceDay? Day { get; set; }
    public int HourId { get; set; }
    public ServiceHour? Hour { get; set; }
    public int TableId { get; set; }
    public DiningTable? Table { get; set; }
    public bool IsFull { get; set; }
}

// 13) kampanyalar
public class Campaign
{
    public int Id { get; set; }
    [MaxLength(120)] public string Title { get; set; } = "";
    [MaxLength(500)] public string Description { get; set; } = "";
    [MaxLength(400)] public string? ImageUrl { get; set; }
    public int? DiscountPercent { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; } = true;
}

// 14) sss
public class FaqItem
{
    public int Id { get; set; }
    [MaxLength(250)] public string Question { get; set; } = "";
    [MaxLength(800)] public string Answer { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

// 15) iletisim_mesajlari
public class ContactMessage
{
    public int Id { get; set; }
    [MaxLength(100)] public string SenderName { get; set; } = "";
    [MaxLength(256)] public string Email { get; set; } = "";
    [MaxLength(25)] public string? Phone { get; set; }
    [MaxLength(120)] public string Subject { get; set; } = "";
    [MaxLength(1000)] public string Message { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
