using SinemaBiletSistemi.Business.Guvenlik;
using SinemaBiletSistemi.Business.Kampanyalar;
using SinemaBiletSistemi.DataAccess;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Kampanya yönetimi (ekle, düzenle, sil, aktif/pasif) ve sepete kampanya uygulama.
    /// Bir satışta birden fazla kampanya birleşmez; müşteriye EN AVANTAJLI olan otomatik uygulanır.
    /// </summary>
    public class KampanyaServisi
    {
        // ------------------------------------------------------------------
        // Sepet hesabı
        // ------------------------------------------------------------------

        /// <summary>Ekran için: seçilen koltuklar ve bilet türleriyle sepetin kampanyalı hesabı.</summary>
        public SepetHesabi Hesapla(SeansSatiri seans, IEnumerable<KoltukDurum> koltuklar, Func<int, BiletTuru> turGetir)
        {
            var kalemler = koltuklar
                .Select(k => new SepetKalemi(k.KoltukId,
                    BiletServisi.KoltukFiyati(seans.Fiyat, seans.SalonTipi, k.Tip, turGetir(k.KoltukId))))
                .ToList();

            using var uow = new UnitOfWork();
            return Hesapla(uow.Kampanyalar.Listele(k => k.Aktif), seans.Baslangic, kalemler);
        }

        /// <summary>Verilen kampanyalar arasından en çok indirim sağlayanı uygular.</summary>
        public static SepetHesabi Hesapla(IEnumerable<Kampanya> kampanyalar, DateTime seansZamani, IReadOnlyList<SepetKalemi> kalemler)
        {
            decimal araToplam = kalemler.Sum(k => k.Fiyat);
            var enIyi = new SepetHesabi
            {
                AraToplam = araToplam,
                Toplam = araToplam,
                Fiyatlar = kalemler.ToDictionary(k => k.KoltukId, k => k.Fiyat)
            };
            if (kalemler.Count == 0)
                return enIyi;

            foreach (var kural in kampanyalar.Select(KampanyaKurali.Olustur))
            {
                if (!kural.GecerliMi(seansZamani))
                    continue;

                var fiyatlar = kural.YeniFiyatlar(kalemler);
                decimal toplam = fiyatlar.Values.Sum();
                if (toplam < enIyi.Toplam)
                {
                    enIyi = new SepetHesabi
                    {
                        AraToplam = araToplam,
                        Toplam = toplam,
                        Fiyatlar = fiyatlar,
                        KampanyaAdi = kural.Kampanya.Ad,
                        KampanyaKosulu = kural.Kampanya.KosulMetni
                    };
                }
            }
            return enIyi;
        }

        /// <summary>Verilen günde geçerli olabilecek aktif kampanyalar (müşteriye duyurmak için).</summary>
        public List<Kampanya> GunGecerliKampanyalar(DateTime gun)
        {
            using var uow = new UnitOfWork();
            return uow.Kampanyalar.Listele(k => k.Aktif)
                .Where(k => k.BaslangicTarihi.Date <= gun.Date && (!k.BitisTarihi.HasValue || k.BitisTarihi.Value.Date >= gun.Date))
                .Where(k => k.Tur != KampanyaTuru.GunIndirimi || k.Gun == gun.DayOfWeek)
                .OrderBy(k => k.Ad)
                .ToList();
        }

        // ------------------------------------------------------------------
        // Yönetim (yalnızca yönetici)
        // ------------------------------------------------------------------

        public List<Kampanya> Listele()
        {
            using var uow = new UnitOfWork();
            return uow.Kampanyalar.Listele().OrderByDescending(k => k.Aktif).ThenBy(k => k.Ad).ToList();
        }

        public Kampanya? Getir(int id)
        {
            using var uow = new UnitOfWork();
            return uow.Kampanyalar.GetirId(id);
        }

        public int Kaydet(Kampanya kampanya)
        {
            YoneticiMi();
            kampanya.Ad = (kampanya.Ad ?? "").Trim();
            kampanya.Aciklama = string.IsNullOrWhiteSpace(kampanya.Aciklama) ? null : kampanya.Aciklama.Trim();
            Dogrula(kampanya);

            using var uow = new UnitOfWork();
            string adKucuk = kampanya.Ad.ToLowerInvariant();
            if (uow.Kampanyalar.Listele(k => k.Id != kampanya.Id).Any(k => k.Ad.ToLowerInvariant() == adKucuk))
                throw new DogrulamaHatasi($"\"{kampanya.Ad}\" adında bir kampanya zaten var.", nameof(Kampanya.Ad));

            if (kampanya.Id == 0)
                uow.Kampanyalar.Ekle(kampanya);
            else
                uow.Kampanyalar.Guncelle(kampanya);
            uow.Kaydet();
            return kampanya.Id;
        }

        public void AktiflikDegistir(int id)
        {
            YoneticiMi();
            using var uow = new UnitOfWork();
            var kampanya = uow.Kampanyalar.GetirId(id) ?? throw new DogrulamaHatasi("Kampanya bulunamadı.");
            kampanya.Aktif = !kampanya.Aktif;
            uow.Kaydet();
        }

        public void Sil(int id)
        {
            YoneticiMi();
            using var uow = new UnitOfWork();
            var kampanya = uow.Kampanyalar.GetirId(id) ?? throw new DogrulamaHatasi("Kampanya bulunamadı.");
            uow.Kampanyalar.Sil(kampanya);
            uow.Kaydet();
        }

        private static void Dogrula(Kampanya k)
        {
            if (k.Ad.Length < 3 || k.Ad.Length > 80)
                throw new DogrulamaHatasi("Kampanya adı 3–80 karakter olmalı.", nameof(Kampanya.Ad));
            if (!Enum.IsDefined(k.Tur))
                throw new DogrulamaHatasi("Kampanya türünü seçin.", nameof(Kampanya.Tur));

            switch (k.Tur)
            {
                case KampanyaTuru.GunIndirimi:
                    if (!k.Gun.HasValue)
                        throw new DogrulamaHatasi("İndirimin geçerli olacağı günü seçin.", nameof(Kampanya.Gun));
                    YuzdeKontrol(k);
                    break;
                case KampanyaTuru.MatineIndirimi:
                    if (!k.SaatOncesi.HasValue || k.SaatOncesi < 10 || k.SaatOncesi > 23)
                        throw new DogrulamaHatasi("Matine saati 10 ile 23 arasında olmalı.", nameof(Kampanya.SaatOncesi));
                    YuzdeKontrol(k);
                    break;
                case KampanyaTuru.AlOde:
                    if (k.AlAdet < 2 || k.AlAdet > 10)
                        throw new DogrulamaHatasi("\"Al\" adedi 2 ile 10 arasında olmalı.", nameof(Kampanya.AlAdet));
                    if (k.OdeAdet < 1 || k.OdeAdet >= k.AlAdet)
                        throw new DogrulamaHatasi("\"Öde\" adedi en az 1 ve \"Al\" adedinden küçük olmalı (ör. 4 al 3 öde).", nameof(Kampanya.OdeAdet));
                    break;
            }

            if (k.BitisTarihi.HasValue && k.BitisTarihi.Value.Date < k.BaslangicTarihi.Date)
                throw new DogrulamaHatasi("Bitiş tarihi başlangıç tarihinden önce olamaz.", nameof(Kampanya.BitisTarihi));
            if (k.Aciklama?.Length > 300)
                throw new DogrulamaHatasi("Açıklama en fazla 300 karakter olabilir.", nameof(Kampanya.Aciklama));
        }

        private static void YuzdeKontrol(Kampanya k)
        {
            if (k.IndirimYuzde < 1 || k.IndirimYuzde > 90)
                throw new DogrulamaHatasi("İndirim oranı %1 ile %90 arasında olmalı.", nameof(Kampanya.IndirimYuzde));
        }

        private static void YoneticiMi()
        {
            if (Oturum.Aktif?.Rol != KullaniciRolu.Yonetici)
                throw new DogrulamaHatasi("Bu işlem için yönetici yetkisi gerekiyor.");
        }

        /// <summary>Hiç kampanya yoksa üç örnek kampanya ekler.</summary>
        internal static void VarsayilanKampanyalariOlustur(SinemaDbContext db)
        {
            if (db.Kampanyalar.Any())
                return;

            var baslangic = DateTime.Today.AddDays(-30);
            db.Kampanyalar.AddRange(
                new Kampanya
                {
                    Ad = "Salı İndirimi", Tur = KampanyaTuru.GunIndirimi, Gun = DayOfWeek.Tuesday, IndirimYuzde = 30,
                    BaslangicTarihi = baslangic, Aciklama = "Her salı bütün seanslarda %30 indirim."
                },
                new Kampanya
                {
                    Ad = "Matine İndirimi", Tur = KampanyaTuru.MatineIndirimi, SaatOncesi = 14, IndirimYuzde = 20,
                    BaslangicTarihi = baslangic, Aciklama = "14:00'ten önce başlayan seanslarda %20 indirim."
                },
                new Kampanya
                {
                    Ad = "4 Al 3 Öde", Tur = KampanyaTuru.AlOde, AlAdet = 4, OdeAdet = 3,
                    BaslangicTarihi = baslangic, Aciklama = "Aynı seansa 4 bilet alana 1 bilet bedava."
                });
            db.SaveChanges();
        }
    }
}
