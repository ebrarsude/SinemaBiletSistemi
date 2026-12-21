using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.DataAccess.Repositories
{
    /// <summary>
    /// Tek bir veritabanı bağlantısı üzerinde bütün repository'lere erişim sağlar.
    /// "using" ile kullanılır; iş bitince bağlantı otomatik kapanır.
    /// </summary>
    public sealed class UnitOfWork : IDisposable
    {
        public SinemaDbContext Db { get; }

        public IRepository<Film> Filmler { get; }
        public IRepository<Salon> Salonlar { get; }
        public IRepository<Koltuk> Koltuklar { get; }
        public IRepository<Seans> Seanslar { get; }
        public IRepository<Musteri> Musteriler { get; }
        public IRepository<Bilet> Biletler { get; }
        public IRepository<Kullanici> Kullanicilar { get; }
        public IRepository<Kampanya> Kampanyalar { get; }

        public UnitOfWork()
        {
            Db = new SinemaDbContext();
            Filmler = new GenericRepository<Film>(Db);
            Salonlar = new GenericRepository<Salon>(Db);
            Koltuklar = new GenericRepository<Koltuk>(Db);
            Seanslar = new GenericRepository<Seans>(Db);
            Musteriler = new GenericRepository<Musteri>(Db);
            Biletler = new GenericRepository<Bilet>(Db);
            Kullanicilar = new GenericRepository<Kullanici>(Db);
            Kampanyalar = new GenericRepository<Kampanya>(Db);
        }

        public int Kaydet() => Db.SaveChanges();

        public void Dispose() => Db.Dispose();
    }
}
