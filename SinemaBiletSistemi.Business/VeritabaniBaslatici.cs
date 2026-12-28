using Microsoft.EntityFrameworkCore;
using SinemaBiletSistemi.Business.Servisler;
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
            EksikTablolariOlustur(db);
            EksikSutunlariEkle(db);
            OrnekVeriOlusturucu.Olustur(db);
            SeansPlaniYenileyici.Uygula(db);   // seanslar tükenmesin: önümüzdeki 14 gün hep dolu
            OrnekFilmBilgileri.Uygula(db);
            YerelAfisler.Yukle(db, Path.Combine(AppContext.BaseDirectory, "Afisler"));
            KullaniciServisi.VarsayilanKullanicilariOlustur(db);
            KampanyaServisi.VarsayilanKampanyalariOlustur(db);

            VeritabaniYolu = SinemaDbContext.BaglantiDizesi.Replace("Data Source=", "");
        }

        /// <summary>
        /// EnsureCreated yalnızca veritabanı dosyası hiç yokken tablo oluşturur.
        /// Programın yeni sürümünde eklenen bir tablo (ör. Kullanicilar) eski veritabanında yoksa,
        /// EF Core'un ürettiği oluşturma betiğinden sadece o tabloya ait komutlar çalıştırılır.
        /// Böylece mevcut veriler silinmeden veritabanı güncellenir.
        /// </summary>
        private static void EksikTablolariOlustur(SinemaDbContext db)
        {
            var mevcutTablolar = db.Database
                .SqlQueryRaw<string>("SELECT name AS \"Value\" FROM sqlite_master WHERE type = 'table'")
                .ToList()
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var eksikTablolar = db.Model.GetEntityTypes()
                .Select(t => t.GetTableName())
                .Where(ad => ad != null && !mevcutTablolar.Contains(ad))
                .ToList();
            if (eksikTablolar.Count == 0)
                return;

            var komutlar = db.Database.GenerateCreateScript()
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (string tablo in eksikTablolar!)
            {
                string tabloAdi = $"\"{tablo}\"";
                foreach (string komut in komutlar)
                {
                    bool tabloKomutu = komut.StartsWith($"CREATE TABLE {tabloAdi}", StringComparison.OrdinalIgnoreCase);
                    bool indeksKomutu = komut.StartsWith("CREATE", StringComparison.OrdinalIgnoreCase)
                                        && komut.Contains("INDEX", StringComparison.OrdinalIgnoreCase)
                                        && komut.Contains($" ON {tabloAdi}", StringComparison.OrdinalIgnoreCase);
                    if (tabloKomutu || indeksKomutu)
                        db.Database.ExecuteSqlRaw(komut);
                }
            }
        }

        /// <summary>
        /// Yeni sürümde mevcut bir tabloya eklenen boş bırakılabilir sütunları
        /// eski veritabanına ALTER TABLE ile ekler. Veriler korunur.
        /// </summary>
        private static void EksikSutunlariEkle(SinemaDbContext db)
        {
            foreach (var tip in db.Model.GetEntityTypes())
            {
                string? tablo = tip.GetTableName();
                if (tablo == null)
                    continue;

                var mevcutSutunlar = db.Database
                    .SqlQueryRaw<string>($"SELECT name AS \"Value\" FROM pragma_table_info('{tablo}')")
                    .ToList()
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (mevcutSutunlar.Count == 0)
                    continue;

                var tabloKimligi = Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Table(tablo, null);
                foreach (var ozellik in tip.GetProperties())
                {
                    string? sutun = ozellik.GetColumnName(tabloKimligi);
                    if (sutun == null || mevcutSutunlar.Contains(sutun) || !ozellik.IsNullable)
                        continue;
                    string tur = ozellik.GetColumnType();
                    db.Database.ExecuteSqlRaw($"ALTER TABLE \"{tablo}\" ADD COLUMN \"{sutun}\" {tur} NULL");
                }
            }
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
