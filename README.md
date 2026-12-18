# DrPaws – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Bilgi | Detay |
|---|---|
| **Proje Başlığı** | Veteriner Kliniği Randevu ve Hasta Takip Sistemi (DrPaws) |
| **Öğrenci Numarası** | B231200555 |
| **Adı Soyadı** | Fatima Allahham |
| **Ders Grubu** | 1. Öğretim A |
| **GitHub Bağlantısı** | https://github.com/Fatimallahham/VeterinerKlinigiMVC |

---

## 1. Proje Tanıtımı

**DrPaws**, ASP.NET Core MVC (`.NET 10 LTS`) kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Projenin amacı; veteriner kliniklerinin çalışma saatleri ve hizmetlerini, uzman veteriner hekimlerin uzmanlık alanları ile haftalık müsaitlik programlarını, evcil hayvanların (tür, ırk, doğum tarihi, kilo ve isteğe bağlı fotoğraf) aşı ve muayene geçmişini ve çakışma kontrollü randevu süreçlerini dijital ortamda güvenli biçimde yönetmektir.

### Temel İşlevler ve Roller (`ASP.NET Core Identity`)
- **Admin:** Klinik tanımlamaları, hizmet yönetimi (6 hizmet: süre ve ücretleriyle), veteriner hekim yönetimi (8 uzman hekim ve haftalık müsaitlik saatleri), kullanıcı/rol yönetimi, tüm randevu ve aşı kayıtları ile hizmet türüne göre ciro raporlarını yönetir.
- **Veteriner:** Yalnızca kendi adına atanmış randevuları onaylar veya reddeder, tamamlanan randevular için muayene notu girer, kendi müsaitlik saatlerini yönetir ve yalnızca kendi adına kayıtlı aşı takvimini görüntüler/yönetir.
- **Üye (Hayvan Sahibi):** Sisteme kayıt olur, birden fazla evcil hayvan ekler, uygun saatlere randevu alır ve yalnızca kendi hayvanlarının aşı geçmişini, randevularını ve muayene notlarını görüntüler (adres çubuğunda `id` değiştirerek başka bir üyenin kaydına erişemez).
- **Ortak Servis Katmanı (`Services/`):** MVC sayfaları, REST API uçları ve MCP araçları aynı iş kurallarını (`AppointmentService`, `VaccinationService`, `VeterinarianService`) kullanır.
- **Kullanılan Teknolojiler:** ASP.NET Core MVC (.NET 10 LTS), C#, Entity Framework Core (Code First, Migration), LINQ, SQL Server (LocalDB), ASP.NET Core Identity, REST API (DTO), MCP (JSON-RPC 2.0 Streamable HTTP), Bootstrap 5, HTML5, CSS3, JavaScript, jQuery.

---

## 2. Veritabanı Modeli (ER Diyagramı)

Veritabanı **Entity Framework Core – Code First** yaklaşımıyla oluşturulmuştur. `Veterinarian` ve `Service` arasındaki çoktan çoğa ilişki `VeterinarianService` ara tablosu ile kurulmuştur. SQL Server'da çoklu silme çakışmasını (*multiple cascade paths*) önlemek için `Appointment` ilişkilerinde `DeleteBehavior.Restrict` kullanılmıştır.

### ER Diyagramı Görseli
![ER Diagram](docs/screenshots/er-diagram.png)

### Tablolar ve İlişkiler (Mermaid ER Diyagramı)
```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string McpApiKey UK
    }

    Clinic {
        int Id PK
        string Name
        string Address
        time OpeningTime
        time ClosingTime
        string WorkingDays
    }

    Service {
        int Id PK
        string Name
        int Duration
        decimal Price
        bool IsActive
        int ClinicId FK
    }

    Veterinarian {
        int Id PK
        string FullName
        string Specialty
        bool IsActive
        int ClinicId FK
        string UserId FK
    }

    VeterinarianService {
        int VeterinarianId PK, FK
        int ServiceId PK, FK
    }

    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }

    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        datetime BirthDate
        decimal Weight
        string PhotoPath
        string OwnerId FK
    }

    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        datetime DateAdministered
        datetime NextDueDate
        int VeterinarianId FK
        string Notes
    }

    Appointment {
        int Id PK
        int PetId FK
        int ServiceId FK
        int VeterinarianId FK
        datetime AppointmentDate
        int DurationMinutes
        decimal Price
        int Status
        string Notes
        string ExaminationNote
    }

    ApplicationUser ||--o{ Pet : "sahiptir (Cascade)"
    ApplicationUser ||--o| Veterinarian : "hesap baglantisi (SetNull)"
    Clinic ||--o{ Service : "sunar (SetNull)"
    Clinic ||--o{ Veterinarian : "calistirir (SetNull)"
    Veterinarian ||--o{ VeterinarianService : "verir (Cascade)"
    Service ||--o{ VeterinarianService : "atanir (Cascade)"
    Veterinarian ||--o{ VeterinarianAvailability : "musaitlik (Cascade)"
    Pet ||--o{ Vaccination : "asi kaydi (Cascade)"
    Veterinarian ||--o{ Vaccination : "uygular (SetNull)"
    Pet ||--o{ Appointment : "randevusu (Restrict)"
    Service ||--o{ Appointment : "icerir (Restrict)"
    Veterinarian ||--o{ Appointment : "bakar (Restrict)"
```

