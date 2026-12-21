using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business
{
    // Bu dosyadaki sınıflar ekranlarda (tablolarda) gösterilecek hazır veri satırlarıdır.
    // Veritabanı tablolarına değil, ekrana özel olarak birleştirilmiş bilgilere karşılık gelirler.

    public class SalonSatiri
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public SalonTipi Tip { get; set; }
        public string TipAdi => Tip.Metin();
        public int SiraSayisi { get; set; }
        public int SiraBasinaKoltuk { get; set; }
        public int Kapasite { get; set; }
        public int VipKoltuk { get; set; }
        public int EngelliKoltuk { get; set; }
        public int GelecekSeansSayisi { get; set; }
    }

    public class SeansSatiri
    {
        public int Id { get; set; }
        public int FilmId { get; set; }
        public string FilmAdi { get; set; } = "";
        public string FilmTuruAdi { get; set; } = "";
        public string YasSiniriAdi { get; set; } = "";
        public int SureDakika { get; set; }
        public int SalonId { get; set; }
        public string SalonAdi { get; set; } = "";
        public string SalonTipiAdi { get; set; } = "";
        public SalonTipi SalonTipi { get; set; }
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public decimal Fiyat { get; set; }
        public int Kapasite { get; set; }
        public int Satilan { get; set; }

        public DateTime Tarih => Baslangic.Date;
        public string Saat => $"{Baslangic:HH:mm} – {Bitis:HH:mm}";
        public int Bos => Kapasite - Satilan;
        public int DolulukYuzde => Kapasite == 0 ? 0 : (int)Math.Round(100.0 * Satilan / Kapasite);
        public string DolulukMetni => $"{Satilan} / {Kapasite}";
        public bool GectiMi => Baslangic < DateTime.Now;
        public bool SatisAcik => DateTime.Now <= Baslangic.AddMinutes(Servisler.BiletServisi.SatisKapanisDakika);
        public string Ozet => $"{FilmAdi}  •  {SalonAdi}  •  {Baslangic:dd MMMM dddd HH:mm}";
    }

    public class KoltukDurum
    {
        public int KoltukId { get; set; }
        public string SiraHarfi { get; set; } = "";
        public int Numara { get; set; }
        public KoltukTipi Tip { get; set; }
        public bool Dolu { get; set; }
        public int? BiletId { get; set; }
        public string? BiletKodu { get; set; }
        public string? MusteriAdi { get; set; }
        public string? BiletTuruAdi { get; set; }
        public decimal? OdenenTutar { get; set; }
        public string Kod => $"{SiraHarfi}{Numara}";
    }

    public class MusteriSatiri
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public string Soyad { get; set; } = "";
        public string AdSoyad => $"{Ad} {Soyad}";
        public string Telefon { get; set; } = "";
        public string? Eposta { get; set; }
        public DateTime? DogumTarihi { get; set; }
        public int? Yas { get; set; }
        public int BiletSayisi { get; set; }
        public decimal ToplamHarcama { get; set; }
        public DateTime? SonBiletTarihi { get; set; }
        public DateTime KayitTarihi { get; set; }
        public string Gorunum => $"{AdSoyad}  ({Telefon})";
    }

    public class BiletSatiri
    {
        public int Id { get; set; }
        public string BiletKodu { get; set; } = "";
        public string FilmAdi { get; set; } = "";
        public string SalonAdi { get; set; } = "";
        public DateTime SeansZamani { get; set; }
        public string KoltukKodu { get; set; } = "";
        public string TurAdi { get; set; } = "";
        public decimal OdenenTutar { get; set; }
        public DateTime SatisTarihi { get; set; }
        public string MusteriAdi { get; set; } = "";
    }

    public class SatisSonucu
    {
        public string FilmAdi { get; set; } = "";
        public string SalonAdi { get; set; } = "";
        public DateTime SeansZamani { get; set; }
        public string MusteriAdi { get; set; } = "";
        public string BiletTuruAdi { get; set; } = "";
        /// <summary>Uygulanan kampanya (yoksa null) ve sağladığı indirim.</summary>
        public string? KampanyaAdi { get; set; }
        public decimal Indirim { get; set; }
        public List<BiletSatiri> Biletler { get; set; } = new();
        public decimal Toplam => Biletler.Sum(b => b.OdenenTutar);
    }

    // ---------------------- Rapor modelleri ----------------------

    public class OzetBilgi
    {
        public int BugunkuSeans { get; set; }
        public int BugunSatilanBilet { get; set; }
        public decimal BugunkuCiro { get; set; }
        public int VizyondakiFilm { get; set; }
        public int MusteriSayisi { get; set; }
        public int BugunkuDolulukYuzde { get; set; }
        public decimal Son7GunCiro { get; set; }
    }

    public class GunlukSatis
    {
        public DateTime Tarih { get; set; }
        public string Gun => Tarih.ToString("dd MMM ddd");
        public int BiletSayisi { get; set; }
        public decimal Ciro { get; set; }
    }

    public class FilmGeliri
    {
        public string FilmAdi { get; set; } = "";
        public string TurAdi { get; set; } = "";
        public int SeansSayisi { get; set; }
        public int BiletSayisi { get; set; }
        public decimal Ciro { get; set; }
        public int OrtalamaDolulukYuzde { get; set; }
    }

    public class SalonDolulugu
    {
        public string SalonAdi { get; set; } = "";
        public string TipAdi { get; set; } = "";
        public int SeansSayisi { get; set; }
        public int ToplamKapasite { get; set; }
        public int SatilanBilet { get; set; }
        public decimal Ciro { get; set; }
        public int DolulukYuzde => ToplamKapasite == 0 ? 0 : (int)Math.Round(100.0 * SatilanBilet / ToplamKapasite);
    }

    public class BiletTuruDagilimi
    {
        public string TurAdi { get; set; } = "";
        public int BiletSayisi { get; set; }
        public decimal Ciro { get; set; }
    }

    public class KullaniciSatiri
    {
        public int Id { get; set; }
        public string KullaniciAdi { get; set; } = "";
        public string AdSoyad { get; set; } = "";
        public KullaniciRolu Rol { get; set; }
        public bool Aktif { get; set; }
        public bool Kilitli { get; set; }
        public DateTime? SonGirisTarihi { get; set; }
        public DateTime KayitTarihi { get; set; }

        /// <summary>Bu satır şu an giriş yapmış kullanıcıya mı ait?</summary>
        public bool BenMiyim { get; set; }

        public string RolAdi => Rol.Metin();
        public string Durum => !Aktif ? "Pasif" : Kilitli ? "Kilitli" : "Aktif";
        public string Gosterim => BenMiyim ? $"{AdSoyad}  (siz)" : AdSoyad;
    }

    /// <summary>Afiş kartlarında gösterilen vizyondaki film bilgisi.</summary>
    public class VizyonFilmi
    {
        public int FilmId { get; set; }
        public string Ad { get; set; } = "";
        public FilmTuru Tur { get; set; }
        public YasSiniri YasSiniri { get; set; }
        public int SureDakika { get; set; }
        public double Puan { get; set; }
        public int BugunkuSeans { get; set; }
        public DateTime? SiradakiSeans { get; set; }
        public byte[]? Afis { get; set; }
        public string? Yonetmen { get; set; }
        public string? Oyuncular { get; set; }
        public string? Aciklama { get; set; }

        public string TurAdi => Tur.Metin();
        public string YasMetni => YasSiniri == YasSiniri.GenelIzleyici ? "G" : $"{(int)YasSiniri}+";
        public string SureMetni => $"{SureDakika / 60} sa {SureDakika % 60:00} dk";
        public string SeansMetni => SiradakiSeans.HasValue
            ? $"Sıradaki: {SiradakiSeans.Value:HH:mm}  ·  bugün {BugunkuSeans} seans"
            : BugunkuSeans > 0 ? "Bugünkü seanslar bitti" : "Bugün seans yok";
    }
}
