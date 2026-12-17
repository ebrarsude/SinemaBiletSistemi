namespace SinemaBiletSistemi.Entities
{
    public enum FilmTuru
    {
        Aksiyon,
        Animasyon,
        BilimKurgu,
        Dram,
        Fantastik,
        Gerilim,
        Komedi,
        Korku,
        Macera,
        Romantik,
        Belgesel
    }

    /// <summary>Değerler, filmi izleyebilecek en küçük yaşı gösterir.</summary>
    public enum YasSiniri
    {
        GenelIzleyici = 0,
        Yas7 = 7,
        Yas13 = 13,
        Yas15 = 15,
        Yas18 = 18
    }

    public enum SalonTipi
    {
        Standart,
        VIP,
        IMAX,
        UcBoyutlu
    }

    public enum KoltukTipi
    {
        Normal,
        VIP,
        Engelli
    }

    public enum BiletTuru
    {
        Tam,
        Ogrenci,
        Cocuk,
        Engelli
    }

    /// <summary>
    /// Sisteme giriş yapan kullanıcının yetki seviyesi.
    /// Yönetici her ekranı kullanır; gişe görevlisi yalnızca satış ile ilgili ekranları görür.
    /// </summary>
    public enum KullaniciRolu
    {
        Yonetici = 1,
        GiseGorevlisi = 2
    }

    /// <summary>
    /// Enum değerlerinin ekranda görünecek Türkçe karşılıkları.
    /// </summary>
    public static class EnumMetinleri
    {
        public static string Metin(this FilmTuru tur) => tur switch
        {
            FilmTuru.BilimKurgu => "Bilim Kurgu",
            _ => tur.ToString()
        };

        public static string Metin(this YasSiniri yas) => yas switch
        {
            YasSiniri.GenelIzleyici => "Genel İzleyici",
            _ => $"{(int)yas}+"
        };

        public static string Metin(this SalonTipi tip) => tip switch
        {
            SalonTipi.UcBoyutlu => "3D",
            _ => tip.ToString()
        };

        public static string Metin(this KoltukTipi tip) => tip switch
        {
            KoltukTipi.VIP => "VIP",
            KoltukTipi.Engelli => "Engelli",
            _ => "Normal"
        };

        public static string Metin(this BiletTuru tur) => tur switch
        {
            BiletTuru.Ogrenci => "Öğrenci",
            BiletTuru.Cocuk => "Çocuk",
            BiletTuru.Engelli => "Engelli",
            _ => "Tam"
        };

        public static string Metin(this KullaniciRolu rol) => rol switch
        {
            KullaniciRolu.Yonetici => "Yönetici",
            _ => "Gişe Görevlisi"
        };
    }
}
