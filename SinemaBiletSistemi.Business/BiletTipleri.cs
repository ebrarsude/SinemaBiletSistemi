using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Bilet türlerinin ortak soyut sınıfı (çok biçimlilik örneği).
    /// Her bilet türü kendi indirim oranını ve kendi satış kuralını tanımlar;
    /// satış kodu hangi türle çalıştığını bilmeden aynı metotları çağırır.
    /// </summary>
    public abstract class BiletTipi
    {
        public abstract BiletTuru Tur { get; }

        public abstract string Ad { get; }

        /// <summary>0 ile 1 arasında indirim oranı (0,30 = %30).</summary>
        public abstract decimal IndirimOrani { get; }

        /// <summary>Taban fiyattan bu bilet türünün fiyatını hesaplar.</summary>
        public virtual decimal FiyatHesapla(decimal tabanFiyat) =>
            Math.Round(tabanFiyat * (1 - IndirimOrani), 2, MidpointRounding.AwayFromZero);

        /// <summary>Bu bilet türünün bu film için satılabilir olup olmadığını kontrol eder.</summary>
        public virtual void Dogrula(Film film, Musteri? musteri) { }

        public override string ToString() =>
            IndirimOrani > 0 ? $"{Ad}  (%{IndirimOrani * 100:0} indirim)" : Ad;

        // ------------------------------------------------------------------

        private static readonly BiletTipi[] tumTipler =
        {
            new TamBilet(),
            new OgrenciBileti(),
            new CocukBileti(),
            new EngelliBileti()
        };

        public static IReadOnlyList<BiletTipi> Tumu => tumTipler;

        public static BiletTipi Getir(BiletTuru tur) => tumTipler.First(t => t.Tur == tur);
    }

    public sealed class TamBilet : BiletTipi
    {
        public override BiletTuru Tur => BiletTuru.Tam;
        public override string Ad => "Tam";
        public override decimal IndirimOrani => 0m;
    }

    public sealed class OgrenciBileti : BiletTipi
    {
        public override BiletTuru Tur => BiletTuru.Ogrenci;
        public override string Ad => "Öğrenci";
        public override decimal IndirimOrani => 0.30m;
    }

    public sealed class CocukBileti : BiletTipi
    {
        public override BiletTuru Tur => BiletTuru.Cocuk;
        public override string Ad => "Çocuk (12 yaş altı)";
        public override decimal IndirimOrani => 0.40m;

        public override void Dogrula(Film film, Musteri? musteri)
        {
            if ((int)film.YasSiniri >= 13)
                throw new DogrulamaHatasi(
                    $"\"{film.Ad}\" filmi {film.YasSiniriAdi} olduğu için çocuk bileti satılamaz.", "BiletTuru");

            if (musteri?.Yas is int yas && yas >= 12)
                throw new DogrulamaHatasi(
                    $"{musteri.AdSoyad} {yas} yaşında; çocuk bileti 12 yaş altı içindir.", "BiletTuru");
        }
    }

    public sealed class EngelliBileti : BiletTipi
    {
        public override BiletTuru Tur => BiletTuru.Engelli;
        public override string Ad => "Engelli";
        public override decimal IndirimOrani => 0.50m;
    }
}
