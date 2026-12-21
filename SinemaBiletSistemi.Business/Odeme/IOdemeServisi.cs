namespace SinemaBiletSistemi.Business.Odeme
{
    /// <summary>Ödeme ekranından alınan kart bilgileri. Hiçbir yere kaydedilmez.</summary>
    public sealed class KartBilgisi
    {
        public string KartSahibi { get; init; } = "";
        public string KartNumarasi { get; init; } = "";
        /// <summary>"AA/YY" biçiminde son kullanma tarihi.</summary>
        public string SonKullanma { get; init; } = "";
        public string Cvv { get; init; } = "";
    }

    /// <summary>Bankadan dönen cevap: onaylandı ya da şu nedenle reddedildi.</summary>
    public sealed class OdemeSonucu
    {
        public bool Onaylandi { get; init; }
        public string IslemNo { get; init; } = "";
        public string MaskeliKart { get; init; } = "";
        public string KartMarkasi { get; init; } = "";
        public decimal Tutar { get; init; }
        public DateTime Zaman { get; init; } = DateTime.Now;

        /// <summary>Ret durumunda kısa neden (ör. "Yetersiz bakiye").</summary>
        public string? RetNedeni { get; init; }

        /// <summary>Ret durumunda müşteriye gösterilecek açıklama.</summary>
        public string? RetAciklamasi { get; init; }
    }

    /// <summary>
    /// Ödeme altyapısı soyutlaması. Projede simülasyon kullanılır (SimuleOdemeServisi);
    /// gerçek bir sanal POS eklenmek istenirse yalnızca yeni bir uygulama yazmak yeterlidir.
    /// </summary>
    public interface IOdemeServisi
    {
        /// <summary>Kart bilgilerinin biçimini kontrol eder (hata fırlatmaz).</summary>
        KontrolSonucu KartiKontrolEt(KartBilgisi kart);

        /// <summary>
        /// Tutarı tahsil etmeyi dener. Banka reddederse hata fırlatmaz, Onaylandi = false döner.
        /// </summary>
        OdemeSonucu OdemeAl(KartBilgisi kart, decimal tutar);

        /// <summary>Tahsil edilen tutarı iade eder (ör. koltuk o sırada başkasına satıldıysa).</summary>
        void IadeEt(OdemeSonucu odeme);
    }
}
