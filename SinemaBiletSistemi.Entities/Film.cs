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

        /// <summary>Başrol oyuncuları, virgülle ayrılmış (ör. "Matthew McConaughey, Anne Hathaway").</summary>
        public string? Oyuncular { get; set; }

        public DateTime VizyonTarihi { get; set; } = DateTime.Today;

        /// <summary>0 ile 10 arasında izleyici puanı.</summary>
        public double Puan { get; set; }

        public string? Aciklama { get; set; }

        public bool VizyondaMi { get; set; } = true;

        /// <summary>Afiş resmi (JPEG/PNG baytları). Boşsa türüne göre renkli bir afiş çizilir.</summary>
        public byte[]? Afis { get; set; }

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
