using SinemaBiletSistemi.DataAccess;

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Uygulama açılırken veritabanını hazırlar.
    /// Veritabanı dosyası yoksa tablolarıyla birlikte otomatik oluşturulur
    /// ve içine örnek veriler eklenir.
    /// </summary>
    public static class VeritabaniBaslatici
    {
        public static string VeritabaniYolu { get; private set; } = "";

        public static void Baslat(string? baglantiDizesi = null)
        {
            if (!string.IsNullOrWhiteSpace(baglantiDizesi))
                SinemaDbContext.BaglantiDizesi = TamYolaCevir(baglantiDizesi);

            using var db = new SinemaDbContext();
            db.Database.EnsureCreated();
            OrnekVeriOlusturucu.Olustur(db);

            VeritabaniYolu = SinemaDbContext.BaglantiDizesi.Replace("Data Source=", "");
        }

        /// <summary>
        /// "Data Source=sinema.db" gibi göreli yolları programın klasörüne göre tam yola çevirir.
        /// Böylece program nereden çalıştırılırsa çalıştırılsın aynı veritabanı dosyası kullanılır.
        /// </summary>
        private static string TamYolaCevir(string baglantiDizesi)
        {
            const string onEk = "Data Source=";
            string temiz = baglantiDizesi.Trim();
            if (!temiz.StartsWith(onEk, StringComparison.OrdinalIgnoreCase) || temiz.Contains(';'))
                return temiz;

            string yol = temiz[onEk.Length..].Trim();
            if (!Path.IsPathRooted(yol))
                yol = Path.Combine(AppContext.BaseDirectory, yol);
            return onEk + yol;
        }
    }
}