### Tablo Açıklamaları
- **`AspNetUsers` (`ApplicationUser`):** Kullanıcı bilgileri (`FullName`) ve kişiye özel MCP/API erişim anahtarı (`McpApiKey`).
- **`Clinics`:** Klinik adı, adresi, çalışma günleri ve açılış-kapanış saatleri.
- **`Services`:** Sunulan hizmetler, dakika cinsinden süre (`Duration`) ve ücret (`Price`).
- **`Veterinarians`:** Hekim bilgileri, uzmanlık alanı (`Specialty`), klinik bağlantısı ve giriş hesabı (`UserId`).
- **`VeterinarianServices`:** Hekim ve hizmet arasındaki çoktan çoğa bağlantı tablosu.
- **`VeterinarianAvailabilities`:** Her hekimin haftanın günlerine göre müsaitlik başlangıç ve bitiş saatleri.
- **`Pets`:** Evcil hayvan adı, türü, ırkı, doğum tarihi, kilosu (`Weight`), fotoğraf yolu (`PhotoPath`) ve sahibi (`OwnerId`).
- **`Vaccinations`:** Aşı adı, yapıldığı tarih, bir sonraki doz tarihi, uygulayan hekim ve notlar.
- **`Appointments`:** Tarih/saat, süre, ücret, durum (`Bekliyor`, `Onaylandı`, `Reddedildi`, `Tamamlandı`, `İptal Edildi`), randevu notu ve hekim muayene notu (`ExaminationNote`).

---

## 3. Ekran Görüntüleri

### Admin Dashboard
![Admin Dashboard](docs/screenshots/admin-dashboard.png)

### Randevu Yönetimi
![Randevu Yönetimi](docs/screenshots/randevu-yonetimi.png)

### Evcil Hayvan Yönetimi
![Evcil Hayvan Yönetimi](docs/screenshots/evcil-hayvan-yonetimi.png)

### Aşı Takibi
![Aşı Takibi](docs/screenshots/asi-takibi.png)

### Veteriner ve Hizmet Yönetimi
![Veteriner ve Hizmet Yönetimi](docs/screenshots/veteriner-hizmet-yonetimi.png)

### Kullanıcı Girişi
![Kullanıcı Girişi](docs/screenshots/kullanici-girisi.png)

---

## 4. REST API

Tüm REST API uçları **entity yerine DTO** döndürür, **LINQ** sorguları ile filtreleme yapar ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`, `409`) kullanır. Korumalı uçlar hem **Cookie** hem de **`Authorization: Bearer <token>` / `X-Api-Key`** başlığını destekler.

### API Uç Noktaları (Endpoints)

| Metot | Uç Nokta | Yetki | Açıklama | Durum Kodları |
|---|---|---|---|---|
| `GET` | `/api/veterinarians?specialty=&serviceId=` | Açık | Aktif hekimleri uzmanlık/hizmete göre LINQ ile filtreler | `200` |
| `GET` | `/api/veterinarians/{id}` | Açık | Seçilen hekimin detay DTO bilgisini döner | `200`, `404` |
| `GET` | `/api/veterinarians/available?serviceId=1&date=2026-12-21` | Açık | Belirli tarih ve hizmet için boş hekim ve saatleri getirir | `200`, `400`, `404` |
| `GET` | `/api/vaccinations/pet/{petId}` | Giriş Gerekli | Hayvanın geçmiş ve yaklaşan aşılarını döner | `200`, `401`, `403`, `404` |
| `GET` | `/api/vaccinations/by-name?petName=Pamuk` | Giriş Gerekli | Hayvan adına göre aşı takvimini döner | `200`, `400`, `401`, `404` |
| `GET` | `/api/appointments?status=` | Giriş Gerekli | Kullanıcının rolüne göre randevularını listeler | `200`, `401` |
| `POST` | `/api/appointments` | Giriş Gerekli | Çakışma kontrolü ile `Bekliyor` randevu oluşturur | `201`, `400`, `401`, `403`, `404`, `409` |
| `GET` | `/api/reports/revenue?startDate=&endDate=` | Admin | Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ `GroupBy`) | `200`, `400`, `401`, `403` |

### Örnek REST API – GET (`Uygun Hekim ve Saatler`)
**Request:**
```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-21 HTTP/1.1
Host: localhost:7156
```

**Response (`200 OK`):**
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Ayşe Yılmaz",
    "specialty": "Küçük Hayvan ve İç Hastalıkları",
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "price": 600.00,
    "date": "2026-12-21",
    "availableSlots": ["09:00", "09:30", "10:00", "10:30"]
  }
]
```

