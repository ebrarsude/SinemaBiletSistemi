using System.ComponentModel.DataAnnotations.Schema;

namespace SinemaBiletSistemi.Entities
{
    public class Salon : BaseEntity
    {
        public string Ad { get; set; } = string.Empty;

        public SalonTipi Tip { get; set; }

        /// <summary>Koltuk sırası sayısı (A, B, C ...).</summary>
        public int SiraSayisi { get; set; }

        /// <summary>Her sıradaki koltuk sayısı.</summary>
        public int SiraBasinaKoltuk { get; set; }

        public ICollection<Koltuk> Koltuklar { get; set; } = new HashSet<Koltuk>();

        public ICollection<Seans> Seanslar { get; set; } = new HashSet<Seans>();

        [NotMapped]
        public int Kapasite => SiraSayisi * SiraBasinaKoltuk;

        [NotMapped]
        public string TipAdi => Tip.Metin();

        public override string ToString() => Ad;
    }
}
