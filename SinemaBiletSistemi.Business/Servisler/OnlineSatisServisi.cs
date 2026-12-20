using SinemaBiletSistemi.Business.Odeme;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>Müşterinin ödeme ekranında girdiği iletişim bilgileri.</summary>
    public sealed class IletisimBilgisi
    {
        public string AdSoyad { get; init; } = "";
        public string Telefon { get; init; } = "";
        public string? Eposta { get; init; }
    }

    public sealed class OnlineSatisSonucu
    {
        public SatisSonucu Satis { get; init; } = new();
        public OdemeSonucu Odeme { get; init; } = new();
    }

    /// <summary>
    /// Müşteri modunda (kiosk) satın alma: iletişim bilgisini doğrular, müşteriyi bulur ya da kaydeder,
    /// ödemeyi alır ve biletleri keser. Koltuk o sırada başkasına satıldıysa ödeme iade edilir.
    /// </summary>
    public class OnlineSatisServisi
    {
        private readonly IOdemeServisi odemeServisi;
        private readonly BiletServisi biletServisi = new();
        private readonly MusteriServisi musteriServisi = new();

        public OnlineSatisServisi(IOdemeServisi? odemeServisi = null)
        {
            this.odemeServisi = odemeServisi ?? new SimuleOdemeServisi();
        }

        /// <summary>Seçilen koltukların, verilen bilet türüyle toplam tutarı.</summary>
        public decimal Tutar(SeansSatiri seans, IEnumerable<KoltukDurum> koltuklar, BiletTuru tur) =>
            koltuklar.Sum(k => BiletServisi.KoltukFiyati(seans.Fiyat, seans.SalonTipi, k.Tip, tur));

        public OnlineSatisSonucu SatinAl(SeansSatiri seans, IReadOnlyCollection<KoltukDurum> koltuklar,
                                        BiletTuru tur, IletisimBilgisi iletisim, KartBilgisi kart)
        {
            if (koltuklar.Count == 0)
                throw new DogrulamaHatasi("Lütfen en az bir koltuk seçin.");

            int musteriId = MusteriBulVeyaKaydet(iletisim);
            decimal tutar = Tutar(seans, koltuklar, tur);

            // 1) Ödemeyi al  2) biletleri kes  3) bilet kesilemezse ödemeyi iade et
            var odeme = odemeServisi.OdemeAl(kart, tutar);
            try
            {
                var satis = biletServisi.SatisYap(seans.Id, koltuklar.Select(k => k.KoltukId), tur, musteriId);
                return new OnlineSatisSonucu { Satis = satis, Odeme = odeme };
            }
            catch (DogrulamaHatasi ex)
            {
                odemeServisi.IadeEt(odeme);
                throw new DogrulamaHatasi(ex.Message + "\n\nKartınızdan çekilen tutar iade edildi.", ex.Alan);
            }
        }

        /// <summary>Telefona göre kayıtlı müşteriyi bulur; yoksa yeni müşteri olarak kaydeder.</summary>
        private int MusteriBulVeyaKaydet(IletisimBilgisi iletisim)
        {
            string adSoyad = (iletisim.AdSoyad ?? "").Trim();
            var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parcalar.Length < 2)
                throw new DogrulamaHatasi("Adınızı ve soyadınızı yazın.", nameof(IletisimBilgisi.AdSoyad));

            string telefon = MusteriServisi.TelefonuDuzenle(iletisim.Telefon);
            if (string.IsNullOrWhiteSpace(iletisim.Telefon))
                throw new DogrulamaHatasi("Telefon numaranızı yazın. Bilet bilgileriniz bu numaraya bağlanır.", nameof(IletisimBilgisi.Telefon));

            using (var uow = new UnitOfWork())
            {
                var kayitli = uow.Musteriler.Sorgu().FirstOrDefault(m => m.Telefon == telefon);
                if (kayitli != null)
                    return kayitli.Id;
            }

            // Yeni müşteri: doğrulama kuralları (telefon biçimi, e-posta) MusteriServisi'nde uygulanır
            var musteri = new Musteri
            {
                Ad = string.Join(' ', parcalar[..^1]),
                Soyad = parcalar[^1],
                Telefon = telefon,
                Eposta = iletisim.Eposta
            };
            try
            {
                return musteriServisi.Kaydet(musteri);
            }
            catch (DogrulamaHatasi ex)
            {
                // Müşteri alan adlarını ödeme ekranındaki kutulara eşle
                string? alan = ex.Alan switch
                {
                    nameof(Musteri.Telefon) => nameof(IletisimBilgisi.Telefon),
                    nameof(Musteri.Eposta) => nameof(IletisimBilgisi.Eposta),
                    nameof(Musteri.Ad) or nameof(Musteri.Soyad) => nameof(IletisimBilgisi.AdSoyad),
                    _ => ex.Alan
                };
                throw new DogrulamaHatasi(ex.Message, alan);
            }
        }
    }
}
