using System.ComponentModel.DataAnnotations.Schema;

namespace SinemaBiletSistemi.Entities
{
    public class Musteri : BaseEntity
    {
        public string Ad { get; set; } = string.Empty;

        public string Soyad { get; set; } = string.Empty;

        public string Telefon { get; set; } = string.Empty;

        public string? Eposta { get; set; }

        public DateTime? DogumTarihi { get; set; }

        public ICollection<Bilet> Biletler { get; set; } = new HashSet<Bilet>();

        [NotMapped]
        public string AdSoyad => $"{Ad} {Soyad}";

        /// <summary>Doğum tarihi girilmişse bugünkü yaşı.</summary>
        [NotMapped]
        public int? Yas
        {
            get
            {
                if (DogumTarihi is null) return null;
                var bugun = DateTime.Today;
                int yas = bugun.Year - DogumTarihi.Value.Year;
                if (DogumTarihi.Value.Date > bugun.AddYears(-yas)) yas--;
                return yas;
            }
        }

        public override string ToString() => AdSoyad;
    }
}
