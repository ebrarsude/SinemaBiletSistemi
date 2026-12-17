namespace SinemaBiletSistemi.Entities
{
    /// <summary>
    /// Tüm varlık sınıflarının ortak atası (kalıtım).
    /// Her tabloda bulunan Id ve kayıt tarihi alanlarını tek yerde tanımlar.
    /// </summary>
    public abstract class BaseEntity
    {
        public int Id { get; set; }

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
