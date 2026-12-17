using SinemaBiletSistemi.Business.Ayarlar;

namespace SinemaBiletSistemi.Business.YapayZeka
{
    /// <summary>
    /// Ayarlara göre hangi öneri motorunun kullanılacağına karar verir.
    /// API anahtarı girilmişse Gemini, girilmemişse çevrimdışı motor kullanılır.
    /// </summary>
    public static class OneriServisiFabrikasi
    {
        public static IOneriServisi Olustur(YapayZekaAyarlari ayarlar)
        {
            bool gemini = ayarlar.AnahtarGirilmis
                          && ayarlar.Servis.Equals("Gemini", StringComparison.OrdinalIgnoreCase);

            return gemini
                ? new GeminiOneriServisi(ayarlar.ApiKey!, ayarlar.ModelAdi)
                : new KuralTabanliOneriServisi();
        }
    }
}
