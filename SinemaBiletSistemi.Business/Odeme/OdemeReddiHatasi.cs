namespace SinemaBiletSistemi.Business.Odeme
{
    /// <summary>
    /// Kart bilgileri doğru yazıldığı hâlde bankanın ödemeyi onaylamadığı durum (ör. yetersiz bakiye).
    /// DogrulamaHatasi'ndan türediği için mevcut hata yakalama kodu da çalışmaya devam eder;
    /// ödeme ekranı bu türü ayrıca yakalayıp müşteriye başka seçenekler sunar.
    /// </summary>
    public class OdemeReddiHatasi : DogrulamaHatasi
    {
        /// <summary>Kısa ret nedeni (ör. "Yetersiz bakiye").</summary>
        public string Neden { get; }

        public OdemeReddiHatasi(string neden, string mesaj)
            : base(mesaj, nameof(KartBilgisi.KartNumarasi))
        {
            Neden = neden;
        }
    }
}
