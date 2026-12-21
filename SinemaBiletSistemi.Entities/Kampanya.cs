using System.ComponentModel.DataAnnotations.Schema;

namespace SinemaBiletSistemi.Entities
{
    /// <summary>
    /// Bilet satışında otomatik uygulanan indirim kampanyası.
    /// Hangi alanların kullanıldığı kampanya türüne bağlıdır:
    ///  • Gün indirimi   → Gun + IndirimYuzde
    ///  • Matine         → SaatOncesi + IndirimYuzde
    ///  • X al Y öde     → AlAdet + OdeAdet
    /// </summary>
    public class Kampanya : BaseEntity
    {
        public string Ad { get; set; } = string.Empty;

        public KampanyaTuru Tur { get; set; } = KampanyaTuru.GunIndirimi;

        /// <summary>Yüzde indirim (1–90). Gün ve matine kampanyalarında kullanılır.</summary>
        public int IndirimYuzde { get; set; } = 20;

        /// <summary>Gün indiriminin geçerli olduğu gün.</summary>
        public DayOfWeek? Gun { get; set; }

        /// <summary>Matine: bu saatten (0–23) önce başlayan seanslar indirimlidir.</summary>
        public int? SaatOncesi { get; set; }

        /// <summary>X al Y öde: kaç bilet alınınca...</summary>
        public int AlAdet { get; set; } = 4;

        /// <summary>X al Y öde: ...kaç biletin ücreti ödenir.</summary>
        public int OdeAdet { get; set; } = 3;

        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;

        /// <summary>Boşsa kampanya süresizdir.</summary>
        public DateTime? BitisTarihi { get; set; }

        public bool Aktif { get; set; } = true;

        public string? Aciklama { get; set; }

        [NotMapped]
        public string TurAdi => Tur.Metin();

        /// <summary>Ekranda gösterilen kısa kural, ör. "Her Salı %30 indirim".</summary>
        [NotMapped]
        public string KosulMetni => Tur switch
        {
            KampanyaTuru.GunIndirimi => $"Her {Gun?.Metin() ?? "?"} %{IndirimYuzde} indirim",
            KampanyaTuru.MatineIndirimi => $"{SaatOncesi:00}:00 öncesi seanslarda %{IndirimYuzde} indirim",
            _ => $"{AlAdet} bilet alana {OdeAdet} bilet ücreti"
        };

        [NotMapped]
        public string TarihAraligi => BitisTarihi.HasValue
            ? $"{BaslangicTarihi:dd.MM.yyyy} – {BitisTarihi:dd.MM.yyyy}"
            : $"{BaslangicTarihi:dd.MM.yyyy} – süresiz";

        [NotMapped]
        public string DurumMetni =>
            !Aktif ? "Pasif"
            : BaslangicTarihi.Date > DateTime.Today ? "Başlamadı"
            : BitisTarihi.HasValue && BitisTarihi.Value.Date < DateTime.Today ? "Süresi doldu"
            : "Geçerli";

        public override string ToString() => Ad;
    }
}
