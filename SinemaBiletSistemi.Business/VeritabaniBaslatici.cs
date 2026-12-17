using SinemaBiletSistemi.DataAccess;

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Uygulama açılırken veritabanını hazırlar.
    /// Veritabanı dosyası yoksa tablolarıyla birlikte otomatik oluşturulur.
    /// </summary>
    public static class VeritabaniBaslatici
    {
        public static void Baslat(string? baglantiDizesi = null)
        {
            if (!string.IsNullOrWhiteSpace(baglantiDizesi))
                SinemaDbContext.BaglantiDizesi = baglantiDizesi;

            using var db = new SinemaDbContext();
            db.Database.EnsureCreated();
        }
    }
}
