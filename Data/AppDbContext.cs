using Microsoft.EntityFrameworkCore;
using Restoran.Mvc.Models;

namespace Restoran.Mvc.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Dish> Dishes => Set<Dish>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<DishIngredient> DishIngredients => Set<DishIngredient>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<DiningTable> Tables => Set<DiningTable>();
    public DbSet<ServiceDay> Days => Set<ServiceDay>();
    public DbSet<ServiceHour> Hours => Set<ServiceHour>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationSlot> ReservationSlots => Set<ReservationSlot>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<FaqItem> Faqs => Set<FaqItem>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // 1) kullanicilar
        b.Entity<User>(e =>
        {
            e.ToTable("kullanicilar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("isim");
            e.Property(x => x.Email).HasColumnName("gmail");
            e.Property(x => x.PasswordHash).HasColumnName("sifre");
            e.Property(x => x.Phone).HasColumnName("telefon");
            e.Property(x => x.Role).HasColumnName("rol").HasDefaultValue("User");
            e.Property(x => x.EmailVerified).HasColumnName("email_dogrulandi");
            e.Property(x => x.ResetCodeHash).HasColumnName("sifre_sifirlama_hash");
            e.Property(x => x.ResetExpires).HasColumnName("sifre_sifirlama_bitis");
            e.Property(x => x.ResetAttempts).HasColumnName("deneme_sayisi");
            e.Property(x => x.CreatedAt).HasColumnName("olusturulma_tarihi");
            e.HasIndex(x => x.Email).IsUnique();
        });

        // 2) kategoriler
        b.Entity<Category>(e =>
        {
            e.ToTable("kategoriler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("kategori_adi");
            e.Property(x => x.Slug).HasColumnName("slug");
            e.Property(x => x.Description).HasColumnName("aciklama");
            e.Property(x => x.SortOrder).HasColumnName("sira");
            e.HasIndex(x => x.Slug).IsUnique();
        });

        // 3) yemekler
        b.Entity<Dish>(e =>
        {
            e.ToTable("yemekler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CategoryId).HasColumnName("kategori_id");
            e.Property(x => x.Slug).HasColumnName("slug");
            e.Property(x => x.Name).HasColumnName("yemek_ismi");
            e.Property(x => x.Info).HasColumnName("kisa_aciklama");
            e.Property(x => x.Steps).HasColumnName("hazirlanis");
            e.Property(x => x.Price).HasColumnName("fiyat").HasPrecision(10, 2);
            e.Property(x => x.Minutes).HasColumnName("hazirlik_suresi_dk");
            e.Property(x => x.ImageUrl).HasColumnName("gorsel_url");
            e.Property(x => x.IsFeatured).HasColumnName("one_cikan");
            e.Property(x => x.IsActive).HasColumnName("aktif_mi");
            e.Property(x => x.CreatedAt).HasColumnName("olusturulma_tarihi");
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.CategoryNav).WithMany(c => c.Dishes).HasForeignKey(x => x.CategoryId);
        });

        // 4) malzemeler
        b.Entity<Ingredient>(e =>
        {
            e.ToTable("malzemeler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("malzeme_ismi");
            e.Property(x => x.IsAllergen).HasColumnName("alerjen_mi");
            e.Property(x => x.AllergenType).HasColumnName("alerjen_turu");
            e.HasIndex(x => x.Name).IsUnique();
        });

        // 5) yemek_malzeme
        b.Entity<DishIngredient>(e =>
        {
            e.ToTable("yemek_malzeme");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DishId).HasColumnName("yemek_id");
            e.Property(x => x.IngredientId).HasColumnName("malzeme_id");
            e.Property(x => x.Amount).HasColumnName("miktar");
            e.HasIndex(x => new { x.DishId, x.IngredientId }).IsUnique();
            e.HasOne(x => x.Dish).WithMany(d => d.DishIngredients).HasForeignKey(x => x.DishId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Ingredient).WithMany(i => i.DishIngredients).HasForeignKey(x => x.IngredientId).OnDelete(DeleteBehavior.Cascade);
        });

        // 6) yorumlar
        b.Entity<Review>(e =>
        {
            e.ToTable("yorumlar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DishId).HasColumnName("yemek_id");
            e.Property(x => x.UserId).HasColumnName("kullanici_id");
            e.Property(x => x.Comment).HasColumnName("yorum_metni");
            e.Property(x => x.Rating).HasColumnName("puan");
            e.Property(x => x.CreatedAt).HasColumnName("olusturulma_tarihi");
            e.HasIndex(x => new { x.UserId, x.DishId }).IsUnique();
            e.HasOne(x => x.Dish).WithMany(d => d.Reviews).HasForeignKey(x => x.DishId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany(u => u.Reviews).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // 7) favoriler
        b.Entity<Favorite>(e =>
        {
            e.ToTable("favoriler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("kullanici_id");
            e.Property(x => x.DishId).HasColumnName("yemek_id");
            e.Property(x => x.CreatedAt).HasColumnName("eklenme_tarihi");
            e.HasIndex(x => new { x.UserId, x.DishId }).IsUnique();
            e.HasOne(x => x.User).WithMany(u => u.Favorites).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Dish).WithMany(d => d.Favorites).HasForeignKey(x => x.DishId).OnDelete(DeleteBehavior.Cascade);
        });

        // 8) masalar
        b.Entity<DiningTable>(e =>
        {
            e.ToTable("masalar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TableNo).HasColumnName("masa_no");
            e.Property(x => x.Capacity).HasColumnName("kapasite");
            e.Property(x => x.Location).HasColumnName("konum");
            e.Property(x => x.IsActive).HasColumnName("aktif_mi");
            e.HasIndex(x => x.TableNo).IsUnique();
        });

        // 9) gunler
        b.Entity<ServiceDay>(e =>
        {
            e.ToTable("gunler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Date).HasColumnName("tarih");
            e.Property(x => x.DayName).HasColumnName("gun_adi");
            e.Property(x => x.IsOpen).HasColumnName("acik_mi");
            e.Property(x => x.Note).HasColumnName("aciklama");
            e.HasIndex(x => x.Date).IsUnique();
        });

        // 10) saatler
        b.Entity<ServiceHour>(e =>
        {
            e.ToTable("saatler");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Time).HasColumnName("saat");
            e.Property(x => x.Label).HasColumnName("etiket");
            e.Property(x => x.IsActive).HasColumnName("aktif_mi");
            e.HasIndex(x => x.Time).IsUnique();
        });

        // 11) rezervasyonlar
        b.Entity<Reservation>(e =>
        {
            e.ToTable("rezervasyonlar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("kullanici_id");
            e.Property(x => x.DayId).HasColumnName("gun_id");
            e.Property(x => x.HourId).HasColumnName("saat_id");
            e.Property(x => x.TableId).HasColumnName("masa_id");
            e.Property(x => x.Guests).HasColumnName("kisi_sayisi");
            e.Property(x => x.Status).HasColumnName("durum").HasDefaultValue("Beklemede");
            e.Property(x => x.Notes).HasColumnName("notlar");
            e.Property(x => x.CreatedAt).HasColumnName("olusturulma_tarihi");
            e.HasOne(x => x.User).WithMany(u => u.Reservations).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Day).WithMany().HasForeignKey(x => x.DayId);
            e.HasOne(x => x.Hour).WithMany().HasForeignKey(x => x.HourId);
            e.HasOne(x => x.Table).WithMany().HasForeignKey(x => x.TableId);
        });

        // 12) rezervasyon_slotlari
        b.Entity<ReservationSlot>(e =>
        {
            e.ToTable("rezervasyon_slotlari");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DayId).HasColumnName("gun_id");
            e.Property(x => x.HourId).HasColumnName("saat_id");
            e.Property(x => x.TableId).HasColumnName("masa_id");
            e.Property(x => x.IsFull).HasColumnName("dolu_mu");
            e.HasIndex(x => new { x.DayId, x.HourId, x.TableId }).IsUnique();
            e.HasOne(x => x.Day).WithMany().HasForeignKey(x => x.DayId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Hour).WithMany().HasForeignKey(x => x.HourId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Table).WithMany().HasForeignKey(x => x.TableId).OnDelete(DeleteBehavior.Cascade);
        });

        // 13) kampanyalar
        b.Entity<Campaign>(e =>
        {
            e.ToTable("kampanyalar");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("baslik");
            e.Property(x => x.Description).HasColumnName("aciklama");
            e.Property(x => x.ImageUrl).HasColumnName("gorsel_url");
            e.Property(x => x.DiscountPercent).HasColumnName("indirim_orani");
            e.Property(x => x.StartDate).HasColumnName("baslangic_tarihi");
            e.Property(x => x.EndDate).HasColumnName("bitis_tarihi");
            e.Property(x => x.IsActive).HasColumnName("aktif_mi");
        });

        // 14) sss
        b.Entity<FaqItem>(e =>
        {
            e.ToTable("sss");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Question).HasColumnName("soru");
            e.Property(x => x.Answer).HasColumnName("cevap");
            e.Property(x => x.SortOrder).HasColumnName("sira");
            e.Property(x => x.IsActive).HasColumnName("aktif_mi");
        });

        // 15) iletisim_mesajlari
        b.Entity<ContactMessage>(e =>
        {
            e.ToTable("iletisim_mesajlari");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SenderName).HasColumnName("gonderen_isim");
            e.Property(x => x.Email).HasColumnName("gmail");
            e.Property(x => x.Phone).HasColumnName("telefon");
            e.Property(x => x.Subject).HasColumnName("konu");
            e.Property(x => x.Message).HasColumnName("mesaj");
            e.Property(x => x.IsRead).HasColumnName("okundu_mu");
            e.Property(x => x.CreatedAt).HasColumnName("olusturulma_tarihi");
        });
    }
}
