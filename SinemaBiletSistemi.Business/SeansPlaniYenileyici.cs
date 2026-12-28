using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.DataAccess;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Örnek seanslar ilk açılışta yalnızca birkaç günlüğüne oluşturulduğu için zamanla tükenir
    /// ve müşteri ekranı boş kalır. Bu sınıf her açılışta önümüzdeki günleri kontrol eder;
    /// hiç seansı olmayan günlere örnek verideki düzenle (her salonda günde 4 seans) seans ekler.
    /// Böylece program hangi tarihte açılırsa açılsın satışa açık seanslar bulunur.
    /// Elle seans eklenmiş günlere dokunulmaz.
    /// </summary>
    internal static class SeansPlaniYenileyici
    {
        /// <summary>Bugünden itibaren kaç günün seansı hazır tutulur.</summary>
        public const int IleriGunSayisi = 14;

        private static readonly TimeSpan[] Saatler =
        {
            new(10, 30, 0), new(14, 0, 0), new(17, 30, 0), new(21, 0, 0)
        };

        public static void Uygula(SinemaDbContext db)
        {
            var salonlar = db.Salonlar.OrderBy(s => s.Id).ToList();
            var filmler = db.Filmler.Where(f => f.VizyondaMi).OrderBy(f => f.Id).ToList();
            if (salonlar.Count == 0 || filmler.Count == 0)
                return;

            var bugun = DateTime.Today;
            var bitis = bugun.AddDays(IleriGunSayisi);

            // Seansı olan günler (tarih karşılaştırması bellekte yapılır)
            var doluGunler = db.Seanslar
                .Where(s => s.BaslangicZamani >= bugun && s.BaslangicZamani < bitis)
                .Select(s => s.BaslangicZamani)
                .ToList()
                .Select(z => z.Date)
                .ToHashSet();

            var yeniSeanslar = new List<Seans>();
            for (var tarih = bugun; tarih < bitis; tarih = tarih.AddDays(1))
            {
                if (doluGunler.Contains(tarih))
                    continue;

                // O tarihte vizyona girmiş filmler
                var uygunlar = filmler.Where(f => f.VizyonTarihi.Date <= tarih).ToList();
                if (uygunlar.Count == 0)
                    continue;

                // Film sırası güne, salona ve saate göre döner (her gün farklı dağılım)
                int gunNo = (tarih - new DateTime(2026, 1, 1)).Days;
                for (int s = 0; s < salonlar.Count; s++)
                {
                    for (int i = 0; i < Saatler.Length; i++)
                    {
                        var film = uygunlar[(gunNo + s * 3 + i) % uygunlar.Count];
                        decimal fiyat = SeansServisi.OnerilenFiyat(salonlar[s].Tip);
                        if (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                            fiyat += 20;

                        yeniSeanslar.Add(new Seans
                        {
                            FilmId = film.Id,
                            SalonId = salonlar[s].Id,
                            BaslangicZamani = tarih.Add(Saatler[i]),
                            Fiyat = fiyat
                        });
                    }
                }
            }

            if (yeniSeanslar.Count == 0)
                return;
            db.Seanslar.AddRange(yeniSeanslar);
            db.SaveChanges();
        }
    }
}