![REST API – GET Doğrulama Testi](docs/screenshots/rest-api-get.png)
*Not: Yukarıdaki canlı testte aktif olmayan/silinmiş `serviceId=1` için API'nin beklenen `404 Not Found` durum kodunu ve açıklayıcı JSON hata mesajını döndürdüğü görülmektedir.*

### Örnek REST API – POST (`Randevu Oluşturma`)
**Request:**
```http
POST /api/appointments HTTP/1.1
Host: localhost:7156
Content-Type: application/json
Authorization: Bearer <KISISEL_TOKEN>

{
  "petId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "appointmentDate": "2026-12-21T10:00:00",
  "notes": "Genel kontrol randevusu"
}
```

**Response (`201 Created`):**
```json
{
  "id": 12,
  "petId": 1,
  "petName": "Pamuk",
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "veterinarianId": 1,
  "veterinarianName": "Ayşe Yılmaz",
  "appointmentDate": "2026-12-21T10:00:00",
  "durationMinutes": 30,
  "price": 600.00,
  "statusDisplay": "Bekliyor"
}
```

*(Örnek POST isteği için `Authorization: Bearer <KISISEL_TOKEN>` başlığı zorunludur; çakışma durumunda `409 Conflict`, geçersiz/aktif olmayan hizmet durumunda `404 Not Found` döndürülür.)*

---

## 5. MCP Araçları

Uygulama `/mcp` adresinde yetkilendirme ile korunan (`Authorization: Bearer <token>` / `X-Api-Key`, yetkisiz istekte `401 Unauthorized`) bir **MCP (Model Context Protocol)** sunucusu sunar. Tüm araçlar MVC ve REST API ile **aynı servis katmanını** kullanır ve yalnızca oturum açmış kullanıcının yetkili olduğu verileri döndürür.

| Araç Adı | Tür | Parametreler | Görevi |
|---|---|---|---|
| `hizmetleri_listele` | Okuma | *(yok)* | Klinikteki aktif hizmetleri (ID, ad, süre, ücret) listeler |
| `evcil_hayvanlarim` | Okuma | *(yok)* | Yalnızca oturum açmış kullanıcının kayıtlı evcil hayvanlarını listeler |
| `uygun_saatler` | Okuma | `hizmetId` (int), `tarih` (`yyyy-MM-dd`) | O gün seçilen hizmet için boş olan hekim ve saatleri listeler |
| `asi_takvimi` | Okuma | `hayvanAdi` (string) | Evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür |
| `randevu_olustur` | **Veri Yazan** | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarihSaat`, `notlar?` | `Bekliyor` durumunda randevu oluşturur; çakışma veya müsaitlik sorunu varsa nedenini açıklar |

---

## 6. MCP İstemcisi Testleri

Aşağıda `/mcp` ucuna kişisel `Bearer` token ile erişim ekranı ve yapılan araç çağrılarının ekran görüntüleri yer almaktadır.

### MCP Bağlantı ve Yetkilendirme Paneli (`/McpSettings`)
![MCP Ayarları](docs/screenshots/mcp-ayarlari.png)

### MCP – `hizmetleri_listele` (HTTP 200 – Başarılı Araç Çağrısı)
![MCP – hizmetleri_listele](docs/screenshots/mcp-hizmetleri-listele.png)

### MCP – `randevu_olustur` (Doğrulama / Hata Kontrolü)
![MCP – randevu_olustur](docs/screenshots/mcp-randevu-olustur.png)
*Not: Geçersiz/aktif olmayan `hizmetId=1` ile gönderilen çağrıda araç, ortak `AppointmentService` iş kuralları gereği `isError: true` ve açıklayıcı Türkçe neden döndürmektedir.*
