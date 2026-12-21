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
        /// <summary>Ödeme onaylanıp biletler kesildiyse dolu; ödeme reddedildiyse null.</summary>
        public SatisSonucu? Satis { get; init; }

        public OdemeSonucu Odeme { get; init; } = new();

        public bool Basarili => Odeme.Onaylandi && Satis != null;
    }

    /// <summary>
    /// Müşteri modunda (kiosk) satın alma.
    /// Akış: OnKontrol (bilgiler, kart, koltuklar hâlâ boş mu) → müşteriyi bul/kaydet → ödeme → biletleri kes.
    /// Beklenen durumlar (eksik bilgi, hatalı kart, banka reddi, koltuğun az önce satılması) hata fırlatmaz;
    /// KontrolSonucu ve OnlineSatisSonucu ile bildirilir. Böylece ekran akışı hiç kesilmez.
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

        private readonly KampanyaServisi kampanyaServisi = new();

        /// <summary>Seçilen koltukların, her birinin kendi bilet türüyle ve kampanya uygulanmış hesabı.</summary>
        public Kampanyalar.SepetHesabi Hesapla(SeansSatiri seans, IEnumerable<KoltukDurum> koltuklar, IReadOnlyDictionary<int, BiletTuru> turler) =>
            kampanyaServisi.Hesapla(seans, koltuklar, id => turler.TryGetValue(id, out var tur) ? tur : BiletTuru.Tam);

        /// <summary>Ödenecek tutar (kampanya düşülmüş).</summary>
        public decimal Tutar(SeansSatiri seans, IEnumerable<KoltukDurum> koltuklar, IReadOnlyDictionary<int, BiletTuru> turler) =>
            Hesapla(seans, koltuklar, turler).Toplam;

        /// <summary>
        /// Ödemeden önce her şeyi kontrol eder; ilk sorunu döndürür (hata fırlatmaz).
        /// </summary>
        public KontrolSonucu OnKontrol(SeansSatiri seans, IReadOnlyCollection<KoltukDurum> koltuklar,
                                       IletisimBilgisi iletisim, KartBilgisi kart)
        {
            if (koltuklar.Count == 0)
                return KontrolSonucu.Hata("Lütfen en az bir koltuk seçin.", "Koltuk");

            // İletişim bilgileri
            var parcalar = (iletisim.AdSoyad ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parcalar.Length < 2)
                return KontrolSonucu.Hata("Adınızı ve soyadınızı yazın.", nameof(IletisimBilgisi.AdSoyad));
            if (string.IsNullOrWhiteSpace(iletisim.Telefon))
                return KontrolSonucu.Hata("Telefon numaranızı yazın. Bilet bilgileriniz bu numaraya bağlanır.", nameof(IletisimBilgisi.Telefon));

            var musteriKontrol = MusteriServisi.Kontrol(YeniMusteri(iletisim));
            if (!musteriKontrol.Gecerli)
                return KontrolSonucu.Hata(musteriKontrol.Mesaj!, AlanEsle(musteriKontrol.Alan));

            // Kart
            var kartKontrol = odemeServisi.KartiKontrolEt(kart);
            if (!kartKontrol.Gecerli)
                return kartKontrol;

            // Seans ve koltuklar hâlâ satılabilir mi?
            if (DateTime.Now > seans.Baslangic.AddMinutes(BiletServisi.SatisKapanisDakika))
                return KontrolSonucu.Hata("Bu seansın satışı kapandı. Lütfen başka bir seans seçin.", "Seans");

            var dolular = biletServisi.KoltukDurumlari(seans.Id)
                .Where(d => d.Dolu)
                .Select(d => d.KoltukId)
                .ToHashSet();
            var alinmis = koltuklar.Where(k => dolular.Contains(k.KoltukId)).Select(k => k.Kod).ToList();
            if (alinmis.Count > 0)
                return KontrolSonucu.Hata(
                    $"{string.Join(", ", alinmis)} numaralı koltuk az önce başka bir müşteri tarafından alındı. Lütfen başka bir koltuk seçin.",
                    "Koltuk");

            return KontrolSonucu.Tamam;
        }

        /// <summary>
        /// Satın alma. Ödeme reddedilirse hata fırlatmaz; Odeme.Onaylandi = false olan sonuç döner.
        /// </summary>
        public OnlineSatisSonucu SatinAl(SeansSatiri seans, IReadOnlyCollection<KoltukDurum> koltuklar,
                                        IReadOnlyDictionary<int, BiletTuru> turler, IletisimBilgisi iletisim, KartBilgisi kart)
        {
            // Ekran önce OnKontrol'ü çağırır; buraya hatalı bilgiyle gelinmesi beklenmez
            var kontrol = OnKontrol(seans, koltuklar, iletisim, kart);
            if (!kontrol.Gecerli)
                throw new DogrulamaHatasi(kontrol.Mesaj!, kontrol.Alan);

            int musteriId = MusteriBulVeyaKaydet(iletisim);
            decimal tutar = Tutar(seans, koltuklar, turler);

            var odeme = odemeServisi.OdemeAl(kart, tutar);
            if (!odeme.Onaylandi)
                return new OnlineSatisSonucu { Odeme = odeme };

            try
            {
                var koltukTurleri = koltuklar.ToDictionary(k => k.KoltukId,
                    k => turler.TryGetValue(k.KoltukId, out var tur) ? tur : BiletTuru.Tam);
                var satis = biletServisi.SatisYap(seans.Id, koltukTurleri, musteriId);
                return new OnlineSatisSonucu { Satis = satis, Odeme = odeme };
            }
            catch (DogrulamaHatasi ex)
            {
                // Çok nadir: kontrol ile satış arasındaki birkaç milisaniyede koltuk satıldı
                odemeServisi.IadeEt(odeme);
                throw new DogrulamaHatasi(ex.Message + "\n\nKartınızdan çekilen tutar iade edildi.", "Koltuk");
            }
        }

        /// <summary>Telefona göre kayıtlı müşteriyi bulur; yoksa yeni müşteri olarak kaydeder.</summary>
        private int MusteriBulVeyaKaydet(IletisimBilgisi iletisim)
        {
            var musteri = YeniMusteri(iletisim);
            using (var uow = new UnitOfWork())
            {
                var kayitli = uow.Musteriler.Sorgu().FirstOrDefault(m => m.Telefon == musteri.Telefon);
                if (kayitli != null)
                    return kayitli.Id;
            }
            return musteriServisi.Kaydet(musteri);
        }

        private static Musteri YeniMusteri(IletisimBilgisi iletisim)
        {
            var parcalar = (iletisim.AdSoyad ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return new Musteri
            {
                Ad = parcalar.Length > 1 ? string.Join(' ', parcalar[..^1]) : (parcalar.FirstOrDefault() ?? ""),
                Soyad = parcalar.Length > 1 ? parcalar[^1] : "",
                Telefon = MusteriServisi.TelefonuDuzenle(iletisim.Telefon),
                Eposta = string.IsNullOrWhiteSpace(iletisim.Eposta) ? null : iletisim.Eposta.Trim().ToLowerInvariant()
            };
        }

        /// <summary>Müşteri alan adlarını ödeme ekranındaki kutulara eşler.</summary>
        private static string? AlanEsle(string? musteriAlani) => musteriAlani switch
        {
            nameof(Musteri.Telefon) => nameof(IletisimBilgisi.Telefon),
            nameof(Musteri.Eposta) => nameof(IletisimBilgisi.Eposta),
            nameof(Musteri.Ad) or nameof(Musteri.Soyad) => nameof(IletisimBilgisi.AdSoyad),
            _ => musteriAlani
        };
    }
}
