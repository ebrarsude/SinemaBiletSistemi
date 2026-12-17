using System.Globalization;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Salon ve koltuk planı işlemleri.
    /// </summary>
    public class SalonServisi
    {
        private static readonly CultureInfo Turkce = new("tr-TR");

        public List<SalonSatiri> Listele()
        {
            using var uow = new UnitOfWork();
            var salonlar = uow.Salonlar.Listele();

            var koltukSayilari = uow.Db.Koltuklar
                .GroupBy(k => new { k.SalonId, k.Tip })
                .Select(g => new { g.Key.SalonId, g.Key.Tip, Sayi = g.Count() })
                .ToList();

            var bugun = DateTime.Today;
            var gelecekSeanslar = uow.Db.Seanslar
                .Where(s => s.BaslangicZamani >= bugun)
                .GroupBy(s => s.SalonId)
                .Select(g => new { SalonId = g.Key, Sayi = g.Count() })
                .ToList();

            return salonlar
                .OrderBy(s => s.Ad, StringComparer.Create(Turkce, true))
                .Select(s => new SalonSatiri
                {
                    Id = s.Id,
                    Ad = s.Ad,
                    Tip = s.Tip,
                    SiraSayisi = s.SiraSayisi,
                    SiraBasinaKoltuk = s.SiraBasinaKoltuk,
                    Kapasite = koltukSayilari.Where(k => k.SalonId == s.Id).Sum(k => k.Sayi),
                    VipKoltuk = koltukSayilari.Where(k => k.SalonId == s.Id && k.Tip == KoltukTipi.VIP).Sum(k => k.Sayi),
                    EngelliKoltuk = koltukSayilari.Where(k => k.SalonId == s.Id && k.Tip == KoltukTipi.Engelli).Sum(k => k.Sayi),
                    GelecekSeansSayisi = gelecekSeanslar.FirstOrDefault(g => g.SalonId == s.Id)?.Sayi ?? 0
                })
                .ToList();
        }

        public List<Salon> SalonlariGetir()
        {
            using var uow = new UnitOfWork();
            return uow.Salonlar.Listele()
                .OrderBy(s => s.Ad, StringComparer.Create(Turkce, true))
                .ToList();
        }

        public Salon? Getir(int id)
        {
            using var uow = new UnitOfWork();
            return uow.Salonlar.GetirId(id);
        }

        /// <summary>Salonun koltuklarını, bilet durumu olmadan (boş) döndürür. Önizleme için kullanılır.</summary>
        public List<KoltukDurum> KoltukPlani(int salonId)
        {
            using var uow = new UnitOfWork();
            return uow.Koltuklar.Listele(k => k.SalonId == salonId)
                .Select(k => new KoltukDurum
                {
                    KoltukId = k.Id,
                    SiraHarfi = k.SiraHarfi,
                    Numara = k.Numara,
                    Tip = k.Tip
                })
                .ToList();
        }

        /// <summary>Kaydedilmemiş bir salon için koltuk planı önizlemesi üretir.</summary>
        public static List<KoltukDurum> OnizlemePlani(SalonTipi tip, int siraSayisi, int siraBasinaKoltuk)
        {
            var gecici = new Salon { Tip = tip, SiraSayisi = siraSayisi, SiraBasinaKoltuk = siraBasinaKoltuk };
            int sayac = 1;
            return KoltukPlaniUretici.Uret(gecici)
                .Select(k => new KoltukDurum
                {
                    KoltukId = sayac++,
                    SiraHarfi = k.SiraHarfi,
                    Numara = k.Numara,
                    Tip = k.Tip
                })
                .ToList();
        }

        public void Kaydet(Salon salon)
        {
            salon.Ad = (salon.Ad ?? "").Trim();
            Dogrula(salon);

            using var uow = new UnitOfWork();

            string adKucuk = salon.Ad.ToLower(Turkce);
            if (uow.Salonlar.Listele(s => s.Id != salon.Id).Any(s => s.Ad.ToLower(Turkce) == adKucuk))
                throw new DogrulamaHatasi($"\"{salon.Ad}\" adında bir salon zaten var.", nameof(Salon.Ad));

            using var islem = uow.Db.Database.BeginTransaction();

            if (salon.Id == 0)
            {
                var yeni = new Salon
                {
                    Ad = salon.Ad,
                    Tip = salon.Tip,
                    SiraSayisi = salon.SiraSayisi,
                    SiraBasinaKoltuk = salon.SiraBasinaKoltuk
                };
                foreach (var koltuk in KoltukPlaniUretici.Uret(yeni))
                {
                    koltuk.Salon = null;
                    yeni.Koltuklar.Add(koltuk);
                }
                uow.Salonlar.Ekle(yeni);
                uow.Kaydet();
            }
            else
            {
                var mevcut = uow.Salonlar.GetirId(salon.Id)
                    ?? throw new DogrulamaHatasi("Salon bulunamadı; silinmiş olabilir.");

                bool planDegisti = mevcut.SiraSayisi != salon.SiraSayisi
                                   || mevcut.SiraBasinaKoltuk != salon.SiraBasinaKoltuk
                                   || mevcut.Tip != salon.Tip;

                if (planDegisti)
                {
                    bool biletVar = uow.Db.Biletler.Any(b => b.Seans!.SalonId == salon.Id);
                    if (biletVar)
                        throw new DogrulamaHatasi(
                            "Bu salonda satılmış biletler olduğu için koltuk planı (salon tipi, sıra ya da koltuk sayısı) " +
                            "değiştirilemez. Salonun yalnızca adını değiştirebilirsiniz.", nameof(Salon.SiraSayisi));

                    // Önce eski koltukları sil, sonra yenilerini ekle
                    var eskiKoltuklar = uow.Koltuklar.Sorgu().Where(k => k.SalonId == salon.Id).ToList();
                    foreach (var k in eskiKoltuklar)
                        uow.Koltuklar.Sil(k);
                    uow.Kaydet();
                }

                mevcut.Ad = salon.Ad;
                mevcut.Tip = salon.Tip;
                mevcut.SiraSayisi = salon.SiraSayisi;
                mevcut.SiraBasinaKoltuk = salon.SiraBasinaKoltuk;

                if (planDegisti)
                {
                    foreach (var koltuk in KoltukPlaniUretici.Uret(mevcut))
                    {
                        koltuk.Salon = null;
                        koltuk.SalonId = mevcut.Id;
                        uow.Koltuklar.Ekle(koltuk);
                    }
                }

                uow.Kaydet();
            }

            islem.Commit();
        }

        public void Sil(int id)
        {
            using var uow = new UnitOfWork();
            var salon = uow.Salonlar.GetirId(id)
                ?? throw new DogrulamaHatasi("Salon bulunamadı; silinmiş olabilir.");

            int seansSayisi = uow.Seanslar.Listele(s => s.SalonId == id).Count;
            if (seansSayisi > 0)
                throw new DogrulamaHatasi(
                    $"\"{salon.Ad}\" salonunda {seansSayisi} seans tanımlı olduğu için salon silinemez. " +
                    "Önce bu salonun seanslarını silmelisiniz.");

            uow.Salonlar.Sil(salon);
            uow.Kaydet();
        }

        private static void Dogrula(Salon salon)
        {
            if (string.IsNullOrWhiteSpace(salon.Ad))
                throw new DogrulamaHatasi("Salon adı boş bırakılamaz.", nameof(Salon.Ad));
            if (salon.Ad.Length > 50)
                throw new DogrulamaHatasi("Salon adı en fazla 50 karakter olabilir.", nameof(Salon.Ad));
            if (salon.SiraSayisi < 1 || salon.SiraSayisi > KoltukPlaniUretici.EnFazlaSira)
                throw new DogrulamaHatasi(
                    $"Sıra sayısı 1 ile {KoltukPlaniUretici.EnFazlaSira} arasında olmalıdır.", nameof(Salon.SiraSayisi));
            if (salon.SiraBasinaKoltuk < 2 || salon.SiraBasinaKoltuk > KoltukPlaniUretici.EnFazlaKoltuk)
                throw new DogrulamaHatasi(
                    $"Sıra başına koltuk sayısı 2 ile {KoltukPlaniUretici.EnFazlaKoltuk} arasında olmalıdır.",
                    nameof(Salon.SiraBasinaKoltuk));
        }
    }
}
