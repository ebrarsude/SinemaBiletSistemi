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

    public sealed class OdemeSonucu
    {
        public string IslemNo { get; init; } = "";
        public string MaskeliKart { get; init; } = "";
        public string KartMarkasi { get; init; } = "";
        public decimal Tutar { get; init; }
        public DateTime Zaman { get; init; } = DateTime.Now;
    }

    /// <summary>
    /// Ödeme altyapısı soyutlaması. Projede simülasyon kullanılır (SimuleOdemeServisi);
    /// gerçek bir sanal POS eklenmek istenirse yalnızca yeni bir uygulama yazmak yeterlidir.
    /// </summary>
    public interface IOdemeServisi
    {
        /// <summary>Kartı doğrular ve tutarı tahsil eder. Başarısızsa DogrulamaHatasi fırlatır.</summary>
        OdemeSonucu OdemeAl(KartBilgisi kart, decimal tutar);

        /// <summary>Tahsil edilen tutarı iade eder (ör. koltuk o sırada başkasına satıldıysa).</summary>
        void IadeEt(OdemeSonucu odeme);
    }
}
