namespace SinemaBiletSistemi.Business.Kampanyalar
{
    /// <summary>Bir sepetin kampanya uygulanmış hesabı (ekranda gösterilir ve satışta kullanılır).</summary>
    public sealed class SepetHesabi
    {
        public decimal AraToplam { get; init; }

        /// <summary>Uygulanan kampanya; uygun kampanya yoksa null.</summary>
        public string? KampanyaAdi { get; init; }

        public string? KampanyaKosulu { get; init; }

        public decimal Indirim => AraToplam - Toplam;

        public decimal Toplam { get; init; }

        /// <summary>Koltuk Id → kampanya sonrası fiyat.</summary>
        public IReadOnlyDictionary<int, decimal> Fiyatlar { get; init; } = new Dictionary<int, decimal>();

        public bool KampanyaVar => KampanyaAdi != null && Indirim > 0;
    }
}
