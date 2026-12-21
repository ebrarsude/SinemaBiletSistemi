namespace SinemaBiletSistemi.Entities
{
    public class Bilet : BaseEntity
    {
        /// <summary>Bilet üzerinde yazan benzersiz kod, örneğin "SB2612171930-C7".</summary>
        public string BiletKodu { get; set; } = string.Empty;

        public int SeansId { get; set; }

        public Seans? Seans { get; set; }

        public int KoltukId { get; set; }

        public Koltuk? Koltuk { get; set; }

        /// <summary>Kayıtlı müşteri yoksa boş kalır (misafir satış).</summary>
        public int? MusteriId { get; set; }

        public Musteri? Musteri { get; set; }

        public BiletTuru Tur { get; set; }

        public decimal OdenenTutar { get; set; }

        /// <summary>Satışta uygulanan kampanyanın adı (yoksa boş).</summary>
        public string? KampanyaAdi { get; set; }

        public DateTime SatisTarihi { get; set; } = DateTime.Now;
    }
}
