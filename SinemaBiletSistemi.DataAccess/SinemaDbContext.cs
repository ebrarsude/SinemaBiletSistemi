using Microsoft.EntityFrameworkCore;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.DataAccess
{
    /// <summary>
    /// Entity Framework Core veritabanı bağlamı.
    /// Tabloları, ilişkileri ve kısıtları (benzersiz indeksler, silme davranışları) tanımlar.
    /// </summary>
    public class SinemaDbContext : DbContext
    {
        /// <summary>
        /// SQLite bağlantı dizesi. Uygulama açılırken ayar dosyasından okunarak değiştirilebilir.
        /// Varsayılan: programın çalıştığı klasördeki "sinema.db" dosyası.
        /// </summary>
        public static string BaglantiDizesi { get; set; } =
            $"Data Source={Path.Combine(AppContext.BaseDirectory, "sinema.db")}";

        public DbSet<Film> Filmler => Set<Film>();
        public DbSet<Salon> Salonlar => Set<Salon>();
        public DbSet<Koltuk> Koltuklar => Set<Koltuk>();
        public DbSet<Seans> Seanslar => Set<Seans>();
        public DbSet<Musteri> Musteriler => Set<Musteri>();
        public DbSet<Bilet> Biletler => Set<Bilet>();
        public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
        public DbSet<Kampanya> Kampanyalar => Set<Kampanya>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseSqlite(BaglantiDizesi);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Film>(e =>
            {
                e.ToTable("Filmler");
                e.Property(x => x.Ad).IsRequired().HasMaxLength(150);
                e.Property(x => x.Yonetmen).HasMaxLength(100);
                e.Property(x => x.Aciklama).HasMaxLength(1000);
            });

            modelBuilder.Entity<Salon>(e =>
            {
                e.ToTable("Salonlar");
                e.Property(x => x.Ad).IsRequired().HasMaxLength(50);
                e.HasIndex(x => x.Ad).IsUnique();
            });

            modelBuilder.Entity<Koltuk>(e =>
            {
                e.ToTable("Koltuklar");
                e.Property(x => x.SiraHarfi).IsRequired().HasMaxLength(2);
                e.HasOne(x => x.Salon)
                    .WithMany(s => s.Koltuklar)
                    .HasForeignKey(x => x.SalonId)
                    .OnDelete(DeleteBehavior.Cascade);
                // Aynı salonda aynı koltuk iki kez olamaz
                e.HasIndex(x => new { x.SalonId, x.SiraHarfi, x.Numara }).IsUnique();
            });

            modelBuilder.Entity<Seans>(e =>
            {
                e.ToTable("Seanslar");
                e.HasOne(x => x.Film)
                    .WithMany(f => f.Seanslar)
                    .HasForeignKey(x => x.FilmId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Salon)
                    .WithMany(s => s.Seanslar)
                    .HasForeignKey(x => x.SalonId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.SalonId, x.BaslangicZamani });
            });

            modelBuilder.Entity<Musteri>(e =>
            {
                e.ToTable("Musteriler");
                e.Property(x => x.Ad).IsRequired().HasMaxLength(50);
                e.Property(x => x.Soyad).IsRequired().HasMaxLength(50);
                e.Property(x => x.Telefon).IsRequired().HasMaxLength(20);
                e.Property(x => x.Eposta).HasMaxLength(100);
                e.HasIndex(x => x.Telefon).IsUnique();
            });

            modelBuilder.Entity<Bilet>(e =>
            {
                e.ToTable("Biletler");
                e.Property(x => x.BiletKodu).IsRequired().HasMaxLength(40);
                e.HasOne(x => x.Seans)
                    .WithMany(s => s.Biletler)
                    .HasForeignKey(x => x.SeansId)
                    .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Koltuk)
                    .WithMany()
                    .HasForeignKey(x => x.KoltukId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Musteri)
                    .WithMany(m => m.Biletler)
                    .HasForeignKey(x => x.MusteriId)
                    .OnDelete(DeleteBehavior.SetNull);
                // Bir seansta bir koltuk yalnızca bir kez satılabilir
                e.HasIndex(x => new { x.SeansId, x.KoltukId }).IsUnique();
                e.HasIndex(x => x.SatisTarihi);
            });

            modelBuilder.Entity<Kampanya>(e =>
            {
                e.ToTable("Kampanyalar");
                e.Property(x => x.Ad).IsRequired().HasMaxLength(80);
                e.Property(x => x.Aciklama).HasMaxLength(300);
                e.HasIndex(x => x.Ad).IsUnique();
            });

            modelBuilder.Entity<Kullanici>(e =>
            {
                e.ToTable("Kullanicilar");
                e.Property(x => x.KullaniciAdi).IsRequired().HasMaxLength(30);
                e.Property(x => x.AdSoyad).IsRequired().HasMaxLength(100);
                e.Property(x => x.SifreOzeti).IsRequired().HasMaxLength(100);
                e.Property(x => x.SifreTuzu).IsRequired().HasMaxLength(50);
                // Aynı kullanıcı adıyla iki hesap açılamaz
                e.HasIndex(x => x.KullaniciAdi).IsUnique();
            });
        }
    }
}
