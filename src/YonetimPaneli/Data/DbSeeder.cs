using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using YonetimPaneli.Models;

namespace YonetimPaneli.Data;

public static class DbSeeder
{
    /// <summary>
    /// Şemayı hazırlar ve gerekirse başlangıç verisi ekler.
    /// SQL Server'da migration'lar uygulanır; SQLite (deneme/test) modunda şema doğrudan oluşturulur.
    /// </summary>
    public static async Task VeritabaniniHazirlaAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Kullanici>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        if (db.Database.IsSqlServer())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        if (config.GetValue<bool>("Seed:DemoVerisi"))
            await DemoVerisiEkleAsync(db, hasher);
        else
            await IlkAdminiEkleAsync(db, hasher, config["Seed:AdminEmail"], config["Seed:AdminSifre"]);
    }

    /// <summary>Üretimde: hiç kullanıcı yoksa ortam değişkenlerinden ilk admin hesabını oluşturur.</summary>
    private static async Task IlkAdminiEkleAsync(AppDbContext db, IPasswordHasher<Kullanici> hasher, string? email, string? sifre)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre)) return;
        if (await db.Kullanicilar.AnyAsync()) return;

        var admin = new Kullanici
        {
            AdSoyad = "Sistem Yöneticisi",
            Email = email.Trim().ToLowerInvariant(),
            Rol = Roller.Admin
        };
        admin.SifreHash = hasher.HashPassword(admin, sifre);
        db.Kullanicilar.Add(admin);
        await db.SaveChangesAsync();
    }

    private static async Task DemoVerisiEkleAsync(AppDbContext db, IPasswordHasher<Kullanici> hasher)
    {
        if (!await db.Kullanicilar.AnyAsync())
        {
            var admin = new Kullanici
            {
                AdSoyad = "Sistem Yöneticisi",
                Email = "admin@panel.com",
                Rol = Roller.Admin
            };
            admin.SifreHash = hasher.HashPassword(admin, "Admin123!");

            var kullanici = new Kullanici
            {
                AdSoyad = "Deneme Kullanıcı",
                Email = "kullanici@panel.com",
                Rol = Roller.Kullanici
            };
            kullanici.SifreHash = hasher.HashPassword(kullanici, "Kullanici123!");

            db.Kullanicilar.AddRange(admin, kullanici);
        }

        if (!await db.Kategoriler.AnyAsync())
        {
            var elektronik = new Kategori { Ad = "Elektronik", Aciklama = "Bilgisayar ve çevre birimleri" };
            var kirtasiye = new Kategori { Ad = "Kırtasiye", Aciklama = "Ofis ve okul malzemeleri" };
            var mobilya = new Kategori { Ad = "Mobilya", Aciklama = "Ofis mobilyaları" };

            db.Kategoriler.AddRange(elektronik, kirtasiye, mobilya);

            db.Urunler.AddRange(
                new Urun { Ad = "Kablosuz Mouse", Fiyat = 349.90m, Stok = 25, Kategori = elektronik },
                new Urun { Ad = "Mekanik Klavye", Fiyat = 1299.00m, Stok = 4, Kategori = elektronik },
                new Urun { Ad = "27\" Monitör", Fiyat = 6499.00m, Stok = 7, Kategori = elektronik },
                new Urun { Ad = "A4 Fotokopi Kâğıdı", Fiyat = 189.50m, Stok = 120, Kategori = kirtasiye },
                new Urun { Ad = "Tükenmez Kalem (10'lu)", Fiyat = 85.00m, Stok = 3, Kategori = kirtasiye },
                new Urun { Ad = "Ofis Sandalyesi", Fiyat = 3750.00m, Stok = 9, Kategori = mobilya }
            );
        }

        await db.SaveChangesAsync();
    }
}
