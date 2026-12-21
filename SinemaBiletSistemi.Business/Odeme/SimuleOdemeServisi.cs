using System.Globalization;

namespace SinemaBiletSistemi.Business.Odeme
{
    /// <summary>
    /// Ders projesi için ödeme simülasyonu: gerçek para çekilmez, kart bilgisi saklanmaz.
    /// Yine de gerçek bir ödeme sayfasındaki kontroller yapılır:
    ///  • Kart numarası Luhn algoritmasıyla doğrulanır
    ///  • Son kullanma tarihi geçmiş olamaz, CVV 3 (Amex'te 4) haneli olmalı
    ///  • Sonu 0002 ile biten geçerli kartlar "yetersiz bakiye", 0119 ile bitenler "internet alışverişine kapalı"
    ///    nedeniyle reddedilir — ret senaryosunu denemek için.
    /// Beklenen durumlar (hatalı kart, ret) istisna fırlatmaz; KontrolSonucu / OdemeSonucu ile bildirilir.
    /// </summary>
    public sealed class SimuleOdemeServisi : IOdemeServisi
    {
        public const string TestKarti = "4242 4242 4242 4242";

        public KontrolSonucu KartiKontrolEt(KartBilgisi kart)
        {
            string sahip = (kart.KartSahibi ?? "").Trim();
            if (sahip.Length < 5 || !sahip.Contains(' ') || sahip.Any(char.IsDigit))
                return KontrolSonucu.Hata("Kart üzerindeki adı ve soyadı yazın.", nameof(KartBilgisi.KartSahibi));

            string numara = SadeceRakam(kart.KartNumarasi);
            string marka = Marka(numara);
            int beklenenUzunluk = marka == "American Express" ? 15 : 16;
            if (numara.Length != beklenenUzunluk)
                return KontrolSonucu.Hata($"Kart numarası {beklenenUzunluk} haneli olmalı.", nameof(KartBilgisi.KartNumarasi));
            if (!LuhnGecerli(numara))
                return KontrolSonucu.Hata("Kart numarası geçersiz. Lütfen rakamları kontrol edin.", nameof(KartBilgisi.KartNumarasi));

            if (!DateTime.TryParseExact(kart.SonKullanma?.Trim(), "MM/yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var skt))
                return KontrolSonucu.Hata("Son kullanma tarihini AA/YY biçiminde yazın (ör. 08/28).", nameof(KartBilgisi.SonKullanma));
            var ayinSonu = new DateTime(skt.Year, skt.Month, 1).AddMonths(1);
            if (ayinSonu <= DateTime.Today)
                return KontrolSonucu.Hata("Kartın son kullanma tarihi geçmiş.", nameof(KartBilgisi.SonKullanma));

            string cvv = SadeceRakam(kart.Cvv);
            int cvvUzunlugu = marka == "American Express" ? 4 : 3;
            if (cvv.Length != cvvUzunlugu || cvv.Length != (kart.Cvv ?? "").Trim().Length)
                return KontrolSonucu.Hata($"Güvenlik kodu (CVV) {cvvUzunlugu} haneli olmalı.", nameof(KartBilgisi.Cvv));

            return KontrolSonucu.Tamam;
        }

        public OdemeSonucu OdemeAl(KartBilgisi kart, decimal tutar)
        {
            // Bu noktaya geçersiz kartla gelinmesi bir program hatasıdır (ekran önce KartiKontrolEt'i çağırır)
            var kontrol = KartiKontrolEt(kart);
            if (!kontrol.Gecerli)
                throw new DogrulamaHatasi(kontrol.Mesaj!, kontrol.Alan);
            if (tutar <= 0)
                throw new DogrulamaHatasi("Ödenecek tutar bulunamadı.");

            string numara = SadeceRakam(kart.KartNumarasi);
            string maskeli = $"**** **** **** {numara[^4..]}";
            string marka = Marka(numara);

            // Banka reddi senaryoları (test için): numara doğru olsa bile ödeme onaylanmaz
            (string Neden, string Aciklama)? ret =
                numara.EndsWith("0002") ? ("Yetersiz bakiye",
                    $"Kartınızın bakiyesi bu işlem için yetersiz ({tutar:c2}).\nKartınızdan herhangi bir tutar çekilmedi.")
                : numara.EndsWith("0119") ? ("Kart internet alışverişine kapalı",
                    "Kartınız internet alışverişine kapalı görünüyor. Bankanızın uygulamasından açabilir ya da başka bir kart deneyebilirsiniz.\nKartınızdan herhangi bir tutar çekilmedi.")
                : null;

            if (ret is { } r)
                return new OdemeSonucu
                {
                    Onaylandi = false,
                    MaskeliKart = maskeli,
                    KartMarkasi = marka,
                    Tutar = tutar,
                    RetNedeni = r.Neden,
                    RetAciklamasi = r.Aciklama
                };

            return new OdemeSonucu
            {
                Onaylandi = true,
                IslemNo = $"TRX{DateTime.Now:yyMMddHHmmss}{Random.Shared.Next(100, 999)}",
                MaskeliKart = maskeli,
                KartMarkasi = marka,
                Tutar = tutar
            };
        }

        public void IadeEt(OdemeSonucu odeme)
        {
            // Simülasyonda yapılacak bir şey yok; gerçek POS'ta burada iade isteği gönderilir.
        }

        public static string SadeceRakam(string? metin) =>
            new string((metin ?? "").Where(char.IsDigit).ToArray());

        public static string Marka(string numara) =>
            numara.StartsWith('4') ? "Visa"
            : numara.Length >= 2 && numara[0] == '5' && numara[1] is >= '1' and <= '5' ? "Mastercard"
            : numara.StartsWith("34") || numara.StartsWith("37") ? "American Express"
            : numara.StartsWith("9792") ? "Troy"
            : "Kart";

        /// <summary>Luhn (mod 10) algoritması: kart numarasındaki yazım hatalarını yakalar.</summary>
        public static bool LuhnGecerli(string numara)
        {
            int toplam = 0;
            bool ikiKati = false;
            for (int i = numara.Length - 1; i >= 0; i--)
            {
                int rakam = numara[i] - '0';
                if (ikiKati)
                {
                    rakam *= 2;
                    if (rakam > 9) rakam -= 9;
                }
                toplam += rakam;
                ikiKati = !ikiKati;
            }
            return numara.Length > 0 && toplam % 10 == 0;
        }
    }
}
