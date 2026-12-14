# Klik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci:** Yasin Durak — `B241200067`
- **Ders Grubu:** `ISE309 A Grubu`
- **GitHub Deposu:** https://github.com/yasindev9/klik_ISE309

---

## 1. Proje Hakkında ve Sistem Rolleri

**Klik**, birden fazla şehir ve şubede hizmet veren veteriner kliniklerinin tek merkezden yönetilebildiği, evcil hayvan sahiplerinin uygun hekim ve müsait saatlere göre randevu alabildiği, veteriner hekimlerin randevu onay ve muayene/aşı takibini gerçekleştirdiği **ASP.NET Core MVC** tabanlı bir web uygulamasıdır.

Sistem yalnızca web arayüzüyle sınırlı kalmaz; aynı iş kurallarını paylaşan bir **REST API** katmanı ve yapay zekâ asistanlarının doğrudan uygulama verisiyle güvenli biçimde etkileşebilmesi için bir **MCP (Model Context Protocol)** sunucusu içerir.

### Kullanıcı Rolleri ve Yetki Sınırları

| Rol | Kimdir? | Sistemdeki Yetkileri |
| :--- | :--- | :--- |
| **`Admin`** | Sistem Yöneticisi | Tüm klinikleri ve 7 günlük çalışma saatlerini yönetir; hizmetleri, uzmanlık alanlarını ve veteriner hekim hesaplarını tanımlar; hekim müsaitlik dilimlerini düzenler; tüm randevu/aşı kayıtlarını görür ve REST API tabanlı Raporlar panelinden ciro analizlerini izler. |
| **`Veterinarian`** | Veteriner Hekim | Yalnızca **kendisine ait** randevuları görüntüler, `Bekliyor` durumundaki randevuları onaylar veya reddeder, onaylı randevulara muayene notu girerek tamamlar ve evcil hayvanlara aşı kaydı ekler/günceller. |
| **`Member`** | Hayvan Sahibi (Üye) | Sisteme kayıt olur, birden fazla evcil hayvan (fotoğraf dahil) tanımlar, seçtiği klinik/hizmet/hekim için uygun saatlere randevu oluşturur, kendi randevularını iptal edebilir ve yalnızca kendi hayvanlarının aşı geçmişi ile muayene notlarını görüntüler. |

> **Güvenlik ve IDOR Koruması:** Tüm MVC sayfaları, REST API uçları ve MCP araçları iş katmanında sahiplik doğrulaması yapar. Bir `Member` adres çubuğundan veya API/MCP isteğinden ID değiştirerek başka bir üyenin evcil hayvanına, aşı kayıtlarına ya da randevusuna erişemez.

---

## 2. Kullanılan Teknolojiler

| Katman / Alan | Teknoloji / Paket | Kullanım Amacı |
| :--- | :--- | :--- |
| **Platform** | `.NET 10.0 (LTS)` / `C#` | Ana çalışma zamanı ve programlama dili |
| **Web & API** | `ASP.NET Core MVC` + `[ApiController]` | Sunucu taraflı Razor sayfaları ve JSON tabanlı REST API uçları |
| **Veri Erişimi** | `Entity Framework Core 10.0.15` (Code First, Migration) + `LINQ` | İlişkisel veritabanı modelleme, sorgulama ve gruplama raporları |
| **Veritabanı** | `Microsoft SQL Server` | Kalıcı ilişkisel veri depolama (`KlikVetDB`) |
| **Kimlik & Güvenlik** | `ASP.NET Core Identity 10.0.15` + `JwtBearer 10.0.15` | Cookie tabanlı MVC oturumu, rol bazlı yetkilendirme ve MCP için Bearer JWT |
| **Yapay Zekâ Entegrasyonu** | `ModelContextProtocol.AspNetCore 2.4.1` | Streamable HTTP üzerinden AI istemcilerine araç sunan resmi MCP C# SDK'sı |
| **Ön Yüz (Front-End)** | `Bootstrap 5`, `HTML5`, `CSS3`, `JavaScript`, `jQuery` | Özel tema tasarımı, dinamik AJAX/Fetch çağrıları ve istemci tarafı doğrulama |

