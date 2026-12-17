using System.ComponentModel.DataAnnotations.Schema;

namespace SinemaBiletSistemi.Entities
{
    public class Koltuk : BaseEntity
    {
        public int SalonId { get; set; }

        public Salon? Salon { get; set; }

        /// <summary>Sıra harfi: A, B, C ...</summary>
        public string SiraHarfi { get; set; } = "A";

        public int Numara { get; set; }

        public KoltukTipi Tip { get; set; }

        /// <summary>Koltuğun ekranda görünen kodu, örneğin "C7".</summary>
        [NotMapped]
        public string Kod => $"{SiraHarfi}{Numara}";

        public override string ToString() => Kod;
    }
}
