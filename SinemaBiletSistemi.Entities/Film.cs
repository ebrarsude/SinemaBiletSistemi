using System.ComponentModel.DataAnnotations.Schema;

namespace SinemaBiletSistemi.Entities
{
    public class Film : BaseEntity
    {
        public string Ad { get; set; } = string.Empty;

        public FilmTuru Tur { get; set; }

        public int SureDakika { get; set; }

        public YasSiniri YasSiniri { get; set; }

        public string? Yonetmen { get; set; }

        public DateTime VizyonTarihi { get; set; } = DateTime.Today;

        /// <summary>0 ile 10 arasında izleyici puanı.</summary>
        public double Puan { get; set; }

        public string? Aciklama { get; set; }

        public bool VizyondaMi { get; set; } = true;

        public ICollection<Seans> Seanslar { get; set; } = new HashSet<Seans>();

        // ---- Ekranda gösterim için hesaplanan alanlar (veritabanına yazılmaz) ----

        [NotMapped]
        public string TurAdi => Tur.Metin();

        [NotMapped]
        public string YasSiniriAdi => YasSiniri.Metin();

        [NotMapped]
        public string SureMetni => $"{SureDakika / 60} sa {SureDakika % 60:00} dk";

        public override string ToString() => Ad;
    }
}
