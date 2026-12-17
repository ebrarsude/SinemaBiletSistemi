namespace SinemaBiletSistemi.Business.YapayZeka
{
    /// <summary>
    /// Film öneri asistanının ortak arayüzü.
    /// İki farklı uygulaması vardır: Gemini (bulut yapay zekâ) ve kural tabanlı (çevrimdışı) motor.
    /// Arayüz ekranı hangisiyle çalıştığını bilmeden aynı metodu çağırır.
    /// </summary>
    public interface IOneriServisi
    {
        /// <summary>Ekranda gösterilecek motor adı.</summary>
        string Ad { get; }

        /// <summary>İnternet üzerinden bir yapay zekâ modeli mi kullanıyor?</summary>
        bool CevrimiciMi { get; }

        Task<string> OneriAlAsync(string istek, CancellationToken iptal = default);
    }

    /// <summary>Yapay zekâ servisine ulaşılamadığında fırlatılır.</summary>
    public class OneriHatasi : Exception
    {
        public OneriHatasi(string mesaj, Exception? ic = null) : base(mesaj, ic) { }
    }
}
