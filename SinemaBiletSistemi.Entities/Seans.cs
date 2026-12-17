namespace SinemaBiletSistemi.Entities
{
    public class Seans : BaseEntity
    {
        public int FilmId { get; set; }

        public Film? Film { get; set; }

        public int SalonId { get; set; }

        public Salon? Salon { get; set; }

        public DateTime BaslangicZamani { get; set; }

        /// <summary>Bu seansın tam bilet fiyatı (TL).</summary>
        public decimal Fiyat { get; set; }

        public ICollection<Bilet> Biletler { get; set; } = new HashSet<Bilet>();
    }
}