---

## 3. 4 Katmanlı Mimari ve Kod Yapısı

Proje, sorumlulukların net biçimde ayrıldığı **4 katmanlı Solution (`Klik_ISE309.slnx`)** mimarisiyle geliştirilmiştir. En kritik mimari ilke; **MVC sayfalarının, REST API uçlarının ve MCP araçlarının aynı `Klik.Business` servis katmanını kullanmasıdır**. Böylece randevu çakışma hesabı, müsaitlik doğrulaması ve IDOR kontrolleri tek merkezde yazılır.

```mermaid
flowchart LR
    subgraph Presentation["4. Klik.Web (Sunum Katmanı)"]
        MVC["MVC Controllers & Razor Views"]
        API["REST API Controllers (/api/*)"]
        MCP["MCP Tools (/mcp)"]
    end

    BUS["3. Klik.Business\n(İş Kuralları & Servisler)"]
    DAL["2. Klik.DataAccess\n(ApplicationDbContext, Fluent API, Seed)"]
    ENT["1. Klik.Entities\n(Domain Entities, Enums, DTOs, Interfaces)"]
    DB[("SQL Server")]

    MVC --> BUS
    API --> BUS
    MCP --> BUS
    BUS --> DAL
    DAL --> DB
    MVC -.-> ENT
    API -.-> ENT
    MCP -.-> ENT
    BUS -.-> ENT
    DAL -.-> ENT
```

### Katmanların Görevleri

1. **`Klik.Entities` (Çekirdek Sözleşme ve Varlık Katmanı)**
   - **Varlıklar ve Sabitler:** Ortak `Id`, `CreatedAt`, `IsDeleted`, `DeletedAt` alanlarını taşıyan `BaseEntity`; `IdentityUser` türevi `ApplicationUser`; `Clinic`, `ClinicWorkingHour`, `Service`, `Specialty`, `Veterinarian`, `VeterinarianSpecialty`, `VeterinarianService`, `VetAvailability`, `Pet`, `VaccinationRecord`, `Appointment`; `AppointmentStatus` enum'u (`Pending`, `Approved`, `Rejected`, `Completed`, `Cancelled`) ve `AppRoles` sabitleri.
   - **Taşıma ve Sözleşmeler:** Dış katmanlara entity sızdırmamak için `DTOs/` (`ClinicDtos`, `ServiceDtos`, `SpecialtyDtos`, `VetDtos`, `PetDtos`, `VaccinationDtos`, `AppointmentDtos`, `ReportDtos`), ortak dönüş zarfı `ServiceResult` / `ServiceResult<T>` ve servis arayüzleri (`Interfaces/`).

2. **`Klik.DataAccess` (Veri Erişim Katmanı)**
   - **`Context/ApplicationDbContext.cs`:** `IdentityDbContext<ApplicationUser>` sınıfından türeyerek Identity tabloları ile alan tablolarını birleştirir ve `ApplyConfigurationsFromAssembly` ile tüm konfigürasyonları otomatik uygular.
   - **`Configurations/`:** Her varlık için `IEntityTypeConfiguration<T>` sınıfları (alan uzunlukları, `decimal` hassasiyetleri, unique indeksler ve SQL Server multiple cascade path sorunlarını önleyen `Restrict` / `SetNull` silme davranışları).
   - **`Migrations/` & `Seed/DbInitializer.cs`:** Code First migration geçmişi ile uygulama başlangıcında rolleri (`Admin`, `Veterinarian`, `Member`), ödevde istenen `Admin` hesabını ve 4 şehir / 10 klinik içeren idempotent demo verilerini oluşturan tohumlayıcı.
   - **`DependencyInjection.cs`:** `AddDataAccess()` extension metodu ile `UseSqlServer` bağlantısını kurar.

