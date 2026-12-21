using System.Globalization;
using System.Text;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.YapayZeka
{
    /// <summary>
    /// İnternet ya da API anahtarı gerektirmeyen öneri motoru.
    /// Kullanıcının yazdığı metindeki anahtar kelimeleri (tür, süre, kiminle izleneceği, zaman)
    /// yakalar ve her filme puan vererek en uygun üç filmi gerekçesiyle önerir.
    /// </summary>
    public class KuralTabanliOneriServisi : IOneriServisi
    {
        private static readonly CultureInfo Turkce = new("tr-TR");

        public string Ad => "Çevrimdışı öneri motoru (kural tabanlı)";
        public bool CevrimiciMi => false;

        private static readonly Dictionary<FilmTuru, string[]> TurKelimeleri = new()
        {
            [FilmTuru.Aksiyon] = new[] { "aksiyon", "dövüş", "hareketli", "patlama" },
            [FilmTuru.Animasyon] = new[] { "animasyon", "çizgi", "animasyonlu" },
            [FilmTuru.BilimKurgu] = new[] { "bilim", "kurgu", "uzay", "gelecek", "robot", "galaksi" },
            [FilmTuru.Dram] = new[] { "dram", "duygusal", "ağla", "derin", "etkileyici" },
            [FilmTuru.Fantastik] = new[] { "fantastik", "büyü", "sihir" },
            [FilmTuru.Gerilim] = new[] { "gerilim", "heyecan", "gergin", "polisiye" },
            [FilmTuru.Komedi] = new[] { "komedi", "komik", "güldür", "eğlenceli", "gülmek", "kahkaha" },
            [FilmTuru.Korku] = new[] { "korku", "korkunç", "ürkütücü", "korkmak" },
            [FilmTuru.Macera] = new[] { "macera", "keşif", "yolculuk", "hazine" },
            [FilmTuru.Romantik] = new[] { "romantik", "aşk", "sevgili", "randevu", "flört" },
            [FilmTuru.Belgesel] = new[] { "belgesel", "gerçek hikaye" },
        };

        public Task<string> OneriAlAsync(string istek, CancellationToken iptal = default)
        {
            var katalog = FilmKatalogu.Olustur();
            return Task.FromResult(OneriUret(istek, katalog));
        }

        public string OneriUret(string istek, FilmKatalogu katalog)
        {
            string metin = (istek ?? "").ToLower(Turkce);

            if (katalog.Filmler.Count == 0)
                return "Önümüzdeki günlerde bileti satışta olan bir seans bulamadım. Seanslar ekranından yeni seans ekleyebilirsiniz.";

            var istenenTurler = TurKelimeleri
                .Where(t => t.Value.Any(k => metin.Contains(k)))
                .Select(t => t.Key)
                .ToHashSet();

            // "çocuğumla", "çocuğum" gibi ekli hâllerde k → ğ olduğu için kök "çocu" ile aranır
            bool cocuk = Iceriyor(metin, "çocu", "cocu", "aile", "ailece", "küçük", "minik", "oğlum", "oğlumla",
                                  "kızım", "kızımla", "yeğen", "torun", "bebek");
            bool kisa = Iceriyor(metin, "kısa", "2 saatten az", "iki saatten az", "2 saatten kısa", "uzun olmasın");
            bool uzun = Iceriyor(metin, "uzun", "epik", "destansı");
            bool bugun = Iceriyor(metin, "bugün", "bu akşam", "bu gece", "şimdi", "hemen");
            bool aksam = Iceriyor(metin, "akşam", "gece");
            bool kaliteli = Iceriyor(metin, "en iyi", "yüksek puan", "puanı yüksek", "kaliteli", "beğenilen", "popüler");

            var adaylar = new List<(KatalogFilmi Film, double Puan, List<string> Nedenler)>();

            foreach (var k in katalog.Filmler)
            {
                var f = k.Film;
                double puan = f.Puan / 2.0; // her film için taban puan
                var nedenler = new List<string>();

                if (istenenTurler.Contains(f.Tur))
                {
                    puan += 6;
                    nedenler.Add($"istediğiniz türde ({f.TurAdi})");
                }

                if (cocuk)
                {
                    if ((int)f.YasSiniri <= 7) { puan += 5; nedenler.Add($"çocuklar için uygun ({f.YasSiniriAdi})"); }
                    else if ((int)f.YasSiniri >= 13) puan -= 20; // çocuklara uygun değil
                }

                if (kisa)
                {
                    if (f.SureDakika <= 120) { puan += 3; nedenler.Add($"kısa sayılır ({f.SureDakika} dk)"); }
                    else puan -= 3;
                }

                if (uzun && f.SureDakika >= 150) { puan += 2; nedenler.Add($"uzun ve doyurucu ({f.SureDakika} dk)"); }

                if (kaliteli) { puan += f.Puan; if (f.Puan >= 8) nedenler.Add($"izleyici puanı yüksek ({f.Puan:0.0}/10)"); }

                var uygunSeanslar = k.Seanslar.AsEnumerable();
                if (bugun) uygunSeanslar = uygunSeanslar.Where(s => s.Baslangic.Date == DateTime.Today);
                if (aksam) uygunSeanslar = uygunSeanslar.Where(s => s.Baslangic.Hour >= 17);
                if ((bugun || aksam) && !uygunSeanslar.Any()) puan -= 8;
                else if (bugun || aksam) { puan += 2; nedenler.Add(bugun ? "bugün seansı var" : "akşam seansı var"); }

                if (nedenler.Count == 0 && f.Puan >= 8)
                    nedenler.Add($"izleyicilerden yüksek puan almış ({f.Puan:0.0}/10)");

                adaylar.Add((k, puan, nedenler));
            }

            var oneriler = adaylar
                .Where(a => a.Puan > 0)
                .OrderByDescending(a => a.Puan)
                .Take(3)
                .ToList();

            var sb = new StringBuilder();
            bool istekAnlasildi = istenenTurler.Count > 0 || cocuk || kisa || uzun || bugun || aksam || kaliteli;

            if (oneriler.Count == 0)
            {
                sb.AppendLine("İsteğinize tam uyan bir film bulamadım. Vizyondaki en yüksek puanlı filmler şunlar:");
                // Çocuk için istendiyse yaş sınırı uygun olmayan filmler yedek listede de önerilmez
                oneriler = adaylar
                    .Where(a => !cocuk || (int)a.Film.Film.YasSiniri <= 7)
                    .OrderByDescending(a => a.Film.Film.Puan).Take(3).ToList();
                if (oneriler.Count == 0)
                    return "Şu anda vizyonda çocuklar için uygun (genel izleyici veya 7+) bir film bulunmuyor. " +
                           "Önümüzdeki günlerde yeni seanslar eklendiğinde tekrar sorabilirsiniz.";
            }
            else
            {
                sb.AppendLine(istekAnlasildi ? "İsteğinize göre önerilerim:" : "Vizyondaki en beğenilen filmlerden önerilerim:");
            }
            sb.AppendLine();

            int sira = 1;
            foreach (var (k, _, nedenler) in oneriler)
            {
                var f = k.Film;
                sb.AppendLine($"{sira++}) {f.Ad}  —  {f.TurAdi}, {f.SureDakika} dk, {f.YasSiniriAdi}, ★ {f.Puan:0.0}");
                if (nedenler.Count > 0)
                    sb.AppendLine($"   Neden: {string.Join(", ", nedenler)}.");
                if (!string.IsNullOrWhiteSpace(f.Aciklama))
                    sb.AppendLine($"   Konu: {f.Aciklama}");

                var seanslar = k.Seanslar.AsEnumerable();
                if (bugun && seanslar.Any(s => s.Baslangic.Date == DateTime.Today))
                    seanslar = seanslar.Where(s => s.Baslangic.Date == DateTime.Today);
                if (aksam && seanslar.Any(s => s.Baslangic.Hour >= 17))
                    seanslar = seanslar.Where(s => s.Baslangic.Hour >= 17);
                sb.AppendLine("   Uygun seanslar: " + string.Join(" | ", seanslar.Take(3).Select(FilmKatalogu.SeansMetni)));
                sb.AppendLine();
            }

            if (!istekAnlasildi)
                sb.AppendLine("İpucu: Tür (komedi, korku, bilim kurgu...), süre (kısa/uzun), kiminle izleyeceğiniz (çocuklarla, sevgiliyle) " +
                              "ya da zaman (bu akşam, yarın) yazarsanız daha isabetli öneri yapabilirim.");

            return sb.ToString().TrimEnd();
        }

        private static bool Iceriyor(string metin, params string[] kelimeler) => kelimeler.Any(metin.Contains);
    }
}
