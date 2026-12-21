using Microsoft.EntityFrameworkCore;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Bilet satışı, iptali ve koltuk durumu işlemleri.
    /// </summary>
    public class BiletServisi
    {
        /// <summary>VIP olmayan salonlardaki VIP koltuklar için ek ücret oranı (%25).</summary>
        public const decimal VipKoltukFarki = 0.25m;

        /// <summary>Seans başladıktan sonra bilet satışının açık kaldığı süre.</summary>
        public const int SatisKapanisDakika = 15;

        public const int TekSeferdeEnFazlaBilet = 10;

        /// <summary>Bir koltuğun, seçilen bilet türüne göre fiyatını hesaplar.</summary>
        public static decimal KoltukFiyati(decimal seansFiyati, SalonTipi salonTipi, KoltukTipi koltukTipi, BiletTuru tur)
        {
            decimal taban = koltukTipi == KoltukTipi.VIP && salonTipi != SalonTipi.VIP
                ? seansFiyati * (1 + VipKoltukFarki)
                : seansFiyati;

            return BiletTipi.Getir(tur).FiyatHesapla(taban);
        }

        public List<KoltukDurum> KoltukDurumlari(int seansId)
        {
            using var uow = new UnitOfWork();

            var seans = uow.Seanslar.Listele(s => s.Id == seansId).FirstOrDefault()
                ?? throw new DogrulamaHatasi("Seans bulunamadı; silinmiş olabilir.");

            var koltuklar = uow.Koltuklar.Listele(k => k.SalonId == seans.SalonId);

            var biletler = uow.Biletler.Sorgu().AsNoTracking()
                .Include(b => b.Musteri)
                .Where(b => b.SeansId == seansId)
                .ToList()
                .ToDictionary(b => b.KoltukId);

            return koltuklar
                .OrderBy(k => k.SiraHarfi)
                .ThenBy(k => k.Numara)
                .Select(k =>
                {
                    biletler.TryGetValue(k.Id, out var bilet);
                    return new KoltukDurum
                    {
                        KoltukId = k.Id,
                        SiraHarfi = k.SiraHarfi,
                        Numara = k.Numara,
                        Tip = k.Tip,
                        Dolu = bilet != null,
                        BiletId = bilet?.Id,
                        BiletKodu = bilet?.BiletKodu,
                        MusteriAdi = bilet?.Musteri?.AdSoyad ?? (bilet != null ? "Misafir" : null),
                        BiletTuruAdi = bilet?.Tur.Metin(),
                        OdenenTutar = bilet?.OdenenTutar
                    };
                })
                .ToList();
        }

        /// <summary>Bütün koltuklar aynı bilet türüyle satılır.</summary>
        public SatisSonucu SatisYap(int seansId, IEnumerable<int> koltukIdleri, BiletTuru tur, int? musteriId) =>
            SatisYap(seansId, koltukIdleri.Distinct().ToDictionary(id => id, _ => tur), musteriId);

        /// <summary>
        /// Her koltuk kendi bilet türüyle satılır (ör. A5 Tam, A6 Öğrenci).
        /// Bütün biletler tek bir işlemde kaydedilir: biri kaydedilemezse hiçbiri kaydedilmez.
        /// </summary>
        public SatisSonucu SatisYap(int seansId, IReadOnlyDictionary<int, BiletTuru> koltukTurleri, int? musteriId)
        {
            var idler = koltukTurleri.Keys.ToList();

            if (idler.Count == 0)
                throw new DogrulamaHatasi("Lütfen koltuk haritasından en az bir koltuk seçin.");
            if (idler.Count > TekSeferdeEnFazlaBilet)
                throw new DogrulamaHatasi($"Tek seferde en fazla {TekSeferdeEnFazlaBilet} bilet satılabilir.");

            using var uow = new UnitOfWork();

            var seans = uow.Seanslar.Sorgu()
                .Include(s => s.Film)
                .Include(s => s.Salon)
                .FirstOrDefault(s => s.Id == seansId)
                ?? throw new DogrulamaHatasi("Seans bulunamadı; silinmiş olabilir.");

            if (DateTime.Now > seans.BaslangicZamani.AddMinutes(SatisKapanisDakika))
                throw new DogrulamaHatasi(
                    $"Bu seans {seans.BaslangicZamani:HH:mm}'de başladı; başladıktan {SatisKapanisDakika} dakika sonra satış kapanır.");

            Musteri? musteri = null;
            if (musteriId.HasValue)
                musteri = uow.Musteriler.GetirId(musteriId.Value)
                          ?? throw new DogrulamaHatasi("Seçilen müşteri bulunamadı.", "Musteri");

            // Çok biçimlilik: her bilet türü kendi kuralını uygular (ör. çocuk bileti yaş kontrolü)
            foreach (var tur in koltukTurleri.Values.Distinct())
                BiletTipi.Getir(tur).Dogrula(seans.Film!, musteri);

            var koltuklar = uow.Koltuklar.Listele(k => idler.Contains(k.Id));
            if (koltuklar.Count != idler.Count || koltuklar.Any(k => k.SalonId != seans.SalonId))
                throw new DogrulamaHatasi("Seçilen koltuklar bu seansın salonuna ait değil. Lütfen koltuk haritasını yenileyin.");

            var doluKoltukIdleri = uow.Biletler
                .Listele(b => b.SeansId == seansId && idler.Contains(b.KoltukId))
                .Select(b => b.KoltukId)
                .ToHashSet();
            if (doluKoltukIdleri.Count > 0)
            {
                var kodlar = koltuklar.Where(k => doluKoltukIdleri.Contains(k.Id)).Select(k => k.Kod);
                throw new DogrulamaHatasi($"{string.Join(", ", kodlar)} koltuğu az önce satıldı. Lütfen başka koltuk seçin.");
            }

            // Kampanya: en avantajlı aktif kampanya bütün sepete uygulanır
            var kalemler = koltuklar
                .Select(k => new Kampanyalar.SepetKalemi(k.Id, KoltukFiyati(seans.Fiyat, seans.Salon!.Tip, k.Tip, koltukTurleri[k.Id])))
                .ToList();
            var hesap = KampanyaServisi.Hesapla(uow.Kampanyalar.Listele(k => k.Aktif), seans.BaslangicZamani, kalemler);

            var simdi = DateTime.Now;
            var sonuc = new SatisSonucu
            {
                FilmAdi = seans.Film!.Ad,
                SalonAdi = seans.Salon!.Ad,
                SeansZamani = seans.BaslangicZamani,
                MusteriAdi = musteri?.AdSoyad ?? "Misafir",
                BiletTuruAdi = TurOzeti(koltukTurleri.Values),
                KampanyaAdi = hesap.KampanyaVar ? hesap.KampanyaAdi : null,
                Indirim = hesap.KampanyaVar ? hesap.Indirim : 0m
            };

            foreach (var koltuk in koltuklar.OrderBy(k => k.SiraHarfi).ThenBy(k => k.Numara))
            {
                var tur = koltukTurleri[koltuk.Id];
                var bilet = new Bilet
                {
                    BiletKodu = $"SB{simdi:yyMMddHHmmss}-{koltuk.Kod}",
                    SeansId = seans.Id,
                    KoltukId = koltuk.Id,
                    MusteriId = musteri?.Id,
                    Tur = tur,
                    OdenenTutar = hesap.Fiyatlar[koltuk.Id],
                    KampanyaAdi = hesap.KampanyaVar ? hesap.KampanyaAdi : null,
                    SatisTarihi = simdi
                };
                uow.Biletler.Ekle(bilet);

                sonuc.Biletler.Add(new BiletSatiri
                {
                    BiletKodu = bilet.BiletKodu,
                    FilmAdi = sonuc.FilmAdi,
                    SalonAdi = sonuc.SalonAdi,
                    SeansZamani = seans.BaslangicZamani,
                    KoltukKodu = koltuk.Kod,
                    TurAdi = tur.Metin(),
                    OdenenTutar = bilet.OdenenTutar,
                    SatisTarihi = simdi,
                    MusteriAdi = sonuc.MusteriAdi
                });
            }

            try
            {
                uow.Kaydet();
            }
            catch (DbUpdateException)
            {
                // Benzersiz indeks (SeansId + KoltukId) aynı koltuğun iki kez satılmasını engeller
                throw new DogrulamaHatasi(
                    "Seçtiğiniz koltuklardan biri aynı anda başka bir satışta kullanıldı. " +
                    "Koltuk haritası yenilenecek, lütfen tekrar deneyin.");
            }

            return sonuc;
        }

        /// <summary>"2 Tam, 1 Öğrenci" gibi kısa özet.</summary>
        public static string TurOzeti(IEnumerable<BiletTuru> turler) =>
            string.Join(", ", turler
                .GroupBy(t => t)
                .OrderBy(g => g.Key)
                .Select(g => $"{g.Count()} {BiletTipi.Getir(g.Key).Ad}"));

        /// <summary>Bileti iptal eder ve iade edilecek tutarı döndürür.</summary>
        public decimal IptalEt(int biletId)
        {
            using var uow = new UnitOfWork();
            var bilet = uow.Biletler.Sorgu()
                .Include(b => b.Seans)
                .FirstOrDefault(b => b.Id == biletId)
                ?? throw new DogrulamaHatasi("Bilet bulunamadı; daha önce iptal edilmiş olabilir.");

            if (bilet.Seans != null && DateTime.Now >= bilet.Seans.BaslangicZamani)
                throw new DogrulamaHatasi("Başlamış ya da geçmiş bir seansın bileti iptal edilemez.");

            decimal iade = bilet.OdenenTutar;
            uow.Biletler.Sil(bilet);
            uow.Kaydet();
            return iade;
        }

        public List<BiletSatiri> MusteriBiletleri(int musteriId)
        {
            using var uow = new UnitOfWork();
            return uow.Biletler.Sorgu().AsNoTracking()
                .Include(b => b.Seans).ThenInclude(s => s!.Film)
                .Include(b => b.Seans).ThenInclude(s => s!.Salon)
                .Include(b => b.Koltuk)
                .Where(b => b.MusteriId == musteriId)
                .ToList()
                .OrderByDescending(b => b.Seans!.BaslangicZamani)
                .Select(b => new BiletSatiri
                {
                    Id = b.Id,
                    BiletKodu = b.BiletKodu,
                    FilmAdi = b.Seans?.Film?.Ad ?? "",
                    SalonAdi = b.Seans?.Salon?.Ad ?? "",
                    SeansZamani = b.Seans?.BaslangicZamani ?? default,
                    KoltukKodu = b.Koltuk?.Kod ?? "",
                    TurAdi = b.Tur.Metin(),
                    OdenenTutar = b.OdenenTutar,
                    SatisTarihi = b.SatisTarihi
                })
                .ToList();
        }
    }
}
