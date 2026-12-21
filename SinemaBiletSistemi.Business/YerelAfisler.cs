using System.Text;
using SinemaBiletSistemi.DataAccess;

namespace SinemaBiletSistemi.Business
{
    /// <summary>
    /// Bilgisayardaki "Afisler" klasöründen film afişlerini otomatik yükler.
    /// Dosya adı film adından üretilir: "Kara Şövalye" → kara-sovalye.jpg (veya .png).
    /// Yalnızca afişi olmayan filmlere uygulanır. Bu klasör .gitignore ile repoya gönderilmez
    /// (afişler telif hakkı sahiplerine aittir; yalnızca yerel kullanım içindir).
    /// </summary>
    public static class YerelAfisler
    {
        private static readonly string[] Uzantilar = { ".jpg", ".jpeg", ".png" };

        public static void Yukle(SinemaDbContext db, string klasor)
        {
            if (!Directory.Exists(klasor))
                return;

            bool degisti = false;
            foreach (var film in db.Filmler.Where(f => f.Afis == null).ToList())
            {
                string ad = DosyaAdi(film.Ad);
                string? yol = Uzantilar.Select(u => Path.Combine(klasor, ad + u)).FirstOrDefault(File.Exists);
                if (yol == null)
                    continue;
                try
                {
                    var veri = File.ReadAllBytes(yol);
                    if (veri.Length > 0 && veri.Length <= Servisler.FilmServisi.EnBuyukAfisBoyutu)
                    {
                        film.Afis = veri;
                        degisti = true;
                    }
                }
                catch (IOException)
                {
                    // Dosya okunamazsa o film afişsiz kalır
                }
            }
            if (degisti)
                db.SaveChanges();
        }

        /// <summary>Türkçe karakterleri sadeleştirip küçük harfli, tireli bir dosya adı üretir.</summary>
        public static string DosyaAdi(string ad)
        {
            var sb = new StringBuilder();
            foreach (char c in ad)
            {
                char d = c switch
                {
                    'ç' or 'Ç' => 'c',
                    'ğ' or 'Ğ' => 'g',
                    'ı' or 'I' or 'İ' or 'i' => 'i',
                    'ö' or 'Ö' => 'o',
                    'ş' or 'Ş' => 's',
                    'ü' or 'Ü' => 'u',
                    _ => char.ToLowerInvariant(c)
                };
                if (d is '\'' or '’')
                    continue;
                sb.Append(char.IsLetterOrDigit(d) && d < 128 ? d : '-');
            }
            var sonuc = sb.ToString();
            while (sonuc.Contains("--"))
                sonuc = sonuc.Replace("--", "-");
            return sonuc.Trim('-');
        }
    }
}
