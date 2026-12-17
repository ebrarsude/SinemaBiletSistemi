using System.ComponentModel.DataAnnotations.Schema;

namespace SinemaBiletSistemi.Entities
{
    /// <summary>
    /// Sisteme giriş yapabilen personel hesabı.
    /// Şifre veritabanında açık metin olarak DEĞİL, tuz (salt) eklenmiş PBKDF2 özeti olarak saklanır.
    /// </summary>
    public class Kullanici : BaseEntity
    {
        public string KullaniciAdi { get; set; } = string.Empty;

        public string AdSoyad { get; set; } = string.Empty;

        public KullaniciRolu Rol { get; set; } = KullaniciRolu.GiseGorevlisi;

        /// <summary>Şifrenin PBKDF2-SHA256 özeti (Base64).</summary>
        public string SifreOzeti { get; set; } = string.Empty;

        /// <summary>Her kullanıcıya özel rastgele tuz (Base64). Aynı şifreler farklı özet üretir.</summary>
        public string SifreTuzu { get; set; } = string.Empty;

        /// <summary>Pasif hesaplar giriş yapamaz (silmek yerine pasif yapılır).</summary>
        public bool Aktif { get; set; } = true;

        public DateTime? SonGirisTarihi { get; set; }

        /// <summary>Art arda yapılan hatalı şifre denemesi sayısı.</summary>
        public int HataliDenemeSayisi { get; set; }

        /// <summary>Çok fazla hatalı denemeden sonra hesabın kilitli kalacağı zaman.</summary>
        public DateTime? KilitBitisZamani { get; set; }

        [NotMapped]
        public string RolAdi => Rol.Metin();

        [NotMapped]
        public bool KilitliMi => KilitBitisZamani.HasValue && KilitBitisZamani.Value > DateTime.Now;

        public override string ToString() => $"{AdSoyad} ({KullaniciAdi})";
    }
}
