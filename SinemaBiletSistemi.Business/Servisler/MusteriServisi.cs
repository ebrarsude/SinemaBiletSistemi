using System.Globalization;
using System.Text.RegularExpressions;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Müşteri işlemleri ve müşteri bilgisi doğrulama kuralları.
    /// </summary>
    public class MusteriServisi
    {
        private static readonly CultureInfo Turkce = new("tr-TR");
        private static readonly Regex EpostaDeseni = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.Compiled);
        private static readonly Regex IsimDeseni = new(@"^[\p{L}\s'\-\.]+$", RegexOptions.Compiled);

        public List<MusteriSatiri> Listele()
        {
            using var uow = new UnitOfWork();
            var musteriler = uow.Musteriler.Listele();

            var biletler = uow.Db.Biletler
                .Where(b => b.MusteriId != null)
                .Select(b => new { b.MusteriId, b.OdenenTutar, b.SatisTarihi })
                .ToList();

            var istatistik = biletler
                .GroupBy(b => b.MusteriId!.Value)
                .ToDictionary(g => g.Key, g => new
                {
                    Sayi = g.Count(),
                    Toplam = g.Sum(x => x.OdenenTutar),
                    Son = g.Max(x => x.SatisTarihi)
                });

            return musteriler
                .OrderBy(m => m.Ad, StringComparer.Create(Turkce, true))
                .ThenBy(m => m.Soyad, StringComparer.Create(Turkce, true))
                .Select(m =>
                {
                    istatistik.TryGetValue(m.Id, out var ist);
                    return new MusteriSatiri
                    {
                        Id = m.Id,
                        Ad = m.Ad,
                        Soyad = m.Soyad,
                        Telefon = m.Telefon,
                        Eposta = m.Eposta,
                        DogumTarihi = m.DogumTarihi,
                        Yas = m.Yas,
                        BiletSayisi = ist?.Sayi ?? 0,
                        ToplamHarcama = ist?.Toplam ?? 0,
                        SonBiletTarihi = ist?.Son,
                        KayitTarihi = m.OlusturmaTarihi
                    };
                })
                .ToList();
        }

        public Musteri? Getir(int id)
        {
            using var uow = new UnitOfWork();
            return uow.Musteriler.GetirId(id);
        }

        /// <summary>Kaydeder ve kaydedilen müşterinin Id'sini döndürür.</summary>
        public int Kaydet(Musteri musteri)
        {
            musteri.Ad = BasHarfleriBuyut(musteri.Ad);
            musteri.Soyad = (musteri.Soyad ?? "").Trim().ToUpper(Turkce);
            musteri.Eposta = string.IsNullOrWhiteSpace(musteri.Eposta) ? null : musteri.Eposta.Trim().ToLowerInvariant();
            musteri.Telefon = TelefonuDuzenle(musteri.Telefon);

            Dogrula(musteri);

            using var uow = new UnitOfWork();

            if (uow.Musteriler.VarMi(m => m.Telefon == musteri.Telefon && m.Id != musteri.Id))
                throw new DogrulamaHatasi($"{musteri.Telefon} numarası başka bir müşteriye kayıtlı.", nameof(Musteri.Telefon));

            if (musteri.Id == 0)
                uow.Musteriler.Ekle(musteri);
            else
                uow.Musteriler.Guncelle(musteri);

            uow.Kaydet();
            return musteri.Id;
        }

        public void Sil(int id)
        {
            using var uow = new UnitOfWork();
            var musteri = uow.Musteriler.GetirId(id)
                ?? throw new DogrulamaHatasi("Müşteri bulunamadı; silinmiş olabilir.");

            // Müşteri silinince biletleri silinmez, "Misafir" satışa dönüşür (SetNull ilişkisi)
            uow.Musteriler.Sil(musteri);
            uow.Kaydet();
        }

        /// <summary>
        /// Telefonu "0532 123 45 67" biçimine getirir. Geçersizse olduğu gibi bırakır (doğrulama yakalar).
        /// </summary>
        public static string TelefonuDuzenle(string? telefon)
        {
            string rakamlar = new string((telefon ?? "").Where(char.IsDigit).ToArray());

            if (rakamlar.Length == 12 && rakamlar.StartsWith("90")) rakamlar = rakamlar[2..];
            if (rakamlar.Length == 10 && rakamlar.StartsWith("5")) rakamlar = "0" + rakamlar;

            if (rakamlar.Length == 11 && rakamlar.StartsWith("05"))
                return $"{rakamlar[..4]} {rakamlar[4..7]} {rakamlar[7..9]} {rakamlar[9..]}";

            return (telefon ?? "").Trim();
        }

        private static string BasHarfleriBuyut(string? metin)
        {
            var kelimeler = (metin ?? "").Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(k => k.Length == 1
                    ? k.ToUpper(Turkce)
                    : char.ToUpper(k[0], Turkce) + k[1..].ToLower(Turkce));
            return string.Join(" ", kelimeler);
        }

        /// <summary>Müşteri bilgilerindeki ilk hatayı döndürür; sorun yoksa Tamam (hata fırlatmaz).</summary>
        public static KontrolSonucu Kontrol(Musteri m)
        {
            if (string.IsNullOrWhiteSpace(m.Ad))
                return KontrolSonucu.Hata("Müşterinin adı boş bırakılamaz.", nameof(Musteri.Ad));
            if (!IsimDeseni.IsMatch(m.Ad) || m.Ad.Length > 50)
                return KontrolSonucu.Hata("Ad yalnızca harflerden oluşmalı ve en fazla 50 karakter olmalıdır.", nameof(Musteri.Ad));
            if (string.IsNullOrWhiteSpace(m.Soyad))
                return KontrolSonucu.Hata("Müşterinin soyadı boş bırakılamaz.", nameof(Musteri.Soyad));
            if (!IsimDeseni.IsMatch(m.Soyad) || m.Soyad.Length > 50)
                return KontrolSonucu.Hata("Soyad yalnızca harflerden oluşmalı ve en fazla 50 karakter olmalıdır.", nameof(Musteri.Soyad));
            if (!Regex.IsMatch(m.Telefon, @"^05\d{2} \d{3} \d{2} \d{2}$"))
                return KontrolSonucu.Hata("Telefon numarası 05XX XXX XX XX biçiminde, 11 haneli bir cep telefonu olmalıdır.", nameof(Musteri.Telefon));
            if (m.Eposta != null && (!EpostaDeseni.IsMatch(m.Eposta) || m.Eposta.Length > 100))
                return KontrolSonucu.Hata("Geçerli bir e-posta adresi girin (örnek: ad.soyad@mail.com).", nameof(Musteri.Eposta));
            if (m.DogumTarihi.HasValue)
            {
                if (m.DogumTarihi.Value.Date > DateTime.Today)
                    return KontrolSonucu.Hata("Doğum tarihi bugünden sonra olamaz.", nameof(Musteri.DogumTarihi));
                if (m.DogumTarihi.Value.Year < DateTime.Today.Year - 110)
                    return KontrolSonucu.Hata("Doğum tarihi geçerli değil.", nameof(Musteri.DogumTarihi));
            }
            return KontrolSonucu.Tamam;
        }

        private static void Dogrula(Musteri m)
        {
            var kontrol = Kontrol(m);
            if (!kontrol.Gecerli)
                throw new DogrulamaHatasi(kontrol.Mesaj!, kontrol.Alan);
        }
    }
}
