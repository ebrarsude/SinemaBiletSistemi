using System.Globalization;
using System.Text;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.YapayZeka
{
    /// <summary>
    /// Öneri motorlarına verilen bilgi: vizyondaki filmler ve önümüzdeki günlerdeki seansları.
    /// Asistan yalnızca gerçekten bileti alınabilecek filmleri önerir.
    /// </summary>
    public class FilmKatalogu
    {
        public const int GunSayisi = 3;
        private static readonly CultureInfo Turkce = new("tr-TR");

        public List<KatalogFilmi> Filmler { get; } = new();

        public static FilmKatalogu Olustur()
        {
            var katalog = new FilmKatalogu();
            var filmler = new FilmServisi().Listele(sadeceVizyondakiler: true);
            var seansServisi = new SeansServisi();

            var seanslar = new List<SeansSatiri>();
            for (int gun = 0; gun < GunSayisi; gun++)
                seanslar.AddRange(seansServisi.Listele(DateTime.Today.AddDays(gun)));

            foreach (var film in filmler)
            {
                var filmSeanslari = seanslar
                    .Where(s => s.FilmId == film.Id && s.SatisAcik && s.Bos > 0)
                    .OrderBy(s => s.Baslangic)
                    .ToList();

                if (filmSeanslari.Count > 0)
                    katalog.Filmler.Add(new KatalogFilmi(film, filmSeanslari));
            }

            return katalog;
        }

        /// <summary>Yapay zekâ modeline gönderilecek düz metin katalog.</summary>
        public string MetinOlarak()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Bugün: {DateTime.Now.ToString("d MMMM yyyy dddd, HH:mm", Turkce)}");
            sb.AppendLine($"Önümüzdeki {GunSayisi} günde bileti alınabilecek filmler:");
            foreach (var k in Filmler)
            {
                var f = k.Film;
                sb.AppendLine();
                sb.AppendLine($"- {f.Ad} | Tür: {f.TurAdi} | Süre: {f.SureDakika} dk | Yaş sınırı: {f.YasSiniriAdi} | Puan: {f.Puan:0.0}/10 | Yönetmen: {f.Yonetmen}");
                if (!string.IsNullOrWhiteSpace(f.Aciklama))
                    sb.AppendLine($"  Konu: {f.Aciklama}");
                sb.AppendLine("  Seanslar: " + string.Join("; ", k.Seanslar.Take(6).Select(SeansMetni)));
            }
            return sb.ToString();
        }

        public static string SeansMetni(SeansSatiri s)
        {
            string gun = s.Baslangic.Date == DateTime.Today ? "Bugün"
                : s.Baslangic.Date == DateTime.Today.AddDays(1) ? "Yarın"
                : s.Baslangic.ToString("d MMMM dddd", Turkce);
            return $"{gun} {s.Baslangic:HH:mm}, {s.SalonAdi}, {s.Bos} boş koltuk, {s.Fiyat:0} TL";
        }
    }

    public class KatalogFilmi
    {
        public Film Film { get; }
        public List<SeansSatiri> Seanslar { get; }

        public KatalogFilmi(Film film, List<SeansSatiri> seanslar)
        {
            Film = film;
            Seanslar = seanslar;
        }
    }
}