3. **`Klik.Business` (İş Kuralları ve Servis Katmanı)**
   - **`ClinicService` & `ServiceCatalogService` & `SpecialtyService`:** Klinik CRUD, 7 günlük varsayılan çalışma saati oluşturma, açılış/kapanış tutarlılığı ve aktif kaydı bulunan varlıklarda soft-delete koruması.
   - **`VetService`:** DB transaction içinde veteriner hesabı (`UserManager` + `Veterinarian` rolü) oluşturma, hekime yalnızca kendi kliniğindeki hizmetlerin atanabilmesini zorunlu kılma ve kliniğin çalışma saatleri içinde çakışmasız müsaitlik dilimi yönetimi.
   - **`PetService` & `VaccinationService`:** Evcil hayvan ve aşı kayıtlarında sahiplik (IDOR) kontrolü, tarih tutarlılığı (`NextDoseDate >= AdministeredDate`) ve hekim bazlı otomatik kayıt.
   - **`AppointmentService`:** Kliniğin çalışma saati, hekimin müsaitlik penceresi, **hizmet süresi dahil aralık çakışması** (`reqStart < existingEnd && existingStart < reqEnd`) ve aynı hayvanın çakışan randevularını kontrol ederek `15` dakikalık adımlarla boş slotları hesaplar; onay/red/iptal/muayene notu akışını yönetir.
   - **`ReportService`:** Klinik/uzmanlık filtreli hekim arama, tarihe ve hizmete göre boş hekim bulma, geçmiş/yaklaşan aşı özeti ve LINQ `GroupBy` tabanlı hizmet cirosu raporlarını üretir.

4. **`Klik.Web` (Sunum, API ve MCP Katmanı)**
   - **MVC Controller'lar ve ViewModel'ler:** `AccountController`, `HomeController`, `ClinicsController`, `ServicesController`, `SpecialtiesController`, `VeterinariansController`, `PetsController` (fotoğraf yükleme doğrulamalı), `VaccinationsController`, `AppointmentsController` (AJAX zincirleme seçim) ve `ReportsController`.
   - **REST API Controller'lar (`Controllers/Api/`):** `ReportsApiController`, `AppointmentsApiController` ve `AuthApiController` (`/api/reports/*`, `/api/appointments/*`, `/api/auth/token`).
   - **MCP Sunucusu (`McpTools/KlikVetTools.cs` & `Services/JwtTokenService.cs`):** Streamable HTTP `/mcp` ucu üzerinden Bearer JWT / Cookie yetkisiyle 6 MCP aracını sunar.
   - **Ön Yüz (`Views/`, `wwwroot/css/site.css`, `Helpers/DisplayHelper.cs`):** Bootstrap 5 üzerine özel teal tema, rol bazlı ana sayfa özeti, istemci/sunucu taraflı validation ve Türkçe durum/gün yardımcıları.

---

## 4. Veritabanı Modeli ve ER Diyagramı

