using Microsoft.EntityFrameworkCore;
using YonetimPaneli.Models;

namespace YonetimPaneli.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Kategori> Kategoriler => Set<Kategori>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<YenilemeTokeni> YenilemeTokenleri => Set<YenilemeTokeni>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kullanici>(e =>
        {
            // Aynı e-posta ile iki kullanıcı olamaz
            e.HasIndex(k => k.Email).IsUnique();
            e.Property(k => k.GuvenlikDamgasi).HasMaxLength(64).IsRequired();
        });

        // Fiyat sütunu: decimal(18,2)
        modelBuilder.Entity<Urun>()
            .Property(u => u.Fiyat)
            .HasPrecision(18, 2);

        // Kategori - Ürün (1-N). İçinde ürün olan kategori silinemez.
        modelBuilder.Entity<Urun>()
            .HasOne(u => u.Kategori)
            .WithMany(k => k.Urunler)
            .HasForeignKey(u => u.KategoriId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<YenilemeTokeni>(e =>
        {
            e.ToTable("YenilemeTokenleri");
            e.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => t.AileId);
            e.Property(t => t.IptalNedeni).HasMaxLength(50);
            e.Property(t => t.YerineGelenTokenHash).HasMaxLength(64);
            e.Property(t => t.OlusturanIp).HasMaxLength(45);
            e.Property(t => t.CihazBilgisi).HasMaxLength(200);

            // Kullanıcı silinince token'ları da silinir
            e.HasOne(t => t.Kullanici)
                .WithMany(k => k.YenilemeTokenleri)
                .HasForeignKey(t => t.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
