using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Guvenlik
{
    /// <summary>Uygulamadaki ekranlar. Yetki kontrolü bu değerler üzerinden yapılır.</summary>
    public enum Ekran
    {
        AnaSayfa,
        Filmler,
        Salonlar,
        Seanslar,
        Musteriler,
        BiletSatisi,
        Raporlar,
        Asistan,
        Kullanicilar,
        Kampanyalar
    }

    /// <summary>Giriş yapan kullanıcının oturum boyunca tutulan bilgileri.</summary>
    public sealed class OturumBilgisi
    {
        public int KullaniciId { get; init; }
        public string KullaniciAdi { get; init; } = "";
        public string AdSoyad { get; init; } = "";
        public KullaniciRolu Rol { get; init; }
        public DateTime GirisZamani { get; init; } = DateTime.Now;
        public DateTime? OncekiGiris { get; init; }

        public string RolAdi => Rol.Metin();
    }

    /// <summary>
    /// Açık olan oturum ve rol bazlı yetki kuralları.
    /// Hangi rolün hangi ekranı görebileceği tek bir yerde tanımlanır.
    /// </summary>
    public static class Oturum
    {
        private static readonly Dictionary<KullaniciRolu, HashSet<Ekran>> yetkiler = new()
        {
            // Yönetici her ekranı kullanır
            [KullaniciRolu.Yonetici] = new HashSet<Ekran>(Enum.GetValues<Ekran>()),

            // Gişe görevlisi yalnızca günlük satış işlerini yapar
            [KullaniciRolu.GiseGorevlisi] = new HashSet<Ekran>
            {
                Ekran.AnaSayfa, Ekran.BiletSatisi, Ekran.Musteriler, Ekran.Asistan
            }
        };

        public static OturumBilgisi? Aktif { get; private set; }

        public static bool AcikMi => Aktif != null;

        public static void Ac(OturumBilgisi bilgi) => Aktif = bilgi;

        public static void Kapat() => Aktif = null;

        public static bool Erisebilir(Ekran ekran) =>
            Aktif != null && yetkiler.TryGetValue(Aktif.Rol, out var izinli) && izinli.Contains(ekran);
    }
}
