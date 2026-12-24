Lezzet Sofrası — Restoran Yönetim ve Rezervasyon Sistemi
ASP.NET Core MVC, Entity Framework Core, SQL Server, React ve TypeScript kullanılarak geliştirilmiş modern restoran web uygulaması.

👥 Proje Ekibi
Robuş
Baykuş
İrfoş
Egoş

✨ Özellikler
Misafir İşlemleri
Kullanıcı kayıt, giriş ve profil yönetimi
Şifre sıfırlama
Google ve Apple giriş desteği
Menü kategorileri ve yemek detayları
Alerjen ve malzeme bilgileri
Yemek puanlama ve yorumlama
Favori yemek ekleme
İletişim formu
Masa, gün ve saat seçerek rezervasyon oluşturma
Rezervasyon düzenleme ve iptal etme
Gerçek zamanlı SignalR yorum güncellemeleri
Yönetici Paneli
Yemek ekleme, düzenleme ve silme
Rezervasyonları görüntüleme ve durum güncelleme
Kullanıcı rollerini yönetme
Yorum moderasyonu
Kampanya yönetimi
İletişim mesajlarını görüntüleme

🛠️ Kullanılan Teknolojiler
Backend
C# ve .NET 10
ASP.NET Core MVC
Entity Framework Core
Microsoft SQL Server
Cookie ve JWT kimlik doğrulama
ASP.NET Core SignalR
BCrypt.Net password hashing
Google Authentication
Frontend
React 19
TypeScript
Vite
React Router
Bootstrap 5
Microsoft SignalR Client

🗄️ Veritabanı
Proje, SQL Server üzerinde çalışan Lezzet Sofrası veritabanını kullanır.

Veritabanı şeması:
backend/sql/full-schema.sql

Şema 15 tablo içerir:

Kullanıcılar
Kategoriler
Yemekler
Malzemeler
Yemek-malzemeler ilişkisi
Yorumlar
Favoriler
Masalar
Rezervasyon günleri
Rezervasyon saatleri
Rezervasyonlar
Rezervasyon doluluk slotları
Kampanyalar
Sıkça sorulan sorular
İletişim mesajları

🚀 Kurulum
Gereksinimler
.NET 10 SDK
Node.js 20 veya üzeri
Microsoft SQL Server
SQL Server Management Studio veya benzeri bir SQL istemcisi

1. Veritabanını Oluşturma
backend/sql/full-schema.sql dosyasını SQL Server üzerinde çalıştırın:
USE master;
GO
Dosyayı SSMS üzerinden açıp çalıştırdığınızda RestoranDb veritabanı otomatik olarak oluşturulur.

2. Backend Ayarları
Varsayılan SQL Server bağlantısı backend/appsettings.json dosyasında bulunur:
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=RestoranDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
  }
}
Yerel SQL Server yapınıza göre bağlantı adresini güncelleyin.

Güvenlik için varsayılan JWT anahtarı, SMTP, Google ve Apple bilgilerini gerçek geliştirme ortamına göre değiştirmeyi unutmayın.

3. Backend'i Başlatma
Uygulama varsayılan olarak ASP.NET Core tarafından tanımlanan HTTPS veya HTTP adresinde çalışır.
cd backend
dotnet restore
dotnet run

4. Frontend'i Başlatma
Yeni bir terminal açın:
cd frontend
npm install
npm run dev
React uygulamasının backend API adresini okuyabilmesi için frontend klasöründe .env dosyası oluşturabilirsiniz:
VITE_API_URL=http://localhost:5000


🔐 Admin Hesabı Oluşturma
Önce uygulama üzerinden /uye-ol adresinden kayıt olun. Ardından SQL Server üzerinde hesabı yönetici yapmak için:
UPDATE dbo.kullanicilar
SET rol = N'Admin'
WHERE gmail = N'admin@example.com';

Admin paneline şu adresten erişilebilir:
/yonetim

📁 Proje Yapısı
restoran/
├── backend/
│   ├── Controllers/
│   ├── Data/
│   ├── Hubs/
│   ├── Models/
│   ├── Services/
│   ├── Views/
│   ├── wwwroot/
│   └── sql/
└── frontend/
    ├── public/
    └── src/

🔌 Önemli API Adresleri
Amaç	Adres
Kayıt	POST /api/auth/register
Giriş	POST /api/auth/login
Yemek listesi	GET /api/dishes
Yemek detayı	GET /api/dishes/{slug}
Rezervasyonlar	GET /api/reservations
Rezervasyon oluşturma	POST /api/reservations
Yorum listesi	GET /api/dishes/{slug}/reviews
Yorum ekleme	POST /api/dishes/{slug}/reviews
SignalR Hub	/hubs/reviews

🧪 Derleme
Frontend production derlemesi:
cd frontend
npm run build

Backend derlemesi:
cd backend
dotnet build

⚠️ Dikkat
appsettings.json dosyasındaki JWT anahtarını paylaşmayın.
SMTP ve sosyal giriş bilgilerini kaynak kodda açık tutmak yerine kullanıcı ortamında saklayın.
SQL Server bağlantı bilgilerini production ortamında çevre değişkenleri veya güvenli bir yapılandırma sistemiyle yönetin.
bin ve obj klasörlerinin GitHub'a yüklenmesini önlemek için .gitignore dosyası ekleyin.
📄 Lisans
Bu proje eğitim ve geliştirme amacıyla hazırlanmıştır. Lisans seçilmediyse GitHub deposuna eklenebilir.
