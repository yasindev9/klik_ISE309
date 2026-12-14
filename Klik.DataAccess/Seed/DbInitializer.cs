using Klik.DataAccess.Context;
using Klik.Entities;
using Klik.Entities.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Klik.DataAccess.Seed
{
    public static class DbInitializer
    {
        private record ServiceSeed(string Name, string Description, int DurationMinutes, decimal Price);
        private record VetSeed(
            string Email,
            string FullName,
            string Title,
            string Bio,
            string[] Specialties,
            string[] ServiceNames,
            bool WorksSaturday);
        private record ClinicSeed(
            string Name,
            string Address,
            string Phone,
            string Email,
            bool SaturdayOpen,
            TimeOnly WeekdayOpen,
            TimeOnly WeekdayClose,
            ServiceSeed[] Services,
            VetSeed[] Vets);
        private record PetSeed(
            string OwnerEmail,
            string Name,
            string Species,
            string Breed,
            DateOnly BirthDate,
            decimal WeightKg,
            (string Vaccine, int MonthsAgo, int? NextDaysFromNow, string VetEmail, string Notes)[] Vaccines);

        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            await context.Database.MigrateAsync();

            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await EnsureRolesAsync(roleManager);

            await EnsureUserWithRoleAsync(
                userManager,
                email: "b241200067@sakarya.edu.tr",
                password: "sau",
                fullName: "Yasin Durak",
                role: AppRoles.Admin);

            if (await context.Clinics.CountAsync() >= 10)
            {
                return;
            }

            await SeedDemoDataAsync(context, userManager);
        }

        private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            string[] roles = [AppRoles.Admin, AppRoles.Veterinarian, AppRoles.Member];

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                    if (!roleResult.Succeeded)
                    {
                        var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                        throw new InvalidOperationException($"Role '{role}' could not be created: {errors}");
                    }
                }
            }
        }

        private static async Task<ApplicationUser> EnsureUserWithRoleAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string fullName,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"User '{email}' could not be seeded: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }

        private static async Task SeedDemoDataAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            var specialtyDefs = new (string Name, string Description)[]
            {
                ("Küçük Hayvan", "Kedi ve köpek genel sağlığı"),
                ("Cerrahi", "Yumuşak doku ve ortopedik operasyonlar"),
                ("Dermatoloji", "Deri ve alerji hastalıkları"),
                ("Diş Sağlığı", "Ağız ve diş bakımı"),
                ("Egzotik Hayvan", "Kuş, tavşan, sürüngen ve kemirgen sağlığı"),
                ("Kardiyoloji", "Kalp ve dolaşım sistemi hastalıkları"),
                ("Ortopedi", "Kas, iskelet ve travmatoloji tedavileri")
            };

            var specialtyMap = await EnsureSpecialtiesAsync(context, specialtyDefs);

            var clinicSeeds = BuildClinicSeeds();
            var vetMap = new Dictionary<string, Veterinarian>(StringComparer.OrdinalIgnoreCase);
            var clinicServiceMap = new Dictionary<string, Service>(StringComparer.OrdinalIgnoreCase);

            foreach (var cSeed in clinicSeeds)
            {
                var clinic = await EnsureClinicAsync(context, cSeed);

                var servicesByName = await EnsureClinicServicesAsync(context, clinic.Id, cSeed.Services);
                foreach (var kv in servicesByName)
                {
                    clinicServiceMap[$"{clinic.Name}|{kv.Key}"] = kv.Value;
                }

                foreach (var vSeed in cSeed.Vets)
                {
                    var vet = await EnsureVeterinarianAsync(
                        context, userManager, clinic, vSeed, specialtyMap, servicesByName);
                    vetMap[vSeed.Email] = vet;
                }
            }

            var memberDefs = new (string Email, string FullName)[]
            {
                ("uye@klikvet.com", "Zeynep Demir"),
                ("ahmet.yilmaz@klikvet.com", "Ahmet Yılmaz"),
                ("merve.kaya@klikvet.com", "Merve Kaya"),
                ("can.ozturk@klikvet.com", "Can Öztürk"),
                ("selin.arslan@klikvet.com", "Selin Arslan")
            };

            var memberMap = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);
            foreach (var (email, fullName) in memberDefs)
            {
                memberMap[email] = await EnsureUserWithRoleAsync(userManager, email, "sau", fullName, AppRoles.Member);
            }

            var petMap = await EnsurePetsAndVaccinesAsync(context, memberMap, vetMap);
            await EnsureSampleAppointmentsAsync(context, petMap, vetMap, clinicServiceMap);
        }

        private static async Task<Dictionary<string, Specialty>> EnsureSpecialtiesAsync(
            ApplicationDbContext context,
            (string Name, string Description)[] defs)
        {
            var existing = await context.Specialties.ToListAsync();
            var map = existing.ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);

            foreach (var (name, desc) in defs)
            {
                if (!map.ContainsKey(name))
                {
                    var sp = new Specialty { Name = name, Description = desc };
                    context.Specialties.Add(sp);
                    map[name] = sp;
                }
            }

            await context.SaveChangesAsync();
            return map;
        }

        private static async Task<Clinic> EnsureClinicAsync(ApplicationDbContext context, ClinicSeed seed)
        {
            var existing = await context.Clinics
                .Include(c => c.WorkingHours)
                .FirstOrDefaultAsync(c => c.Name == seed.Name);

            if (existing is not null)
            {
                return existing;
            }

            var clinic = new Clinic
            {
                Name = seed.Name,
                Address = seed.Address,
                Phone = seed.Phone,
                Email = seed.Email,
                IsActive = true
            };

            foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
            {
                var isClosed = day == DayOfWeek.Sunday || (day == DayOfWeek.Saturday && !seed.SaturdayOpen);
                var open = day == DayOfWeek.Saturday ? new TimeOnly(10, 0) : seed.WeekdayOpen;
                var close = day == DayOfWeek.Saturday ? new TimeOnly(15, 0) : seed.WeekdayClose;

                clinic.WorkingHours.Add(new ClinicWorkingHour
                {
                    DayOfWeek = day,
                    IsClosed = isClosed,
                    OpenTime = isClosed ? null : open,
                    CloseTime = isClosed ? null : close
                });
            }

            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();
            return clinic;
        }

        private static async Task<Dictionary<string, Service>> EnsureClinicServicesAsync(
            ApplicationDbContext context,
            int clinicId,
            ServiceSeed[] seeds)
        {
            var existing = await context.Services
                .Where(s => s.ClinicId == clinicId)
                .ToListAsync();

            var map = new Dictionary<string, Service>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in existing)
            {
                map.TryAdd(s.Name, s);
            }

            foreach (var item in seeds)
            {
                if (!map.ContainsKey(item.Name))
                {
                    var service = new Service
                    {
                        ClinicId = clinicId,
                        Name = item.Name,
                        Description = item.Description,
                        DurationMinutes = item.DurationMinutes,
                        Price = item.Price,
                        IsActive = true
                    };
                    context.Services.Add(service);
                    map[item.Name] = service;
                }
            }

            await context.SaveChangesAsync();
            return map;
        }

        private static async Task<Veterinarian> EnsureVeterinarianAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            Clinic clinic,
            VetSeed seed,
            Dictionary<string, Specialty> specialtyMap,
            Dictionary<string, Service> servicesByName)
        {
            var user = await EnsureUserWithRoleAsync(
                userManager, seed.Email, "sau", seed.FullName, AppRoles.Veterinarian);

            var existing = await context.Veterinarians
                .FirstOrDefaultAsync(v => v.UserId == user.Id);

            if (existing is not null)
            {
                return existing;
            }

            var vet = new Veterinarian
            {
                ClinicId = clinic.Id,
                UserId = user.Id,
                FullName = seed.FullName,
                Title = seed.Title,
                Bio = seed.Bio,
                IsActive = true
            };

            foreach (var spName in seed.Specialties)
            {
                if (specialtyMap.TryGetValue(spName, out var sp))
                {
                    vet.VeterinarianSpecialties.Add(new VeterinarianSpecialty { SpecialtyId = sp.Id });
                }
            }

            foreach (var srvName in seed.ServiceNames)
            {
                if (servicesByName.TryGetValue(srvName, out var srv))
                {
                    vet.VeterinarianServices.Add(new VeterinarianService { ServiceId = srv.Id });
                }
            }

            var clinicHours = await context.ClinicWorkingHours
                .AsNoTracking()
                .Where(w => !w.IsDeleted && w.ClinicId == clinic.Id && !w.IsClosed && w.OpenTime.HasValue && w.CloseTime.HasValue)
                .ToListAsync();

            foreach (var wh in clinicHours)
            {
                if (wh.DayOfWeek == DayOfWeek.Saturday && !seed.WorksSaturday)
                {
                    continue;
                }

                var start = wh.OpenTime!.Value;
                var end = wh.CloseTime!.Value;
                var adjustedEnd = end > new TimeOnly(17, 0) ? new TimeOnly(17, 30) : end;
                if (wh.DayOfWeek == DayOfWeek.Saturday)
                {
                    adjustedEnd = end > new TimeOnly(14, 0) ? new TimeOnly(14, 0) : end;
                }

                vet.Availabilities.Add(new VetAvailability
                {
                    DayOfWeek = wh.DayOfWeek,
                    StartTime = start,
                    EndTime = adjustedEnd,
                    IsActive = true
                });
            }

            context.Veterinarians.Add(vet);
            await context.SaveChangesAsync();
            return vet;
        }

        private static async Task<Dictionary<string, Pet>> EnsurePetsAndVaccinesAsync(
            ApplicationDbContext context,
            Dictionary<string, ApplicationUser> memberMap,
            Dictionary<string, Veterinarian> vetMap)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            var petDefs = new PetSeed[]
            {
                new("uye@klikvet.com", "Pamuk", "Kedi", "British Shorthair", new(2023, 5, 14), 4.20m,
                [
                    ("Karma Aşı", 3, 14, "dr.ayse@klikvet.com", "İlk doz sorunsuz uygulandı, 2 hafta sonra tekrar dozu."),
                    ("Kuduz Aşısı", 6, 180, "dr.ayse@klikvet.com", "Yıllık rutin kuduz aşısı.")
                ]),
                new("uye@klikvet.com", "Karabaş", "Köpek", "Golden Retriever", new(2022, 3, 10), 26.50m,
                [
                    ("İç / Dış Parazit", 1, 60, "dr.mehmet@klikvet.com", "Genel durumu gayet iyi."),
                    ("Karma Aşı", 4, 240, "dr.mehmet@klikvet.com", "Yıllık tekrar planlandı.")
                ]),
                new("uye@klikvet.com", "Boncuk", "Kuş", "Muhabbet Kuşu", new(2024, 8, 20), 0.05m,
                [
                    ("Parazit Kontrolü", 2, 120, "dr.burak@klikvet.com", "Tüy sağlığı normal.")
                ]),
                new("ahmet.yilmaz@klikvet.com", "Paşa", "Köpek", "Kangal", new(2021, 1, 18), 48.00m,
                [
                    ("Kuduz Aşısı", 5, 210, "dr.emre@klikvet.com", "Aşı karnesine işlendi."),
                    ("Bronşin (Kennel Cough)", 2, 20, "dr.emre@klikvet.com", "Tekrar dozu yaklaşmakta.")
                ]),
                new("ahmet.yilmaz@klikvet.com", "Duman", "Kedi", "Scottish Fold", new(2023, 11, 2), 4.60m,
                [
                    ("Lösemi Aşısı", 4, 25, "dr.selma@klikvet.com", "2. doz zamanı yaklaşıyor.")
                ]),
                new("ahmet.yilmaz@klikvet.com", "Zeytin", "Kedi", "Tekir", new(2024, 4, 9), 3.40m,
                [
                    ("Karma Aşı", 1, 335, "dr.selma@klikvet.com", "Genç kedi ilk karma aşısı.")
                ]),
                new("merve.kaya@klikvet.com", "Mırmır", "Kedi", "Van Kedisi", new(2022, 7, 15), 4.10m,
                [
                    ("Kuduz Aşısı", 3, 275, "dr.deniz@klikvet.com", "Sorunsuz tamamlandı."),
                    ("İç / Dış Parazit", 2, 10, "dr.deniz@klikvet.com", "10 gün sonra parazit tekrarı.")
                ]),
                new("merve.kaya@klikvet.com", "Tarçın", "Köpek", "Labrador Retriever", new(2021, 9, 25), 29.80m,
                [
                    ("Karma Aşı", 7, 150, "dr.onur@klikvet.com", "Kontrol muayenesi ile birlikte yapıldı.")
                ]),
                new("merve.kaya@klikvet.com", "Pofuduk", "Tavşan", "Hollanda Lop", new(2024, 2, 12), 1.85m,
                [
                    ("Mixoma Aşısı", 5, 30, "dr.burak@klikvet.com", "Egzotik hayvan takip kartı açıldı.")
                ]),
                new("can.ozturk@klikvet.com", "Badem", "Köpek", "Pug", new(2023, 1, 30), 8.20m,
                [
                    ("Kuduz Aşısı", 2, 300, "dr.elif@klikvet.com", "Solunum kontrolü normal."),
                    ("Karma Aşı", 8, 90, "dr.elif@klikvet.com", "Tepki gözlenmedi.")
                ]),
                new("can.ozturk@klikvet.com", "Lokum", "Kedi", "Tekir", new(2024, 6, 5), 2.95m,
                [
                    ("İç / Dış Parazit", 1, 45, "dr.tunc@klikvet.com", "Kilo artışı düzenli.")
                ]),
                new("selin.arslan@klikvet.com", "Köpük", "Köpek", "Pomeranian", new(2023, 4, 19), 3.10m,
                [
                    ("Karma Aşı", 2, 305, "dr.hakan@klikvet.com", "Diş kontrolü de önerildi."),
                    ("Bronşin (Kennel Cough)", 6, 180, "dr.hakan@klikvet.com", "Rutin koruma.")
                ]),
                new("selin.arslan@klikvet.com", "Tostos", "Kaplumbağa", "Su Kaplumbağası", new(2020, 5, 1), 0.75m,
                [
                    ("Vitamin & Kabuk Bakımı", 1, 90, "dr.burak@klikvet.com", "Kabuk sertliği sağlıklı.")
                ]),
                new("selin.arslan@klikvet.com", "Fındık", "Kedi", "Siyam", new(2022, 10, 11), 3.90m,
                [
                    ("Kuduz Aşısı", 9, 95, "dr.zehra@klikvet.com", "Yıllık aşı takibi.")
                ])
            };

            var petMap = new Dictionary<string, Pet>(StringComparer.OrdinalIgnoreCase);

            foreach (var def in petDefs)
            {
                if (!memberMap.TryGetValue(def.OwnerEmail, out var owner)) continue;

                var pet = await context.Pets
                    .FirstOrDefaultAsync(p => p.OwnerId == owner.Id && p.Name == def.Name && !p.IsDeleted);

                if (pet is null)
                {
                    pet = new Pet
                    {
                        OwnerId = owner.Id,
                        Name = def.Name,
                        Species = def.Species,
                        Breed = def.Breed,
                        BirthDate = def.BirthDate,
                        WeightKg = def.WeightKg
                    };
                    context.Pets.Add(pet);
                    await context.SaveChangesAsync();
                }

                petMap[$"{def.OwnerEmail}|{def.Name}"] = pet;

                if (!await context.VaccinationRecords.AnyAsync(v => v.PetId == pet.Id && !v.IsDeleted))
                {
                    foreach (var vax in def.Vaccines)
                    {
                        vetMap.TryGetValue(vax.VetEmail, out var vet);
                        context.VaccinationRecords.Add(new VaccinationRecord
                        {
                            PetId = pet.Id,
                            VeterinarianId = vet?.Id,
                            VaccineName = vax.Vaccine,
                            AdministeredDate = today.AddMonths(-vax.MonthsAgo),
                            NextDoseDate = vax.NextDaysFromNow.HasValue ? today.AddDays(vax.NextDaysFromNow.Value) : null,
                            Notes = vax.Notes
                        });
                    }
                    await context.SaveChangesAsync();
                }
            }

            return petMap;
        }

        private static async Task EnsureSampleAppointmentsAsync(
            ApplicationDbContext context,
            Dictionary<string, Pet> petMap,
            Dictionary<string, Veterinarian> vetMap,
            Dictionary<string, Service> clinicServiceMap)
        {
            var specs = new (string PetKey, string VetEmail, string ClinicName, string ServiceName, int DayOffset, TimeOnly Time, AppointmentStatus Status, string OwnerNote, string? ExamNote)[]
            {
                ("uye@klikvet.com|Pamuk", "dr.ayse@klikvet.com", "Klik Serdivan Veteriner Kliniği", "Genel Muayene", -4, new(10, 30), AppointmentStatus.Completed, "İştahsızlık ve tüy dökülmesi kontrolü.", "Genel muayene normal. Mevsimsel tüy dökülmesi için vitamin önerildi."),
                ("uye@klikvet.com|Karabaş", "dr.mehmet@klikvet.com", "Klik Adapazarı Veteriner Kliniği", "Kuduz Aşısı", 1, new(11, 0), AppointmentStatus.Approved, "Yıllık kuduz aşısı randevusu.", null),
                ("uye@klikvet.com|Pamuk", "dr.ayse@klikvet.com", "Klik Serdivan Veteriner Kliniği", "Tıraş ve Bakım", 2, new(14, 0), AppointmentStatus.Pending, "Tırnak kesimi ve bakım rica ediyorum.", null),

                ("ahmet.yilmaz@klikvet.com|Paşa", "dr.emre@klikvet.com", "Klik Kadıköy Hayvan Hastanesi", "Ortopedi Muayenesi", -7, new(10, 0), AppointmentStatus.Completed, "Sağ arka ayakta hafif topallama.", "Eklem muayenesi yapıldı, 10 gün istirahat ve eklem desteği verildi."),
                ("ahmet.yilmaz@klikvet.com|Paşa", "dr.emre@klikvet.com", "Klik Kadıköy Hayvan Hastanesi", "Genel Muayene", 3, new(11, 30), AppointmentStatus.Approved, "Kontrol randevusu.", null),
                ("ahmet.yilmaz@klikvet.com|Duman", "dr.selma@klikvet.com", "Klik Beşiktaş Veteriner Kliniği", "Dermatoloji Muayenesi", -5, new(15, 0), AppointmentStatus.Completed, "Kulak arkasında kaşıntı.", "Alerjik dermatit tespit edildi, topikal losyon reçete edildi."),
                ("ahmet.yilmaz@klikvet.com|Zeytin", "dr.selma@klikvet.com", "Klik Beşiktaş Veteriner Kliniği", "Karma Aşı", 2, new(10, 30), AppointmentStatus.Pending, "2. doz aşı randevusu.", null),

                ("merve.kaya@klikvet.com|Mırmır", "dr.deniz@klikvet.com", "Klik Çankaya Hayvan Hastanesi", "Diş Taşı Temizliği", -3, new(11, 0), AppointmentStatus.Completed, "Ağız kokusu şikayeti.", "Ultrasonik temizlik sorunsuz tamamlandı, diş etleri sağlıklı."),
                ("merve.kaya@klikvet.com|Tarçın", "dr.onur@klikvet.com", "Klik Çankaya Hayvan Hastanesi", "Kardiyoloji Kontrolü", -6, new(13, 30), AppointmentStatus.Completed, "Egzersiz sonrası yorgunluk.", "EKG ve kalp oskültasyonu normal sınırlarda."),
                ("merve.kaya@klikvet.com|Pofuduk", "dr.burak@klikvet.com", "Klik Kadıköy Hayvan Hastanesi", "Egzotik Hayvan Muayenesi", 1, new(15, 0), AppointmentStatus.Pending, "Diş uzaması kontrolü.", null),
                ("merve.kaya@klikvet.com|Mırmır", "dr.arda@klikvet.com", "Klik Yenimahalle Veteriner Kliniği", "Genel Muayene", -2, new(16, 0), AppointmentStatus.Cancelled, "Şehir dışına çıkacağım için iptal.", null),

                ("can.ozturk@klikvet.com|Badem", "dr.elif@klikvet.com", "Klik Bakırköy Veteriner Kliniği", "Genel Muayene", -8, new(10, 0), AppointmentStatus.Completed, "Solunum sesi kontrolü.", "Brakisefalik solunum değerlendirmesi yapıldı, kilo kontrolü önerildi."),
                ("can.ozturk@klikvet.com|Lokum", "dr.tunc@klikvet.com", "Klik Üsküdar Veteriner Kliniği", "Kısırlaştırma Danışmanlığı", 4, new(11, 0), AppointmentStatus.Pending, "Operasyon öncesi ön muayene.", null),
                ("can.ozturk@klikvet.com|Badem", "dr.elif@klikvet.com", "Klik Bakırköy Veteriner Kliniği", "Tıraş ve Bakım", 3, new(14, 0), AppointmentStatus.Rejected, "Hekim program değişikliği.", null),

                ("selin.arslan@klikvet.com|Köpük", "dr.hakan@klikvet.com", "Klik Tokat Merkez Veteriner Kliniği", "Genel Muayene", -2, new(10, 0), AppointmentStatus.Completed, "Rutin kontrol ve kilo ölçümü.", "Genel sağlık durumu çok iyi, iştah normal."),
                ("selin.arslan@klikvet.com|Tostos", "dr.burak@klikvet.com", "Klik Kadıköy Hayvan Hastanesi", "Egzotik Hayvan Muayenesi", -1, new(13, 0), AppointmentStatus.Completed, "Kabuk kontrolü.", "Kabuk yapısı sağlıklı, UVB lamba mesafesi hatırlatıldı."),
                ("selin.arslan@klikvet.com|Fındık", "dr.zehra@klikvet.com", "Klik Etimesgut Veteriner Kliniği", "Karma Aşı", 2, new(11, 0), AppointmentStatus.Approved, "Yıllık aşı yenileme.", null),
                ("selin.arslan@klikvet.com|Köpük", "dr.hakan@klikvet.com", "Klik Tokat Merkez Veteriner Kliniği", "Kuduz Aşısı", 5, new(14, 30), AppointmentStatus.Pending, "Aşı günü randevusu.", null)
            };

            foreach (var sp in specs)
            {
                if (!petMap.TryGetValue(sp.PetKey, out var pet)
                    || !vetMap.TryGetValue(sp.VetEmail, out var vet)
                    || !clinicServiceMap.TryGetValue($"{sp.ClinicName}|{sp.ServiceName}", out var service))
                {
                    continue;
                }

                var date = GetOpenDateOffset(sp.DayOffset, saturdayOpen: true);
                var dt = date.ToDateTime(sp.Time);

                var exists = await context.Appointments.AnyAsync(a =>
                    !a.IsDeleted
                    && a.PetId == pet.Id
                    && a.VeterinarianId == vet.Id
                    && a.ServiceId == service.Id
                    && a.AppointmentDateTime == dt);

                if (exists) continue;

                context.Appointments.Add(new Appointment
                {
                    PetId = pet.Id,
                    VeterinarianId = vet.Id,
                    ServiceId = service.Id,
                    AppointmentDateTime = dt,
                    DurationMinutes = service.DurationMinutes,
                    Price = service.Price,
                    Status = sp.Status,
                    OwnerNote = sp.OwnerNote,
                    ExaminationNote = sp.ExamNote
                });
            }

            await context.SaveChangesAsync();
        }

        private static ClinicSeed[] BuildClinicSeeds() =>
        [
            // SAKARYA (2 Klinik)
            new(
                "Klik Serdivan Veteriner Kliniği",
                "Kemalpaşa Mah. Üniversite Cad. No:42, Serdivan/Sakarya",
                "0264 555 0101",
                "serdivan@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(18, 0),
                Services:
                [
                    new("Genel Muayene", "Kapsamlı fiziksel muayene ve sağlık kontrolü", 30, 650m),
                    new("Karma Aşı", "Yıllık koruyucu karma aşı uygulaması", 15, 500m),
                    new("Diş Taşı Temizliği", "Ultrasonik diş taşı temizliği ve ağız bakımı", 45, 1400m),
                    new("Tıraş ve Bakım", "Hijyenik tüy kesimi, banyo ve tırnak bakımı", 60, 800m)
                ],
                Vets:
                [
                    new("dr.ayse@klikvet.com", "Ayşe Yılmaz", "Uzman Vet. Hekim",
                        "Küçük hayvan iç hastalıkları ve dermatoloji alanında 8 yıllık deneyim.",
                        ["Küçük Hayvan", "Dermatoloji", "Diş Sağlığı"],
                        ["Genel Muayene", "Karma Aşı", "Diş Taşı Temizliği", "Tıraş ve Bakım"],
                        WorksSaturday: true),
                    new("dr.kerem@klikvet.com", "Kerem Aydın", "Vet. Hekim",
                        "Kedi ve köpek koruyucu hekimlik ve ağız sağlığı uzmanı.",
                        ["Küçük Hayvan", "Diş Sağlığı"],
                        ["Genel Muayene", "Karma Aşı", "Diş Taşı Temizliği"],
                        WorksSaturday: false)
                ]),
            new(
                "Klik Adapazarı Veteriner Kliniği",
                "Cumhuriyet Mah. Çark Cad. No:118, Adapazarı/Sakarya",
                "0264 555 0202",
                "adapazari@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(18, 0),
                Services:
                [
                    new("Genel Muayene", "Klinik muayene ve kontrol", 30, 600m),
                    new("Kuduz Aşısı", "Zorunlu yıllık kuduz aşısı", 15, 400m),
                    new("Kısırlaştırma Danışmanlığı", "Operasyon öncesi tam değerlendirme", 30, 550m)
                ],
                Vets:
                [
                    new("dr.mehmet@klikvet.com", "Mehmet Kaya", "Vet. Hekim",
                        "Cerrahi müdahaleler ve acil veteriner hekimlik.",
                        ["Küçük Hayvan", "Cerrahi"],
                        ["Genel Muayene", "Kuduz Aşısı", "Kısırlaştırma Danışmanlığı"],
                        WorksSaturday: true)
                ]),

            // İSTANBUL (4 Klinik)
            new(
                "Klik Kadıköy Hayvan Hastanesi",
                "Caferağa Mah. Moda Cad. No:84, Kadıköy/İstanbul",
                "0216 555 0301",
                "kadikoy@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(8, 30),
                WeekdayClose: new(20, 0),
                Services:
                [
                    new("Genel Muayene", "Detaylı genel muayene ve check-up", 30, 900m),
                    new("Ortopedi Muayenesi", "Eklem, kırık ve hareket sistemi incelemesi", 45, 1600m),
                    new("Egzotik Hayvan Muayenesi", "Kuş, tavşan ve sürüngen özel muayenesi", 30, 1100m),
                    new("Kardiyoloji Kontrolü", "EKG ve kalp ultrasonografi değerlendirmesi", 45, 1900m),
                    new("Diş Taşı Temizliği", "Anestezi destekli ultrasonik diş bakımı", 60, 2200m),
                    new("Karma Aşı", "Koruyucu aşı uygulaması ve takip", 15, 650m)
                ],
                Vets:
                [
                    new("dr.emre@klikvet.com", "Emre Şahin", "Op. Dr. Vet. Hekim",
                        "Ortopedi ve yumuşak doku cerrahisinde 12 yıllık hastane deneyimi.",
                        ["Cerrahi", "Ortopedi", "Küçük Hayvan"],
                        ["Genel Muayene", "Ortopedi Muayenesi", "Diş Taşı Temizliği", "Karma Aşı"],
                        WorksSaturday: true),
                    new("dr.burak@klikvet.com", "Burak Çelik", "Uzman Vet. Hekim",
                        "Egzotik hayvanlar, kanatlılar ve küçük memeliler uzmanı.",
                        ["Egzotik Hayvan", "Küçük Hayvan"],
                        ["Genel Muayene", "Egzotik Hayvan Muayenesi", "Karma Aşı"],
                        WorksSaturday: true),
                    new("dr.melis@klikvet.com", "Melis Koç", "Uzman Vet. Hekim",
                        "Kedi ve köpek kardiyolojisi ile dahiliye uzmanı.",
                        ["Kardiyoloji", "Küçük Hayvan"],
                        ["Genel Muayene", "Kardiyoloji Kontrolü", "Diş Taşı Temizliği"],
                        WorksSaturday: false)
                ]),
            new(
                "Klik Beşiktaş Veteriner Kliniği",
                "Sinanpaşa Mah. Ihlamurdere Cad. No:52, Beşiktaş/İstanbul",
                "0212 555 0302",
                "besiktas@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(19, 0),
                Services:
                [
                    new("Genel Muayene", "Rutin sağlık muayenesi", 30, 850m),
                    new("Dermatoloji Muayenesi", "Deri kazıntısı ve alerji testi", 30, 1200m),
                    new("Karma Aşı", "Koruyucu karma aşı", 15, 620m),
                    new("Kuduz Aşısı", "Zorunlu kuduz aşısı", 15, 500m),
                    new("Tıraş ve Bakım", "Medikal banyo ve tüy bakımı", 60, 1050m)
                ],
                Vets:
                [
                    new("dr.selma@klikvet.com", "Selma Aksoy", "Uzman Vet. Hekim",
                        "Veteriner dermatoloji ve alerjik deri hastalıkları.",
                        ["Dermatoloji", "Küçük Hayvan"],
                        ["Genel Muayene", "Dermatoloji Muayenesi", "Karma Aşı", "Kuduz Aşısı", "Tıraş ve Bakım"],
                        WorksSaturday: true),
                    new("dr.kaan@klikvet.com", "Kaan Yıldız", "Vet. Hekim",
                        "Aşı protokolleri ve koruyucu küçük hayvan hekimliği.",
                        ["Küçük Hayvan", "Diş Sağlığı"],
                        ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı"],
                        WorksSaturday: false)
                ]),
            new(
                "Klik Bakırköy Veteriner Kliniği",
                "Zuhuratbaba Mah. İncirli Cad. No:67, Bakırköy/İstanbul",
                "0212 555 0303",
                "bakirkoy@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(18, 30),
                Services:
                [
                    new("Genel Muayene", "Genel sağlık kontrolü", 30, 800m),
                    new("Cerrahi Ön Muayene", "Operasyon öncesi kan ve anestezi değerlendirmesi", 30, 950m),
                    new("Tıraş ve Bakım", "Tam hijyenik tıraş ve tırnak bakımı", 60, 950m),
                    new("Karma Aşı", "Yıllık koruyucu aşı", 15, 600m)
                ],
                Vets:
                [
                    new("dr.elif@klikvet.com", "Elif Korkmaz", "Vet. Hekim",
                        "Brakisefalik ırklar ve genel küçük hayvan bakımı.",
                        ["Küçük Hayvan", "Cerrahi"],
                        ["Genel Muayene", "Cerrahi Ön Muayene", "Tıraş ve Bakım", "Karma Aşı"],
                        WorksSaturday: true),
                    new("dr.murat@klikvet.com", "Murat Polat", "Vet. Hekim",
                        "Yumuşak doku cerrahisi ve yara bakımı.",
                        ["Cerrahi"],
                        ["Genel Muayene", "Cerrahi Ön Muayene"],
                        WorksSaturday: false)
                ]),
            new(
                "Klik Üsküdar Veteriner Kliniği",
                "Mimar Sinan Mah. Hakimiyet-i Milliye Cad. No:29, Üsküdar/İstanbul",
                "0216 555 0304",
                "uskudar@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(18, 0),
                Services:
                [
                    new("Genel Muayene", "Kapsamlı kontrol ve danışmanlık", 30, 780m),
                    new("Kısırlaştırma Danışmanlığı", "Operasyon planlama ve kan tahlili yönlendirmesi", 30, 700m),
                    new("Kuduz Aşısı", "Yıllık kuduz aşısı", 15, 480m),
                    new("Diş Taşı Temizliği", "Ağız ve diş bakımı", 45, 1650m)
                ],
                Vets:
                [
                    new("dr.tunc@klikvet.com", "Tunç Erdoğan", "Vet. Hekim",
                        "Kedi ve köpek koruyucu hekimliği ve cerrahi takip.",
                        ["Küçük Hayvan", "Cerrahi"],
                        ["Genel Muayene", "Kısırlaştırma Danışmanlığı", "Kuduz Aşısı"],
                        WorksSaturday: true),
                    new("dr.iremsu@klikvet.com", "İrem Su Demirci", "Vet. Hekim",
                        "Ağız diş sağlığı ve beslenme danışmanlığı.",
                        ["Diş Sağlığı", "Küçük Hayvan"],
                        ["Genel Muayene", "Diş Taşı Temizliği", "Kuduz Aşısı"],
                        WorksSaturday: false)
                ]),

            // ANKARA (3 Klinik)
            new(
                "Klik Çankaya Hayvan Hastanesi",
                "Kavaklıdere Mah. Tunalı Hilmi Cad. No:95, Çankaya/Ankara",
                "0312 555 0401",
                "cankaya@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(8, 30),
                WeekdayClose: new(19, 30),
                Services:
                [
                    new("Genel Muayene", "Tam kapsamlı hekim muayenesi", 30, 750m),
                    new("Kardiyoloji Kontrolü", "Ekokardiyografi ve EKG taraması", 45, 1750m),
                    new("Diş Taşı Temizliği", "Ultrasonik diş temizliği ve cila", 45, 1600m),
                    new("Ortopedi Muayenesi", "Röntgen yönlendirmeli ortopedik muayene", 45, 1450m),
                    new("Karma Aşı", "Koruyucu aşı uygulaması", 15, 550m)
                ],
                Vets:
                [
                    new("dr.deniz@klikvet.com", "Deniz Arıkan", "Uzman Vet. Hekim",
                        "Diş sağlığı ve küçük hayvan dahiliye uzmanı.",
                        ["Diş Sağlığı", "Küçük Hayvan"],
                        ["Genel Muayene", "Diş Taşı Temizliği", "Karma Aşı"],
                        WorksSaturday: true),
                    new("dr.onur@klikvet.com", "Onur Kurt", "Uzman Vet. Hekim",
                        "Kardiyoloji ve yoğun bakım takibi.",
                        ["Kardiyoloji", "Küçük Hayvan"],
                        ["Genel Muayene", "Kardiyoloji Kontrolü", "Karma Aşı"],
                        WorksSaturday: true),
                    new("dr.berk@klikvet.com", "Berk Yalçın", "Op. Dr. Vet. Hekim",
                        "Ortopedi ve travma cerrahisi.",
                        ["Ortopedi", "Cerrahi"],
                        ["Genel Muayene", "Ortopedi Muayenesi"],
                        WorksSaturday: false)
                ]),
            new(
                "Klik Yenimahalle Veteriner Kliniği",
                "Ragıp Tüzün Mah. İvedik Cad. No:112, Yenimahalle/Ankara",
                "0312 555 0402",
                "yenimahalle@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(18, 0),
                Services:
                [
                    new("Genel Muayene", "Klinik muayene", 30, 680m),
                    new("Dermatoloji Muayenesi", "Cilt ve tüy hastalıkları muayenesi", 30, 950m),
                    new("Kuduz Aşısı", "Yıllık kuduz aşısı", 15, 450m),
                    new("Tıraş ve Bakım", "Hijyenik bakım ve tırnak kesimi", 60, 820m)
                ],
                Vets:
                [
                    new("dr.arda@klikvet.com", "Arda Güneş", "Vet. Hekim",
                        "Küçük hayvan genel muayene ve dermatoloji.",
                        ["Küçük Hayvan", "Dermatoloji"],
                        ["Genel Muayene", "Dermatoloji Muayenesi", "Kuduz Aşısı", "Tıraş ve Bakım"],
                        WorksSaturday: true),
                    new("dr.seda@klikvet.com", "Seda Tekin", "Vet. Hekim",
                        "Koruyucu aşılar ve parazit takibi.",
                        ["Küçük Hayvan"],
                        ["Genel Muayene", "Kuduz Aşısı", "Tıraş ve Bakım"],
                        WorksSaturday: false)
                ]),
            new(
                "Klik Etimesgut Veteriner Kliniği",
                "Eryaman Mah. Dumlupınar Blv. No:31, Etimesgut/Ankara",
                "0312 555 0403",
                "etimesgut@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(18, 0),
                Services:
                [
                    new("Genel Muayene", "Rutin kontrol ve danışmanlık", 30, 650m),
                    new("Karma Aşı", "Koruyucu karma aşı", 15, 520m),
                    new("Kuduz Aşısı", "Yıllık kuduz aşısı", 15, 430m)
                ],
                Vets:
                [
                    new("dr.zehra@klikvet.com", "Zehra Aslan", "Vet. Hekim",
                        "Eryaman bölgesi aile dostu küçük hayvan kliniği hekimi.",
                        ["Küçük Hayvan"],
                        ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı"],
                        WorksSaturday: true)
                ]),

            // TOKAT (1 Klinik)
            new(
                "Klik Tokat Merkez Veteriner Kliniği",
                "Ali Paşa Mah. Gaziosmanpaşa Blv. No:74, Merkez/Tokat",
                "0356 555 0501",
                "tokat@klikvet.com",
                SaturdayOpen: true,
                WeekdayOpen: new(9, 0),
                WeekdayClose: new(17, 30),
                Services:
                [
                    new("Genel Muayene", "Küçük hayvan muayene ve takip", 30, 500m),
                    new("Karma Aşı", "Koruyucu karma aşı uygulaması", 15, 420m),
                    new("Kuduz Aşısı", "Zorunlu kuduz aşısı", 15, 350m)
                ],
                Vets:
                [
                    new("dr.hakan@klikvet.com", "Hakan Özer", "Vet. Hekim",
                        "Tokat merkezde 10 yıllık küçük hayvan ve koruyucu hekimlik tecrübesi.",
                        ["Küçük Hayvan", "Cerrahi"],
                        ["Genel Muayene", "Karma Aşı", "Kuduz Aşısı"],
                        WorksSaturday: true)
                ])
        ];

        private static DateOnly GetOpenDateOffset(int dayOffset, bool saturdayOpen)
        {
            var date = DateOnly.FromDateTime(DateTime.Today.AddDays(dayOffset));
            while (date.DayOfWeek == DayOfWeek.Sunday || (!saturdayOpen && date.DayOfWeek == DayOfWeek.Saturday))
            {
                date = date.AddDays(dayOffset >= 0 ? 1 : -1);
            }
            return date;
        }
    }
}
