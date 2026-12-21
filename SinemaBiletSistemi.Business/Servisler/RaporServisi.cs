using Microsoft.EntityFrameworkCore;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Ana sayfa özeti ve raporlar için hesaplamalar.
    /// Not: SQLite, decimal türünde toplama (SUM) yapamadığı için tutarlar
    /// veriler belleğe alındıktan sonra C# tarafında toplanır.
    /// </summary>
    public class RaporServisi
    {
        public OzetBilgi Ozet()
        {
            using var uow = new UnitOfWork();
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            var yediGunOnce = bugun.AddDays(-6);

            var bugunkuSeanslar = SeansServisi.SatirlaraDonustur(uow,
                uow.Seanslar.Sorgu().AsNoTracking()
                    .Include(s => s.Film).Include(s => s.Salon)
                    .Where(s => s.BaslangicZamani >= bugun && s.BaslangicZamani < yarin)
                    .ToList());

            var bugunSatislar = uow.Db.Biletler
                .Where(b => b.SatisTarihi >= bugun && b.SatisTarihi < yarin)
                .Select(b => b.OdenenTutar)
                .ToList();

            var son7GunCiro = uow.Db.Biletler
                .Where(b => b.SatisTarihi >= yediGunOnce && b.SatisTarihi < yarin)
                .Select(b => b.OdenenTutar)
                .ToList()
                .Sum();

            int toplamKapasite = bugunkuSeanslar.Sum(s => s.Kapasite);
            int toplamSatilan = bugunkuSeanslar.Sum(s => s.Satilan);

            return new OzetBilgi
            {
                BugunkuSeans = bugunkuSeanslar.Count,
                BugunSatilanBilet = bugunSatislar.Count,
                BugunkuCiro = bugunSatislar.Sum(),
                VizyondakiFilm = uow.Db.Filmler.Count(f => f.VizyondaMi),
                MusteriSayisi = uow.Db.Musteriler.Count(),
                BugunkuDolulukYuzde = toplamKapasite == 0 ? 0 : (int)Math.Round(100.0 * toplamSatilan / toplamKapasite),
                Son7GunCiro = son7GunCiro
            };
        }

        /// <summary>
        /// Ana sayfa ve giriş ekranındaki film afişleri için vizyondaki filmler.
        /// Bugün seansı olanlar önce, sonra puana göre sıralanır.
        /// </summary>
        public List<VizyonFilmi> VizyondakiFilmler(int enFazla = 12)
        {
            using var uow = new UnitOfWork();
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            var simdi = DateTime.Now;

            var filmler = uow.Filmler.Listele(f => f.VizyondaMi && f.VizyonTarihi <= bugun);
            var bugunkuSeanslar = uow.Seanslar.Listele(s => s.BaslangicZamani >= bugun && s.BaslangicZamani < yarin);

            return filmler
                .Select(f =>
                {
                    var seanslar = bugunkuSeanslar.Where(s => s.FilmId == f.Id).ToList();
                    var siradaki = seanslar
                        .Where(s => s.BaslangicZamani.AddMinutes(BiletServisi.SatisKapanisDakika) >= simdi)
                        .OrderBy(s => s.BaslangicZamani)
                        .FirstOrDefault();
                    return new VizyonFilmi
                    {
                        FilmId = f.Id,
                        Ad = f.Ad,
                        Tur = f.Tur,
                        YasSiniri = f.YasSiniri,
                        SureDakika = f.SureDakika,
                        Puan = f.Puan,
                        Afis = f.Afis,
                        Yonetmen = f.Yonetmen,
                        Oyuncular = f.Oyuncular,
                        Aciklama = f.Aciklama,
                        BugunkuSeans = seanslar.Count,
                        SiradakiSeans = siradaki?.BaslangicZamani
                    };
                })
                .OrderByDescending(v => v.SiradakiSeans.HasValue)
                .ThenByDescending(v => v.BugunkuSeans > 0)
                .ThenByDescending(v => v.Puan)
                .Take(enFazla)
                .ToList();
        }

        public List<GunlukSatis> GunlukSatislar(DateTime baslangic, DateTime bitis)
        {
            var (bas, bit) = Aralik(baslangic, bitis);
            using var uow = new UnitOfWork();

            var satislar = uow.Db.Biletler
                .Where(b => b.SatisTarihi >= bas && b.SatisTarihi < bit)
                .Select(b => new { b.SatisTarihi, b.OdenenTutar })
                .ToList();

            var gruplar = satislar
                .GroupBy(s => s.SatisTarihi.Date)
                .ToDictionary(g => g.Key, g => (Sayi: g.Count(), Ciro: g.Sum(x => x.OdenenTutar)));

            var sonuc = new List<GunlukSatis>();
            for (var gun = bas; gun < bit; gun = gun.AddDays(1))
            {
                gruplar.TryGetValue(gun, out var g);
                sonuc.Add(new GunlukSatis { Tarih = gun, BiletSayisi = g.Sayi, Ciro = g.Ciro });
            }
            return sonuc;
        }

        public List<FilmGeliri> FilmGelirleri(DateTime baslangic, DateTime bitis)
        {
            var (bas, bit) = Aralik(baslangic, bitis);
            using var uow = new UnitOfWork();

            var seanslar = SeansServisi.SatirlaraDonustur(uow,
                uow.Seanslar.Sorgu().AsNoTracking()
                    .Include(s => s.Film).Include(s => s.Salon)
                    .Where(s => s.BaslangicZamani >= bas && s.BaslangicZamani < bit)
                    .ToList());

            var ciroSeansBazinda = SeansCirolari(uow, seanslar.Select(s => s.Id).ToList());

            return seanslar
                .GroupBy(s => new { s.FilmAdi, s.FilmTuruAdi })
                .Select(g => new FilmGeliri
                {
                    FilmAdi = g.Key.FilmAdi,
                    TurAdi = g.Key.FilmTuruAdi,
                    SeansSayisi = g.Count(),
                    BiletSayisi = g.Sum(s => s.Satilan),
                    Ciro = g.Sum(s => ciroSeansBazinda.TryGetValue(s.Id, out var c) ? c : 0),
                    OrtalamaDolulukYuzde = (int)Math.Round(g.Average(s => (double)s.DolulukYuzde))
                })
                .OrderByDescending(f => f.Ciro)
                .ToList();
        }

        public List<SalonDolulugu> SalonDoluluklari(DateTime baslangic, DateTime bitis)
        {
            var (bas, bit) = Aralik(baslangic, bitis);
            using var uow = new UnitOfWork();

            var seanslar = SeansServisi.SatirlaraDonustur(uow,
                uow.Seanslar.Sorgu().AsNoTracking()
                    .Include(s => s.Film).Include(s => s.Salon)
                    .Where(s => s.BaslangicZamani >= bas && s.BaslangicZamani < bit)
                    .ToList());

            var ciroSeansBazinda = SeansCirolari(uow, seanslar.Select(s => s.Id).ToList());

            return seanslar
                .GroupBy(s => new { s.SalonAdi, s.SalonTipiAdi })
                .Select(g => new SalonDolulugu
                {
                    SalonAdi = g.Key.SalonAdi,
                    TipAdi = g.Key.SalonTipiAdi,
                    SeansSayisi = g.Count(),
                    ToplamKapasite = g.Sum(s => s.Kapasite),
                    SatilanBilet = g.Sum(s => s.Satilan),
                    Ciro = g.Sum(s => ciroSeansBazinda.TryGetValue(s.Id, out var c) ? c : 0)
                })
                .OrderByDescending(s => s.DolulukYuzde)
                .ToList();
        }

        public List<BiletTuruDagilimi> BiletTuruDagilimlari(DateTime baslangic, DateTime bitis)
        {
            var (bas, bit) = Aralik(baslangic, bitis);
            using var uow = new UnitOfWork();

            var satislar = uow.Db.Biletler
                .Where(b => b.SatisTarihi >= bas && b.SatisTarihi < bit)
                .Select(b => new { b.Tur, b.OdenenTutar })
                .ToList();

            return Enum.GetValues<BiletTuru>()
                .Select(tur => new BiletTuruDagilimi
                {
                    TurAdi = tur.Metin(),
                    BiletSayisi = satislar.Count(s => s.Tur == tur),
                    Ciro = satislar.Where(s => s.Tur == tur).Sum(s => s.OdenenTutar)
                })
                .Where(d => d.BiletSayisi > 0)
                .OrderByDescending(d => d.BiletSayisi)
                .ToList();
        }

        private static Dictionary<int, decimal> SeansCirolari(UnitOfWork uow, List<int> seansIdleri) =>
            uow.Db.Biletler
                .Where(b => seansIdleri.Contains(b.SeansId))
                .Select(b => new { b.SeansId, b.OdenenTutar })
                .ToList()
                .GroupBy(b => b.SeansId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.OdenenTutar));

        /// <summary>Tarih aralığını [başlangıç günü 00:00, bitiş günü + 1 00:00) biçimine getirir.</summary>
        private static (DateTime, DateTime) Aralik(DateTime baslangic, DateTime bitis)
        {
            var bas = baslangic.Date;
            var bit = bitis.Date.AddDays(1);
            if (bit <= bas)
                throw new DogrulamaHatasi("Bitiş tarihi başlangıç tarihinden önce olamaz.");
            if ((bit - bas).TotalDays > 366)
                throw new DogrulamaHatasi("Rapor aralığı en fazla 1 yıl olabilir.");
            return (bas, bit);
        }
    }
}
