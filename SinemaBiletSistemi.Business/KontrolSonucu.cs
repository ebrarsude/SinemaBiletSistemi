namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Hata fırlatmadan yapılan kontrollerin sonucu. Beklenen durumlar (eksik bilgi, hatalı kart,
    /// reddedilen ödeme...) istisna (exception) ile değil bu nesneyle bildirilir; böylece program akışı kesilmez.
    /// </summary>
    public sealed class KontrolSonucu
    {
        public static readonly KontrolSonucu Tamam = new();

        public string? Mesaj { get; init; }

        /// <summary>Hatanın ilgili olduğu alan (ekranda o kutu işaretlenir).</summary>
        public string? Alan { get; init; }

        public bool Gecerli => Mesaj == null;

        public static KontrolSonucu Hata(string mesaj, string? alan = null) => new() { Mesaj = mesaj, Alan = alan };
    }
}