Veritabanı **Entity Framework Core Code First** yaklaşımı ile modellenmiştir (`InitialCreate` migration'ı). `Klik.Entities` içerisindeki **11 alan (domain) tablosu** ve ASP.NET Core Identity altyapısına ait **7 kimlik/rol tablosu** (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`) olmak üzere SQL Server'da toplam **18 tablo** yer alır.

```mermaid
erDiagram
    ApplicationUser {
        string Id PK
        string FullName
        string Email UK
        datetime CreatedAt
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
        bool IsActive
        bool IsDeleted
    }

    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        int DayOfWeek
        time OpenTime
        time CloseTime
        bool IsClosed
    }

    Service {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    Specialty {
        int Id PK
        string Name UK
        string Description
    }

    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string FullName
        string Title
        string Bio
        bool IsActive
    }

    VeterinarianSpecialty {
        int VeterinarianId PK,FK
        int SpecialtyId PK,FK
    }

    VeterinarianService {
        int VeterinarianId PK,FK
        int ServiceId PK,FK
    }

    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsActive
    }

    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        string VaccineName
        date AdministeredDate
        date NextDoseDate
        string Notes
    }

    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime AppointmentDateTime
        int DurationMinutes
        decimal Price
        int Status
        string OwnerNote
        string ExaminationNote
    }

    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o| Veterinarian : "hesap eslesmesi"
    Clinic ||--o{ ClinicWorkingHour : "calisma saati"
    Clinic ||--o{ Service : "hizmet sunar"
    Clinic ||--o{ Veterinarian : "hekim calistirir"
    Veterinarian ||--o{ VeterinarianSpecialty : "uzmanlik"
    Specialty ||--o{ VeterinarianSpecialty : "hekimler"
    Veterinarian ||--o{ VeterinarianService : "verdigi hizmet"
    Service ||--o{ VeterinarianService : "atanan hekim"
    Veterinarian ||--o{ VetAvailability : "musaitlik penceresi"
    Pet ||--o{ VaccinationRecord : "asi gecmisi"
    Veterinarian |o--o{ VaccinationRecord : "uygulayan hekim"
    Pet ||--o{ Appointment : "randevu alir"
    Veterinarian ||--o{ Appointment : "muayene eder"
    Service ||--o{ Appointment : "secilen hizmet"
```

### Tasarım Notları ve İlişki Kuralları

- **Soft Delete (`BaseEntity`):** `Id`, `CreatedAt`, `IsDeleted` ve `DeletedAt` alanlarını içeren `BaseEntity` mirası sayesinde `ApplicationDbContext` seviyesinde global `!IsDeleted` filtresi uygulanır; silinen klinik/hizmet/randevu kayıtları geçmiş raporları bozmaz.
- **Randevu Anlık Kopya (`Snapshot`) Alanları:** `Appointment` tablosu randevu oluşturulduğu andaki `DurationMinutes` ve `Price` değerlerini kendi üzerinde saklar. İleride hizmet ücreti veya süresi güncellense bile geçmiş ciro ve randevu kayıtları değişmez.
- **Silme Davranışları (`DeleteBehavior`):**
  - `Clinic -> ClinicWorkingHour`, `Clinic -> Service`, `Pet -> VaccinationRecord` ve çoka-çok ara tablolarda hekim silinmesi: `Cascade`.
  - `Veterinarian -> VaccinationRecord`: `SetNull` (hekim sistemden ayrılsa bile hastanın aşı kaydı korunur).
  - `ApplicationUser -> Pet`, `Clinic -> Veterinarian`, `Pet / Veterinarian / Service -> Appointment` ve `Service -> VeterinarianService`: `Restrict` (tarihsel randevu ve hasta geçmişi korunur).
- **Tekil İndeksler:** `(ClinicId, DayOfWeek)`, `Veterinarian.UserId`, `Specialty.Name` alanları üzerinde benzersiz (`Unique`) indeks tanımlanmıştır.

---

## 5. Uygulama Ekran Görüntüleri

| Misafir Ana Sayfası & Şehir Bazlı Klinik Keşfi | Yönetici (Admin) Paneli |
| :---: | :---: |
| ![Misafir Ana Sayfasi](docs/screenshots/Screenshot%202026-12-14%20162557.png) | ![Admin Paneli](docs/screenshots/Screenshot%202026-12-14%20162607.png) |
| *4 şehir · 10 aktif klinik vitrini, şehir filtreleme ve 3 adımda randevu akışı* | *Canlı KPI kartları (10 Klinik, 19 Hekim, 6 Bekleyen Randevu, 9.200 ₺ Ciro)* |

| Üye Paneli (Evcil Hayvan & Randevu Özeti) | MCP Token & Bağlantı Bilgisi Ekranı |
| :---: | :---: |
| ![Uye Paneli](docs/screenshots/Screenshot%202026-12-14%20162548.png) | ![MCP Token Ekrani](docs/screenshots/Screenshot%202026-12-14%20162622.png) |
| *Kullanıcının kendi hayvanları (`Pamuk`, `Karabaş`, `Boncuk`) ve randevu durumları* | *Giriş yapmış kullanıcıya özel JWT Bearer token üretimi ve MCP Inspector rehberi* |

---

## 6. REST API Uçları ve Örnek İstek / Cevaplar

Tüm API denetleyicileri (`Klik.Web/Controllers/Api/`) EF Core varlıklarını doğrudan dışarı açmak yerine `Klik.Entities/DTOs/` altında tanımlı DTO sınıflarını döner. `/api/*` isteklerinde yetkisiz erişimler login sayfasına `302` yönlendirmesi yapmak yerine doğrudan `401 Unauthorized` / `403 Forbidden` yanıtı verir.

### Uç Nokta (Endpoint) Listesi

| Metot | Yol | Yetki | Dönen DTO / Yapı | Durum Kodları |
| :--- | :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/token` | `AllowAnonymous` | JWT Bearer token & kullanıcı rolleri | `200`, `401` |
| `GET` | `/api/reports/veterinarians?clinicId=&specialtyId=` | `AllowAnonymous` | `List<VetListDto>` | `200` |
| `GET` | `/api/reports/available-vets?serviceId=&date=` | `AllowAnonymous` | `List<VetAvailabilitySearchResultDto>` | `200`, `400`, `404` |
| `GET` | `/api/reports/pets/{petId}/vaccinations` | `Authorize` *(IDOR korumalı)* | `PetVaccinationSummaryDto` | `200`, `400`, `401`, `404` |
| `GET` | `/api/reports/revenue?clinicId=&startDate=&endDate=` | `Authorize (Admin)` | `List<ServiceRevenueReportDto>` | `200`, `400`, `401`, `403` |
| `GET` | `/api/reports/summary` | `Authorize (Admin)` | `DashboardSummaryDto` | `200`, `401`, `403` |
| `GET` | `/api/appointments` | `Authorize` *(Role göre kapsamlı)* | `List<AppointmentListDto>` | `200`, `401` |
| `GET` | `/api/appointments/{id}` | `Authorize` *(IDOR korumalı)* | `AppointmentListDto` | `200`, `401`, `404` |
| `POST` | `/api/appointments` | `Authorize (Admin, Member)` | `AppointmentListDto` | `201`, `400`, `401`, `403` |

> **Ön Yüz Tüketimi:** `Appointments/Create` randevu oluşturma ekranı klinik -> hizmet -> hekim -> tarih zincirinde boş slotları AJAX ile dinamik olarak çeker; `/api/reports/*` ve `/api/appointments/*` uçları ise dış istemciler ve raporlama ekranlarıyla aynı `Klik.Business` servis katmanını paylaşır.

### Örnek İstek ve Cevaplar

#### 1) Belirli Hizmet ve Tarihe Göre Müsait Hekimleri Sorgulama (`200 OK`)

**İstek:**
```http
GET /api/reports/available-vets?serviceId=1&date=2026-12-16 HTTP/1.1
Host: localhost:5153
```

**Cevap (`200 OK`):**
```json
[
  {
    "veterinarianId": 1,
    "fullName": "Ayşe Yılmaz",
    "title": "Uzman Vet. Hekim",
    "clinicName": "Klik Serdivan Veteriner Kliniği",
    "availableSlots": [
      {
        "startTime": "09:00:00",
        "endTime": "09:30:00",
        "displayText": "09:00 - 09:30"
      },
      {
        "startTime": "09:15:00",
        "endTime": "09:45:00",
        "displayText": "09:15 - 09:45"
      }
    ]
  }
]
```

#### 2) Randevu Oluşturma (`201 Created` ve Çakışma Durumunda `400 Bad Request`)

**İstek:**
```http
POST /api/appointments HTTP/1.1
Host: localhost:5153
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "petId": 1,
  "veterinarianId": 1,
  "serviceId": 1,
  "appointmentDateTime": "2026-12-16T10:30:00",
  "ownerNote": "Yıllık genel kontrol"
}
```

**Başarılı Cevap (`201 Created`):**
```json
{
  "id": 19,
  "petId": 1,
  "petName": "Pamuk",
  "ownerId": "user-id",
  "ownerName": "Zeynep Demir",
  "clinicId": 1,
  "clinicName": "Klik Serdivan Veteriner Kliniği",
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "veterinarianId": 1,
  "veterinarianName": "Ayşe Yılmaz",
  "appointmentDateTime": "2026-12-16T10:30:00",
  "durationMinutes": 30,
  "price": 650.00,
  "status": 0,
  "ownerNote": "Yıllık genel kontrol",
  "examinationNote": null
}
```

**Çakışma / Kural İhlali Cevabı (`400 Bad Request`):**
```json
{
  "error": "Seçilen saat aralığı (hizmet süresi dahil) hekimin başka bir randevusu ile çakışmaktadır."
}
```

---

## 7. Yapay Zekâ Entegrasyonu — MCP Sunucusu

`Klik.Web`, resmi `ModelContextProtocol.AspNetCore` (`2.4.1`) kütüphanesiyle Streamable HTTP protokolü üzerinden **`/mcp`** adresinde bir MCP sunucusu barındırır. Tüm araçlar MVC ve REST API ile aynı `Klik.Business` servis katmanını kullanır.

### Güvenlik ve Kullanıcı İzolasyonu (`McpAuth`)

- `/mcp` uç noktası `"McpAuth"` yetkilendirme politikasıyla korunur; hem JWT `Bearer` token hem de `Identity.Application` çerezi ile doğrulama kabul eder.
- Giriş yapmış kullanıcının `NameIdentifier` claim'i okunarak her araç çağrısı yalnızca o kullanıcıya ait kayıtlarla (`hayvanlarim`, `asi_takvimi`, `randevularim`, `randevu_olustur`) sınırlandırılır.
- Kullanıcılar `/Account/McpToken` sayfasından kendilerine özel `Bearer` JWT üretebilir. MCP Inspector'ın lokal HTTP bağlantısını sorunsuz kurabilmesi için `/mcp` yolu HTTPS yönlendirmesi dışında bırakılmıştır (`http://localhost:5153/mcp`).

### Sunulan MCP Araçları (`KlikVetTools.cs`)

| Araç Adı | Parametreler | Tip | İşlevi |
| :--- | :--- | :--- | :--- |
| `hizmetleri_listele` | `int? klinikId = null` | Okuma | Aktif klinikleri ve sundukları hizmetleri (`hizmetId`, süre, ücret) listeler. |
| `hayvanlarim` | *Yok* | Okuma | Giriş yapmış kullanıcının kayıtlı evcil hayvanlarını (`petId`, ad, tür, ırk) döner. |
| `uygun_saatler` | `int hizmetId, string tarih` | Okuma | Seçilen hizmet ve tarih için boş olan veteriner hekimleri ve saat dilimlerini hesaplar. |
| `asi_takvimi` | `string hayvanAdi` | Okuma | Kullanıcının belirttiği evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını getirir (IDOR korumalı). |
| `randevularim` | *Yok* | Okuma | Kullanıcının (veya hekim/admin kapsamındaki) mevcut randevularını ve durumlarını listeler. |
| `randevu_olustur` | `int petId, int hizmetId, int veterinerId, string tarihSaat, string? not = null` | **Yazma** | Çalışma saati, müsaitlik ve süre çakışması kurallarını doğrulayarak `Bekliyor` (`Pending`) randevu oluşturur. |

### MCP Inspector Doğrulama Ekran Görüntüleri (`v1.0.9` — `http://localhost:5153/mcp`)

| Aşı Takvimi Sorgusu (`asi_takvimi` — Başarılı) | Kullanıcı İzolasyonu / IDOR Kontrolü (`asi_takvimi`) |
| :---: | :---: |
| ![MCP asi_takvimi Pamuk](docs/screenshots/Screenshot%202026-12-14%20161808.png) | ![MCP IDOR Kontrolu](docs/screenshots/Screenshot%202026-12-14%20161819.png) |
| *`uye@klikvet.com` token'ı ile kendi hayvanı `Pamuk` için aşı özeti yanıtı* | *Başka üyeye ait `Minik` sorgulandığında erişim reddi / bulunamadı yanıtı* |

| Müsait Saat Hesaplama (`uygun_saatler`) | Randevu Oluşturma Çakışma Kontrolü (`randevu_olustur`) |
| :---: | :---: |
| ![MCP uygun_saatler](docs/screenshots/Screenshot%202026-12-14%20161847.png) | ![MCP randevu_olustur Cakisma](docs/screenshots/Screenshot%202026-12-14%20162234.png) |
| *`hizmetId=1`, `tarih=2026-12-16` için boş veteriner ve slot listesi* | *`2026-12-16 14:00` isteğinde hizmet süresi dahil çakışma tespiti ve açıklamalı mesaj* |

---

## 8. Kurulum, Çalıştırma ve Demo Hesaplar

### Gereksinimler

- **.NET 10 SDK** (`net10.0`)
- **Microsoft SQL Server** (veya LocalDB)
- *(Opsiyonel MCP testi için)* Node.js (`npx @modelcontextprotocol/inspector`)

### Gizli Anahtarlar ve Veritabanı Yapılandırması

Güvenlik gereği veritabanı bağlantı cümlesi ve JWT imza anahtarı repoda tutulmaz; `dotnet user-secrets` üzerinden yapılandırılır (`Klik.Web` proje dizini içinde):

```powershell
cd Klik.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=KlikVetDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Key" "en-az-32-karakterlik-guclu-bir-imza-anahtari"
```

### Uygulamayı Çalıştırma

Uygulama açılışında `DbInitializer` otomatik olarak EF Core migration'larını uygular ve veritabanı boşsa örnek klinikler, hizmetler, hekimler, üyeler, evcil hayvanlar, aşılar ve randevuları oluşturur:

```powershell
dotnet run --project Klik.Web
```

- **Web Arayüzü (HTTPS):** `https://localhost:7168`
- **Web Arayüzü / MCP Ucu (HTTP):** `http://localhost:5153` · `http://localhost:5153/mcp`
- **MCP Inspector ile Test:**

```powershell
npx @modelcontextprotocol/inspector
```
*(Transport Type: `Streamable HTTP`, URL: `http://localhost:5153/mcp`, Custom Header `Authorization: Bearer <McpToken>`)*

### Demo Kullanıcı Hesapları

Tüm demo hesapların şifresi **`sau`** şeklindedir:

| Rol | E-posta | Şifre | Açıklama / Örnek Kapsam |
| :--- | :--- | :--- | :--- |
| **Admin** | `b241200067@sakarya.edu.tr` | `sau` | Tüm klinikler, hizmetler, hekimler, kullanıcı yönetimi ve ciro raporları |
| **Veteriner** | `dr.ayse@klikvet.com` | `sau` | Serdivan klinik hekimi (`19` demo hekimden biri) |
| **Veteriner** | `dr.emre@klikvet.com` | `sau` | Kadıköy klinik hekimi |
| **Veteriner** | `dr.deniz@klikvet.com` | `sau` | Çankaya klinik hekimi |
| **Veteriner** | `dr.hakan@klikvet.com` | `sau` | Tokat klinik hekimi |
| **Üye (Member)** | `uye@klikvet.com` | `sau` | `Pamuk`, `Karabaş`, `Boncuk` adlı evcil hayvanlar |
| **Üye (Member)** | `ahmet.yilmaz@klikvet.com` | `sau` | Ek demo üye hesabı *(toplam 5 demo üye, 14 demo evcil hayvan)* |

