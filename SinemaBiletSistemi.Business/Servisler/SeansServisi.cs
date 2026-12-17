using Microsoft.EntityFrameworkCore;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Seans işlemleri ve seans kuralları (çakışma kontrolü, geçmiş tarih kontrolü vb.).
    /// </summary>
    public class SeansServisi
    {
        /// <summary>İki seans arasında salonun temizlenmesi için bırakılan süre.</summary>
        public const int TemizlikSuresiDakika = 10;

        /// <summary>Salon tipine göre önerilen tam bilet fiyatı.</summary>
        public static decimal OnerilenFiyat(SalonTipi tip) => tip switch
        {
            SalonTipi.VIP => 320m,
            SalonTipi.IMAX => 280m,
            SalonTipi.UcBoyutlu => 230m,
            _ => 180m
        };

        public static DateTime BitisHesapla(DateTime baslangic, int filmSuresi) =>
            baslangic.AddMinutes(filmSuresi);

        public List<SeansSatiri> Listele(DateTime? gun = null, int? filmId = null)
        {
            using var uow = new UnitOfWork();

            var sorgu = uow.Seanslar.Sorgu().AsNoTracking()
                .Include(s => s.Film)
                .Include(s => s.Salon)
                .AsQueryable();

            if (gun.HasValue)
            {
                var bas = gun.Value.Date;
                var bit = bas.AddDays(1);
                sorgu = sorgu.Where(s => s.BaslangicZamani >= bas && s.BaslangicZamani < bit);
            }

            if (filmId.HasValue)
                sorgu = sorgu.Where(s => s.FilmId == filmId.Value);

            var seanslar = sorgu.ToList();
            return SatirlaraDonustur(uow, seanslar);
        }

        public SeansSatiri? SatirGetir(int id)
        {
            using var uow = new UnitOfWork();
            var seans = uow.Seanslar.Sorgu().AsNoTracking()
                .Include(s => s.Film)
                .Include(s => s.Salon)
                .FirstOrDefault(s => s.Id == id);
            return seans == null ? null : SatirlaraDonustur(uow, new List<Seans> { seans }).First();
        }

        public Seans? Getir(int id)
        {
            using var uow = new UnitOfWork();
            return uow.Seanslar.Sorgu().AsNoTracking()
                .Include(s => s.Film)
                .Include(s => s.Salon)
                .FirstOrDefault(s => s.Id == id);
        }

        internal static List<SeansSatiri> SatirlaraDonustur(UnitOfWork uow, List<Seans> seanslar)
        {
            var seansIdleri = seanslar.Select(s => s.Id).ToList();

            var satilanlar = uow.Db.Biletler
                .Where(b => seansIdleri.Contains(b.SeansId))
                .GroupBy(b => b.SeansId)
                .Select(g => new { SeansId = g.Key, Sayi = g.Count() })
                .ToDictionary(x => x.SeansId, x => x.Sayi);

            var kapasiteler = uow.Db.Koltuklar
                .GroupBy(k => k.SalonId)
                .Select(g => new { SalonId = g.Key, Sayi = g.Count() })
                .ToDictionary(x => x.SalonId, x => x.Sayi);

            return seanslar
                .OrderBy(s => s.BaslangicZamani)
                .ThenBy(s => s.Salon?.Ad)
                .Select(s => new SeansSatiri
                {
                    Id = s.Id,
                    FilmId = s.FilmId,
                    FilmAdi = s.Film?.Ad ?? "",
                    FilmTuruAdi = s.Film?.TurAdi ?? "",
                    YasSiniriAdi = s.Film?.YasSiniriAdi ?? "",
                    SureDakika = s.Film?.SureDakika ?? 0,
                    SalonId = s.SalonId,
                    SalonAdi = s.Salon?.Ad ?? "",
                    SalonTipiAdi = s.Salon?.TipAdi ?? "",
                    SalonTipi = s.Salon?.Tip ?? SalonTipi.Standart,
                    Baslangic = s.BaslangicZamani,
                    Bitis = BitisHesapla(s.BaslangicZamani, s.Film?.SureDakika ?? 0),
                    Fiyat = s.Fiyat,
                    Kapasite = kapasiteler.TryGetValue(s.SalonId, out var k) ? k : 0,
                    Satilan = satilanlar.TryGetValue(s.Id, out var b) ? b : 0
                })
                .ToList();
        }

        public void Kaydet(Seans seans)
        {
            if (seans.FilmId <= 0)
                throw new DogrulamaHatasi("Lütfen bir film seçin.", nameof(Seans.FilmId));
            if (seans.SalonId <= 0)
                throw new DogrulamaHatasi("Lütfen bir salon seçin.", nameof(Seans.SalonId));
            if (seans.Fiyat <= 0 || seans.Fiyat > 5000)
                throw new DogrulamaHatasi("Bilet fiyatı 0 TL'den büyük, 5.000 TL'den küçük olmalıdır.", nameof(Seans.Fiyat));

            using var uow = new UnitOfWork();

            var film = uow.Filmler.GetirId(seans.FilmId)
                ?? throw new DogrulamaHatasi("Seçilen film bulunamadı.", nameof(Seans.FilmId));
            var salon = uow.Salonlar.GetirId(seans.SalonId)
                ?? throw new DogrulamaHatasi("Seçilen salon bulunamadı.", nameof(Seans.SalonId));

            bool yeni = seans.Id == 0;
            Seans? mevcut = null;
            bool biletVar = false;

            if (!yeni)
            {
                mevcut = uow.Seanslar.GetirId(seans.Id)
                    ?? throw new DogrulamaHatasi("Seans bulunamadı; silinmiş olabilir.");
                biletVar = uow.Biletler.VarMi(b => b.SeansId == seans.Id);
            }

            if (!film.VizyondaMi && (yeni || mevcut!.FilmId != seans.FilmId))
                throw new DogrulamaHatasi($"\"{film.Ad}\" vizyonda değil; bu film için seans açılamaz.", nameof(Seans.FilmId));

            bool zamanDegisti = yeni || mevcut!.BaslangicZamani != seans.BaslangicZamani;
            if (zamanDegisti && seans.BaslangicZamani < DateTime.Now)
                throw new DogrulamaHatasi("Geçmiş bir tarih ya da saate seans eklenemez.", nameof(Seans.BaslangicZamani));

            if (seans.BaslangicZamani.Date < film.VizyonTarihi.Date)
                throw new DogrulamaHatasi(
                    $"\"{film.Ad}\" {film.VizyonTarihi:dd MMMM yyyy} tarihinde vizyona giriyor; daha önceki bir güne seans eklenemez.",
                    nameof(Seans.BaslangicZamani));

            if (biletVar && mevcut!.SalonId != seans.SalonId)
                throw new DogrulamaHatasi("Bu seans için bilet satılmış; seansın salonu değiştirilemez.", nameof(Seans.SalonId));
            if (biletVar && mevcut!.FilmId != seans.FilmId)
                throw new DogrulamaHatasi("Bu seans için bilet satılmış; seansın filmi değiştirilemez.", nameof(Seans.FilmId));

            CakismaKontrolu(uow, seans, film, salon);

            if (yeni)
            {
                uow.Seanslar.Ekle(new Seans
                {
                    FilmId = seans.FilmId,
                    SalonId = seans.SalonId,
                    BaslangicZamani = seans.BaslangicZamani,
                    Fiyat = seans.Fiyat
                });
            }
            else
            {
                mevcut!.FilmId = seans.FilmId;
                mevcut.SalonId = seans.SalonId;
                mevcut.BaslangicZamani = seans.BaslangicZamani;
                mevcut.Fiyat = seans.Fiyat;
            }

            uow.Kaydet();
        }

        /// <summary>
        /// Aynı salonda zaman aralığı çakışan başka bir seans var mı kontrol eder.
        /// Her seansın süresi = film süresi + temizlik süresi.
        /// </summary>
        private static void CakismaKontrolu(UnitOfWork uow, Seans seans, Film film, Salon salon)
        {
            var baslangic = seans.BaslangicZamani;
            var bitis = baslangic.AddMinutes(film.SureDakika + TemizlikSuresiDakika);
            var aramaBaslangici = baslangic.AddHours(-6);

            var adaylar = uow.Seanslar.Sorgu().AsNoTracking()
                .Include(s => s.Film)
                .Where(s => s.SalonId == seans.SalonId
                            && s.Id != seans.Id
                            && s.BaslangicZamani > aramaBaslangici
                            && s.BaslangicZamani < bitis)
                .ToList();

            foreach (var diger in adaylar)
            {
                var digerBitis = diger.BaslangicZamani.AddMinutes((diger.Film?.SureDakika ?? 0) + TemizlikSuresiDakika);
                bool cakisiyor = diger.BaslangicZamani < bitis && baslangic < digerBitis;
                if (cakisiyor)
                {
                    throw new DogrulamaHatasi(
                        $"{salon.Ad} salonu {diger.BaslangicZamani:HH:mm} – {digerBitis:HH:mm} arasında " +
                        $"\"{diger.Film?.Ad}\" seansı nedeniyle dolu (temizlik süresi dahil).\n\n" +
                        $"Bu seans {film.SureDakika} dk + {TemizlikSuresiDakika} dk temizlik = " +
                        $"{film.SureDakika + TemizlikSuresiDakika} dk sürecek. Lütfen başka bir saat ya da salon seçin.",
                        nameof(Seans.BaslangicZamani));
                }
            }
        }

        public void Sil(int id)
        {
            using var uow = new UnitOfWork();
            var seans = uow.Seanslar.GetirId(id)
                ?? throw new DogrulamaHatasi("Seans bulunamadı; silinmiş olabilir.");

            int biletSayisi = uow.Biletler.Listele(b => b.SeansId == id).Count;
            if (biletSayisi > 0)
                throw new DogrulamaHatasi(
                    $"Bu seans için {biletSayisi} bilet satılmış, bu yüzden seans silinemez.\n\n" +
                    "Önce Bilet Satışı ekranından biletleri iptal etmelisiniz.");

            uow.Seanslar.Sil(seans);
            uow.Kaydet();
        }
    }
}
