using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.DataAccess;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Veritabanı ilk kez oluşturulduğunda uygulamanın boş görünmemesi için
    /// örnek filmler, salonlar, seanslar, müşteriler ve satılmış biletler ekler.
    /// Rastgele sayı üreteci sabit bir tohumla başlatıldığı için her seferinde aynı veriler oluşur.
    /// </summary>
    internal static class OrnekVeriOlusturucu
    {
        public static void Olustur(SinemaDbContext db)
        {
            if (db.Filmler.Any())
                return;

            var rastgele = new Random(2026);
            var bugun = DateTime.Today;

            // ------------------------------ Filmler ------------------------------
            var filmler = new List<Film>
            {
                F("Yıldızlararası", FilmTuru.BilimKurgu, 169, YasSiniri.Yas13, "Christopher Nolan", 8.7,
                  "Bir grup kaşif, insanlığa yeni bir yuva bulmak için bir solucan deliğinden geçerek uzak galaksilere yolculuk eder."),
                F("Başlangıç", FilmTuru.BilimKurgu, 148, YasSiniri.Yas13, "Christopher Nolan", 8.8,
                  "Rüyalara girerek fikir çalan bir hırsıza, bu kez bir fikri birinin zihnine yerleştirme görevi verilir."),
                F("Kara Şövalye", FilmTuru.Aksiyon, 152, YasSiniri.Yas15, "Christopher Nolan", 9.0,
                  "Batman, Gotham'ı kaosa sürüklemeye kararlı Joker ile en zorlu sınavını verir."),
                F("Dune: Çöl Gezegeni Bölüm İki", FilmTuru.BilimKurgu, 166, YasSiniri.Yas13, "Denis Villeneuve", 8.5,
                  "Paul Atreides, ailesini yok edenlerden intikam almak için çöl halkı Fremenlerle birleşir."),
                F("Ters Yüz 2", FilmTuru.Animasyon, 96, YasSiniri.GenelIzleyici, "Kelsey Mann", 7.6,
                  "Ergenliğe adım atan Riley'nin zihnine yeni duygular gelir ve merkezdeki düzen alt üst olur."),
                F("Coco", FilmTuru.Animasyon, 105, YasSiniri.GenelIzleyici, "Lee Unkrich", 8.4,
                  "Müzisyen olmayı hayal eden küçük Miguel, kendini atalarının renkli dünyasında bulur."),
                F("Kış Uykusu", FilmTuru.Dram, 196, YasSiniri.Yas13, "Nuri Bilge Ceylan", 8.0,
                  "Kapadokya'da otel işleten emekli bir oyuncunun kış boyunca çevresiyle yaşadığı çatışmalar."),
                F("Aile Arasında", FilmTuru.Komedi, 109, YasSiniri.Yas7, "Ömer Faruk Sorak", 6.9,
                  "Sahte bir düğün için bir araya gelen iki ailenin başına gelen komik olaylar."),
                F("Gladyatör II", FilmTuru.Aksiyon, 148, YasSiniri.Yas18, "Ridley Scott", 6.6,
                  "Roma'nın gölgesinde büyüyen Lucius, arenada hem hayatı hem de geleceği için savaşır."),
                F("Kayıp Ada", FilmTuru.Macera, 118, YasSiniri.Yas7, "Deniz Aksoy", 7.1,
                  "Dedesinin eski haritasını bulan iki kardeş, Ege'de efsanevi bir adayı aramaya çıkar."),
                F("Gece Yarısı Sessizliği", FilmTuru.Korku, 104, YasSiniri.Yas18, "Mert Kaya", 6.8,
                  "Issız bir dağ evinde mahsur kalan arkadaş grubu, geceyarısı gelen tuhaf seslerin peşine düşer."),
                F("İstanbul'da Bir Bahar", FilmTuru.Romantik, 112, YasSiniri.Yas13, "Elif Şahin", 7.0,
                  "Boğaz kıyısında tesadüfen tanışan iki yabancının şehrin sokaklarında geçen bir haftası."),
            };
            // Son film henüz vizyona girmedi: "yakında" örneği
            filmler[^1].VizyonTarihi = bugun.AddDays(10);
            filmler[^1].VizyondaMi = true;
            // Bir film vizyondan kalktı: pasif kayıt örneği
            filmler[6].VizyondaMi = false;

            db.Filmler.AddRange(filmler);

            // ------------------------------ Salonlar ------------------------------
            var salonlar = new List<Salon>
            {
                new() { Ad = "Salon 1", Tip = SalonTipi.Standart, SiraSayisi = 8, SiraBasinaKoltuk = 12 },
                new() { Ad = "Salon 2 – VIP", Tip = SalonTipi.VIP, SiraSayisi = 5, SiraBasinaKoltuk = 8 },
                new() { Ad = "Salon 3 – IMAX", Tip = SalonTipi.IMAX, SiraSayisi = 10, SiraBasinaKoltuk = 14 },
                new() { Ad = "Salon 4 – 3D", Tip = SalonTipi.UcBoyutlu, SiraSayisi = 7, SiraBasinaKoltuk = 10 },
            };
            foreach (var salon in salonlar)
            {
                foreach (var koltuk in KoltukPlaniUretici.Uret(salon))
                {
                    koltuk.Salon = null;
                    salon.Koltuklar.Add(koltuk);
                }
            }
            db.Salonlar.AddRange(salonlar);

            // ------------------------------ Müşteriler ------------------------------
            var musteriler = new List<Musteri>
            {
                M("Ayşe", "YILMAZ", "0532 111 22 33", "ayse.yilmaz@mail.com", 1998),
                M("Mehmet", "KAYA", "0533 222 33 44", "mehmet.kaya@mail.com", 1985),
                M("Zeynep", "DEMİR", "0534 333 44 55", "zeynep.demir@mail.com", 2003),
                M("Ali", "ÇELİK", "0535 444 55 66", null, 1979),
                M("Elif", "ŞAHİN", "0536 555 66 77", "elif.sahin@mail.com", 2001),
                M("Burak", "AYDIN", "0537 666 77 88", "burak.aydin@mail.com", 1994),
                M("Selin", "ÖZTÜRK", "0538 777 88 99", null, 2005),
                M("Emre", "ARSLAN", "0541 888 99 00", "emre.arslan@mail.com", 1990),
                M("Deniz", "KOÇ", "0542 999 00 11", "deniz.koc@mail.com", 2000),
                M("Can", "YILDIZ", "0543 123 45 67", null, 1988),
                M("Ece", "POLAT", "0544 234 56 78", "ece.polat@mail.com", 2004),
                M("Mert", "ERDOĞAN", "0545 345 67 89", "mert.erdogan@mail.com", 1996),
                M("Defne", "KURT", "0546 456 78 90", null, 2016),
                M("Kerem", "ÖZDEMİR", "0547 567 89 01", "kerem.ozdemir@mail.com", 1983),
                M("İrem", "AKSOY", "0548 678 90 12", "irem.aksoy@mail.com", 1999),
            };
            db.Musteriler.AddRange(musteriler);
            db.SaveChanges();

            // ------------------------------ Seanslar ------------------------------
            // Son 6 gün + bugün + önümüzdeki 6 gün; her salonda günde 4 seans
            var saatler = new[] { new TimeSpan(10, 30, 0), new TimeSpan(14, 0, 0), new TimeSpan(17, 30, 0), new TimeSpan(21, 0, 0) };
            var vizyondakiler = filmler.Where(f => f.VizyondaMi).ToList();
            var seanslar = new List<Seans>();

            for (int gun = -6; gun <= 6; gun++)
            {
                var tarih = bugun.AddDays(gun);
                for (int s = 0; s < salonlar.Count; s++)
                {
                    for (int i = 0; i < saatler.Length; i++)
                    {
                        // Film sırasını gün, salon ve saate göre döndür; vizyon tarihi gelmemiş filmi atla
                        Film film;
                        int deneme = 0;
                        do
                        {
                            film = vizyondakiler[(gun + 6 + s * 3 + i + deneme) % vizyondakiler.Count];
                            deneme++;
                        } while (film.VizyonTarihi.Date > tarih && deneme < vizyondakiler.Count);

                        decimal fiyat = SeansServisi.OnerilenFiyat(salonlar[s].Tip);
                        if (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) fiyat += 20;

                        seanslar.Add(new Seans
                        {
                            FilmId = film.Id,
                            SalonId = salonlar[s].Id,
                            BaslangicZamani = tarih.Add(saatler[i]),
                            Fiyat = fiyat
                        });
                    }
                }
            }
            db.Seanslar.AddRange(seanslar);
            db.SaveChanges();

            // ------------------------------ Biletler ------------------------------
            var koltuklarSalonBazinda = salonlar.ToDictionary(s => s.Id, s => s.Koltuklar.ToList());
            var filmSozlugu = filmler.ToDictionary(f => f.Id);
            var salonSozlugu = salonlar.ToDictionary(s => s.Id);
            var simdi = DateTime.Now;
            var biletler = new List<Bilet>();

            foreach (var seans in seanslar)
            {
                double gunFarki = (seans.BaslangicZamani - simdi).TotalDays;
                if (gunFarki > 3) continue; // Uzak gelecekteki seanslara henüz satış yok

                double doluluk = seans.BaslangicZamani < simdi
                    ? 0.30 + rastgele.NextDouble() * 0.55   // geçmiş seanslar: %30 – %85
                    : 0.05 + rastgele.NextDouble() * 0.35;  // yaklaşan seanslar: %5 – %40
                if (seans.BaslangicZamani.Hour >= 21) doluluk = Math.Min(0.95, doluluk + 0.15); // akşam seansları daha dolu

                var film = filmSozlugu[seans.FilmId];
                var salon = salonSozlugu[seans.SalonId];
                var salonKoltuklari = koltuklarSalonBazinda[seans.SalonId];
                int satilacak = (int)(salonKoltuklari.Count * doluluk);

                foreach (var koltuk in salonKoltuklari.OrderBy(_ => rastgele.Next()).Take(satilacak))
                {
                    var tur = TurSec(rastgele, film, koltuk);

                    var satisZamani = seans.BaslangicZamani.AddHours(-rastgele.Next(1, 72)).AddMinutes(-rastgele.Next(0, 60));
                    if (satisZamani > simdi) satisZamani = simdi.AddMinutes(-rastgele.Next(5, 600));

                    Musteri? musteri = rastgele.NextDouble() < 0.35 ? musteriler[rastgele.Next(musteriler.Count)] : null;
                    if (tur == BiletTuru.Cocuk && musteri?.Yas >= 12) musteri = null;

                    biletler.Add(new Bilet
                    {
                        BiletKodu = $"SB{satisZamani:yyMMddHHmmss}-{koltuk.Kod}",
                        SeansId = seans.Id,
                        KoltukId = koltuk.Id,
                        MusteriId = musteri?.Id,
                        Tur = tur,
                        OdenenTutar = BiletServisi.KoltukFiyati(seans.Fiyat, salon.Tip, koltuk.Tip, tur),
                        SatisTarihi = satisZamani
                    });
                }
            }

            db.Biletler.AddRange(biletler);
            db.SaveChanges();
        }

        private static BiletTuru TurSec(Random r, Film film, Koltuk koltuk)
        {
            if (koltuk.Tip == KoltukTipi.Engelli && r.NextDouble() < 0.6)
                return BiletTuru.Engelli;

            double x = r.NextDouble();
            if (x < 0.30) return BiletTuru.Ogrenci;
            if (x < 0.40 && (int)film.YasSiniri < 13) return BiletTuru.Cocuk;
            return BiletTuru.Tam;
        }

        private static Film F(string ad, FilmTuru tur, int sure, YasSiniri yas, string yonetmen, double puan, string aciklama) =>
            new()
            {
                Ad = ad,
                Tur = tur,
                SureDakika = sure,
                YasSiniri = yas,
                Yonetmen = yonetmen,
                Puan = puan,
                Aciklama = aciklama,
                VizyonTarihi = DateTime.Today.AddDays(-20),
                VizyondaMi = true
            };

        private static Musteri M(string ad, string soyad, string telefon, string? eposta, int dogumYili) =>
            new()
            {
                Ad = ad,
                Soyad = soyad,
                Telefon = telefon,
                Eposta = eposta,
                DogumTarihi = new DateTime(dogumYili, 1 + dogumYili % 12, 1 + dogumYili % 27),
                OlusturmaTarihi = DateTime.Today.AddDays(-(dogumYili % 60))
            };
    }
}
