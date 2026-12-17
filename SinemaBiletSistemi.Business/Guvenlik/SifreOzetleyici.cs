using System.Security.Cryptography;

namespace SinemaBiletSistemi.Business.Guvenlik
{
    /// <summary>
    /// Şifreleri güvenli biçimde saklamak için PBKDF2 (SHA-256) özetleme.
    /// Şifrenin kendisi hiçbir yerde saklanmaz; yalnızca tuz + özet saklanır.
    /// Girişte, girilen şifre aynı tuzla yeniden özetlenip karşılaştırılır.
    /// </summary>
    public static class SifreOzetleyici
    {
        private const int TuzUzunlugu = 16;      // 128 bit
        private const int OzetUzunlugu = 32;     // 256 bit
        private const int Tekrar = 100_000;      // deneme-yanılma saldırılarını yavaşlatır

        public static (string Ozet, string Tuz) Ozetle(string sifre)
        {
            byte[] tuz = RandomNumberGenerator.GetBytes(TuzUzunlugu);
            byte[] ozet = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Tekrar, HashAlgorithmName.SHA256, OzetUzunlugu);
            return (Convert.ToBase64String(ozet), Convert.ToBase64String(tuz));
        }

        public static bool Dogrula(string sifre, string kayitliOzet, string kayitliTuz)
        {
            try
            {
                byte[] tuz = Convert.FromBase64String(kayitliTuz);
                byte[] beklenen = Convert.FromBase64String(kayitliOzet);
                byte[] ozet = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Tekrar, HashAlgorithmName.SHA256, beklenen.Length);

                // Sabit süreli karşılaştırma: zamanlamaya bakarak şifre tahmin edilemez
                return CryptographicOperations.FixedTimeEquals(ozet, beklenen);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
