using System.Drawing.Drawing2D;
using System.IO;
using System.Security.Cryptography;
using DevExpress.LookAndFeel;
using DevExpress.Utils.Frames;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// Uygulamanın ortak renkleri ve kodla çizilen film afişi.
    /// Giriş ekranı ve ana sayfa aynı afiş çizimini kullanır; böylece görünüm her yerde tutarlıdır.
    /// </summary>
    public static class Tema
    {
        public static readonly Color Vurgu = Color.FromArgb(200, 36, 64);
        public static readonly Color VurguKoyu = Color.FromArgb(150, 22, 48);
        public static readonly Color Gece = Color.FromArgb(24, 22, 48);
        public static readonly Color Mor = Color.FromArgb(86, 44, 140);

        // ---------------- Açık / koyu temaya göre değişen renkler ----------------
        // Seçili DevExpress teması koyuysa (varsayılan: WXI "Darkness") koyu renkler kullanılır.
        // Görünüm menüsünden açık bir tema seçilirse çizimler kendiliğinden açık renklere döner.

        public static bool Koyu
        {
            get
            {
                try { return FrameHelper.IsDarkSkin(UserLookAndFeel.Default); }
                catch { return true; }
            }
        }

        public static Color SayfaZemini => Koyu ? Color.FromArgb(28, 29, 38) : Color.FromArgb(244, 245, 250);
        public static Color KartZemini => Koyu ? Color.FromArgb(40, 42, 54) : Color.White;
        public static Color KartKenari => Koyu ? Color.FromArgb(62, 65, 80) : Color.FromArgb(225, 228, 235);
        public static Color Yazi => Koyu ? Color.FromArgb(236, 238, 245) : Color.FromArgb(32, 36, 46);
        public static Color SolukYazi => Koyu ? Color.FromArgb(160, 166, 182) : Color.FromArgb(110, 117, 130);
        public static Color RozetZemini => Koyu ? Color.FromArgb(46, 62, 92) : Color.FromArgb(232, 240, 252);
        public static Color RozetYazisi => Koyu ? Color.FromArgb(150, 190, 255) : Color.FromArgb(36, 100, 200);

        /// <summary>Saate göre selamlama: Günaydın / İyi günler / İyi akşamlar / İyi geceler.</summary>
        public static string Selamlama()
        {
            int saat = DateTime.Now.Hour;
            return saat switch
            {
                >= 5 and < 12 => "Günaydın",
                >= 12 and < 18 => "İyi günler",
                >= 18 and < 23 => "İyi akşamlar",
                _ => "İyi geceler"
            };
        }

        /// <summary>Her film türü için afiş renk geçişi (üst renk, alt renk).</summary>
        public static (Color Ust, Color Alt) TurRenkleri(FilmTuru tur) => tur switch
        {
            FilmTuru.Aksiyon => (Color.FromArgb(232, 76, 52), Color.FromArgb(110, 18, 32)),
            FilmTuru.Animasyon => (Color.FromArgb(255, 186, 60), Color.FromArgb(226, 84, 70)),
            FilmTuru.BilimKurgu => (Color.FromArgb(52, 140, 232), Color.FromArgb(28, 26, 96)),
            FilmTuru.Dram => (Color.FromArgb(140, 106, 190), Color.FromArgb(46, 36, 86)),
            FilmTuru.Fantastik => (Color.FromArgb(170, 84, 220), Color.FromArgb(56, 26, 112)),
            FilmTuru.Gerilim => (Color.FromArgb(88, 100, 116), Color.FromArgb(18, 22, 32)),
            FilmTuru.Komedi => (Color.FromArgb(255, 208, 70), Color.FromArgb(240, 116, 46)),
            FilmTuru.Korku => (Color.FromArgb(120, 26, 40), Color.FromArgb(14, 8, 14)),
            FilmTuru.Macera => (Color.FromArgb(46, 184, 132), Color.FromArgb(18, 74, 88)),
            FilmTuru.Romantik => (Color.FromArgb(244, 112, 160), Color.FromArgb(148, 38, 92)),
            _ => (Color.FromArgb(96, 160, 120), Color.FromArgb(36, 68, 58))
        };

        /// <summary>Yaş sınırı rozetinin rengi (genel izleyici yeşil, 18+ kırmızı).</summary>
        public static Color YasRengi(YasSiniri yas) => yas switch
        {
            YasSiniri.GenelIzleyici => Color.FromArgb(46, 160, 90),
            YasSiniri.Yas7 => Color.FromArgb(46, 125, 230),
            YasSiniri.Yas13 => Color.FromArgb(230, 150, 30),
            YasSiniri.Yas15 => Color.FromArgb(226, 100, 40),
            _ => Color.FromArgb(205, 40, 50)
        };

        /// <summary>
        /// Film afişini verilen dikdörtgene çizer: türe göre renk geçişi, ışık halkaları,
        /// alt kısımda film adı, sol üstte puan, sağ üstte yaş rozeti.
        /// </summary>
        public static void AfisCiz(Graphics g, RectangleF r, string ad, FilmTuru tur, double puan,
                                   YasSiniri yas, float olcek = 1f, float koseYaricapi = 10f, byte[]? resim = null)
        {
            var (ust, alt) = TurRenkleri(tur);
            using var sekil = Yuvarlak(r, koseYaricapi);

            var eskiKirpma = g.Clip;
            g.SetClip(sekil, CombineMode.Intersect);

            var afisResmi = ResimGetir(resim);
            if (afisResmi != null)
            {
                // Resmi afiş alanını tamamen dolduracak şekilde ortalayıp kırp (cover)
                float oran = Math.Max(r.Width / afisResmi.Width, r.Height / afisResmi.Height);
                float w = afisResmi.Width * oran, h = afisResmi.Height * oran;
                var eskiKalite = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(afisResmi, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
                g.InterpolationMode = eskiKalite;
            }
            else
            {
                // Resim yoksa türe göre renkli soyut afiş
                using (var zemin = new LinearGradientBrush(r, ust, alt, 70f))
                    g.FillRectangle(zemin, r);

                using (var isik = new SolidBrush(Color.FromArgb(38, 255, 255, 255)))
                {
                    g.FillEllipse(isik, r.Right - r.Width * 0.75f, r.Top - r.Width * 0.35f, r.Width * 1.1f, r.Width * 1.1f);
                    g.FillEllipse(isik, r.Left - r.Width * 0.45f, r.Top + r.Height * 0.38f, r.Width * 0.8f, r.Width * 0.8f);
                }

                // Film şeridi delikleri (sol kenar)
                using var delik = new SolidBrush(Color.FromArgb(55, 0, 0, 0));
                float d = 5 * olcek;
                for (float y = r.Top + 8 * olcek; y < r.Bottom - d; y += d * 2.4f)
                    g.FillRectangle(delik, r.Left + 4 * olcek, y, d, d * 1.3f);
            }

            // Gerçek afişlerde film adı zaten yazılıdır; yalnızca çizilen afişlere ad eklenir
            if (afisResmi == null)
            {
                // Yazının okunması için alttan koyulaşan gölge
                var altBolge = new RectangleF(r.Left, r.Top + r.Height * 0.45f, r.Width, r.Height * 0.55f + 1);
                using (var golge = new LinearGradientBrush(altBolge, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(170, 0, 0, 0), 90f))
                    g.FillRectangle(golge, altBolge);

                // Film adı
                using (var adFont = new Font("Segoe UI Semibold", Math.Max(7f, 13f * olcek)))
                using (var beyaz = new SolidBrush(Color.White))
                {
                    var bicim = new StringFormat
                    {
                        Alignment = StringAlignment.Near,
                        LineAlignment = StringAlignment.Far,
                        Trimming = StringTrimming.EllipsisWord
                    };
                    var yaziAlani = new RectangleF(r.Left + 12 * olcek, r.Top + r.Height * 0.4f,
                                                   r.Width - 20 * olcek, r.Height * 0.6f - 10 * olcek);
                    g.DrawString(ad, adFont, beyaz, yaziAlani, bicim);
                }
            }

            // Puan (sol üst)
            using (var puanFont = new Font("Segoe UI Semibold", Math.Max(6.5f, 8.5f * olcek)))
            using (var puanZemin = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            using (var sari = new SolidBrush(Color.FromArgb(255, 210, 70)))
            {
                string puanMetni = $"★ {puan:0.0}";
                var boyut = g.MeasureString(puanMetni, puanFont);
                var kutu = new RectangleF(r.Left + 12 * olcek, r.Top + 8 * olcek, boyut.Width + 6 * olcek, boyut.Height + 2 * olcek);
                using (var kutuYolu = Yuvarlak(kutu, kutu.Height / 2))
                    g.FillPath(puanZemin, kutuYolu);
                g.DrawString(puanMetni, puanFont, sari, kutu.Left + 3 * olcek, kutu.Top + 1 * olcek);
            }

            // Yaş rozeti (sağ üst)
            using (var yasFont = new Font("Segoe UI", Math.Max(6.5f, 8f * olcek), FontStyle.Bold))
            using (var rozet = new SolidBrush(YasRengi(yas)))
            using (var beyaz = new SolidBrush(Color.White))
            using (var kenar = new Pen(Color.FromArgb(200, 255, 255, 255), 1.5f))
            {
                float cap = 26 * olcek;
                var daire = new RectangleF(r.Right - cap - 8 * olcek, r.Top + 7 * olcek, cap, cap);
                g.FillEllipse(rozet, daire);
                g.DrawEllipse(kenar, daire);
                string yasMetni = yas == YasSiniri.GenelIzleyici ? "G" : $"{(int)yas}+";
                g.DrawString(yasMetni, yasFont, beyaz, daire,
                    new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }

            g.Clip = eskiKirpma;
        }

        // ---------------- Afiş resimleri önbelleği ----------------
        private static readonly Dictionary<string, Image?> resimOnbellegi = new();

        /// <summary>Veritabanındaki resim baytlarını bir kez çözüp saklar (aynı resim her çizimde tekrar çözülmez).</summary>
        public static Image? ResimGetir(byte[]? veri)
        {
            if (veri == null || veri.Length == 0)
                return null;

            string anahtar = Convert.ToHexString(SHA1.HashData(veri));
            if (resimOnbellegi.TryGetValue(anahtar, out var hazir))
                return hazir;

            Image? resim;
            try
            {
                using var akis = new MemoryStream(veri);
                using var gecici = Image.FromStream(akis);
                resim = new Bitmap(gecici); // akıştan bağımsız kopya
            }
            catch
            {
                resim = null; // bozuk resim: soyut afişe dönülür
            }

            if (resimOnbellegi.Count > 200)
                resimOnbellegi.Clear();
            resimOnbellegi[anahtar] = resim;
            return resim;
        }

        private static readonly Dictionary<string, Bitmap> bulanikOnbellek = new();

        /// <summary>
        /// Afişin çok küçültülmüş kopyası; büyütülerek çizildiğinde yumuşak bir bulanık arka plan oluşturur
        /// (vitrin ve büyük bantlarda "sinema ışığı" etkisi için).
        /// </summary>
        public static Bitmap? BulanikResim(byte[]? veri)
        {
            var resim = ResimGetir(veri);
            if (resim == null || veri == null)
                return null;

            string anahtar = Convert.ToHexString(SHA1.HashData(veri));
            if (bulanikOnbellek.TryGetValue(anahtar, out var hazir))
                return hazir;

            int w = Math.Max(4, resim.Width / 18), h = Math.Max(4, resim.Height / 18);
            var kucuk = new Bitmap(w, h);
            using (var g = Graphics.FromImage(kucuk))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(resim, 0, 0, w, h);
            }
            if (bulanikOnbellek.Count > 60)
                bulanikOnbellek.Clear();
            bulanikOnbellek[anahtar] = kucuk;
            return kucuk;
        }

        /// <summary>Resmi verilen alanı tamamen dolduracak şekilde ortalayıp çizer (taşan kısım kırpılır).</summary>
        public static void KaplayarakCiz(Graphics g, Image resim, RectangleF r)
        {
            float oran = Math.Max(r.Width / resim.Width, r.Height / resim.Height);
            float w = resim.Width * oran, h = resim.Height * oran;
            var eski = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(resim, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
            g.InterpolationMode = eski;
        }

        /// <summary>Yumuşak renkli ışık halkası (merkezde renkli, kenara doğru saydam).</summary>
        public static void IsikHalkasi(Graphics g, PointF merkez, float yaricap, Color renk, int saydamlik)
        {
            using var yol = new GraphicsPath();
            yol.AddEllipse(merkez.X - yaricap, merkez.Y - yaricap, yaricap * 2, yaricap * 2);
            using var firca = new PathGradientBrush(yol)
            {
                CenterColor = Color.FromArgb(saydamlik, renk),
                SurroundColors = new[] { Color.FromArgb(0, renk) }
            };
            g.FillPath(firca, yol);
        }

        public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
        {
            float d = Math.Max(1f, Math.Min(yaricap * 2, Math.Min(r.Width, r.Height)));
            var yol = new GraphicsPath();
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }
    }
}
