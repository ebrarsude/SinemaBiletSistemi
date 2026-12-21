using System.IO;
using System.Text;
using DevExpress.Utils.Svg;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// Uygulamadaki bütün ikonlar. İkonlar programın içine gömülü küçük SVG çizimleridir;
    /// dışarıdan dosya ya da ek kütüphane gerektirmez, her bilgisayarda aynı görünür.
    /// Her ikon bir kez oluşturulur ve önbellekte tutulur.
    /// </summary>
    public static class Ikonlar
    {
        // ---- Renkler ----
        private const string Mavi = "#2E7DE6";
        private const string Yesil = "#2EA05A";
        private const string Kirmizi = "#D9434F";
        private const string Turuncu = "#E6961E";
        private const string Mor = "#825AD2";
        private const string Turkuaz = "#1EA0AA";
        private const string Gri = "#5F6878";

        // ---- Modüller ----
        public const string AnaSayfa = "anasayfa";
        public const string Film = "film";
        public const string Salon = "salon";
        public const string Seans = "seans";
        public const string Bilet = "bilet";
        public const string Musteri = "musteri";
        public const string Rapor = "rapor";
        public const string Asistan = "asistan";
        public const string Bilgi = "bilgi";

        // ---- İşlemler ----
        public const string Ekle = "ekle";
        public const string Duzenle = "duzenle";
        public const string Sil = "sil";
        public const string Yenile = "yenile";
        public const string Kaydet = "kaydet";
        public const string Iptal = "iptal";
        public const string Onay = "onay";
        public const string Excel = "excel";
        public const string Pdf = "pdf";
        public const string Yazdir = "yazdir";
        public const string Gonder = "gonder";

        // ---- Oturum ----
        public const string Kullanicilar = "kullanicilar";
        public const string Kampanya = "kampanya";
        public const string Cikis = "cikis";
        public const string Anahtar = "anahtar";
        public const string Kilit = "kilit";
        public const string Goster = "goster";
        public const string Gizle = "gizle";

        /// <summary>
        /// İkon adı → (renk, SVG yol verisi). Çizimler 24x24'lük bir alana göre hazırlanmıştır.
        /// "|" ile ayrılan parçalar ayrı ayrı çizilir (ör. üstü çizili göz ikonu).
        /// </summary>
        private static readonly Dictionary<string, (string Renk, string Yol)> cizimler = new()
        {
            [AnaSayfa] = (Mavi, "M10 20 V14 H14 V20 H19 V12 H22 L12 3 L2 12 H5 V20 Z"),
            [Film] = (Mor, "M18 4 L20 8 H17 L15 4 H13 L15 8 H12 L10 4 H8 L10 8 H7 L5 4 H4 C2.9 4 2.01 4.9 2.01 6 L2 18 C2 19.1 2.9 20 4 20 H20 C21.1 20 22 19.1 22 18 V4 Z"),
            [Salon] = (Turkuaz, "M4 18 V21 H7 V18 H17 V21 H20 V15 H4 Z M19 10 H22 V13 H19 Z M2 10 H5 V13 H2 Z M17 13 H7 V5 C7 3.9 7.9 3 9 3 H15 C16.1 3 17 3.9 17 5 Z"),
            [Seans] = (Turuncu, "M19 3 H18 V1 H16 V3 H8 V1 H6 V3 H5 C3.89 3 3.01 3.9 3.01 5 L3 19 C3 20.1 3.89 21 5 21 H19 C20.1 21 21 20.1 21 19 V5 C21 3.9 20.1 3 19 3 Z M19 19 H5 V8 H19 Z M7 10 H12 V15 H7 Z"),
            [Bilet] = (Yesil, "M22 10 V6 C22 4.89 21.1 4 20 4 H4 C2.9 4 2.01 4.89 2.01 6 V10 C3.11 10 4 10.9 4 12 C4 13.1 3.11 14 2 14 V18 C2 19.1 2.9 20 4 20 H20 C21.1 20 22 19.1 22 18 V14 C20.9 14 20 13.1 20 12 C20 10.9 20.9 10 22 10 Z M13 17.5 H11 V15.5 H13 Z M13 13 H11 V11 H13 Z M13 8.5 H11 V6.5 H13 Z"),
            [Musteri] = (Turkuaz, "M12 12 C14.21 12 16 10.21 16 8 C16 5.79 14.21 4 12 4 C9.79 4 8 5.79 8 8 C8 10.21 9.79 12 12 12 Z M12 14 C9.33 14 4 15.34 4 18 V20 H20 V18 C20 15.34 14.67 14 12 14 Z"),
            [Rapor] = (Mavi, "M5 9.2 H8 V19 H5 Z M10.6 5 H13.4 V19 H10.6 Z M16.2 13 H19 V19 H16.2 Z"),
            [Asistan] = (Mor, "M19 9 L20.25 6.25 L23 5 L20.25 3.75 L19 1 L17.75 3.75 L15 5 L17.75 6.25 Z M11.5 9.5 L9 4 L6.5 9.5 L1 12 L6.5 14.5 L9 20 L11.5 14.5 L17 12 Z M19 15 L17.75 17.75 L15 19 L17.75 20.25 L19 23 L20.25 20.25 L23 19 L20.25 17.75 Z"),
            [Bilgi] = (Mavi, "M12 2 C6.48 2 2 6.48 2 12 C2 17.52 6.48 22 12 22 C17.52 22 22 17.52 22 12 C22 6.48 17.52 2 12 2 Z M13 17 H11 V11 H13 Z M13 9 H11 V7 H13 Z"),

            [Ekle] = (Yesil, "M19 13 H13 V19 H11 V13 H5 V11 H11 V5 H13 V11 H19 Z"),
            [Duzenle] = (Mavi, "M3 17.25 V21 H6.75 L17.81 9.94 L14.06 6.19 Z M20.71 7.04 C21.1 6.65 21.1 6.02 20.71 5.63 L18.37 3.29 C17.98 2.9 17.35 2.9 16.96 3.29 L15.13 5.12 L18.88 8.87 Z"),
            [Sil] = (Kirmizi, "M6 19 C6 20.1 6.9 21 8 21 H16 C17.1 21 18 20.1 18 19 V7 H6 Z M19 4 H15.5 L14.5 3 H9.5 L8.5 4 H5 V6 H19 Z"),
            [Yenile] = (Turkuaz, "M17.65 6.35 C16.2 4.9 14.21 4 12 4 C7.58 4 4.01 7.58 4.01 12 C4.01 16.42 7.58 20 12 20 C15.73 20 18.84 17.45 19.73 14 H17.65 C16.83 16.33 14.61 18 12 18 C8.69 18 6 15.31 6 12 C6 8.69 8.69 6 12 6 C13.66 6 15.14 6.69 16.22 7.78 L13 11 H20 V4 Z"),
            [Kaydet] = (Mavi, "M17 3 H5 C3.89 3 3 3.9 3 5 V19 C3 20.1 3.89 21 5 21 H19 C20.1 21 21 20.1 21 19 V7 Z M15 9 H5 V5 H15 Z M12 19 C10.34 19 9 17.66 9 16 C9 14.34 10.34 13 12 13 C13.66 13 15 14.34 15 16 C15 17.66 13.66 19 12 19 Z"),
            [Iptal] = (Kirmizi, "M19 6.41 L17.59 5 L12 10.59 L6.41 5 L5 6.41 L10.59 12 L5 17.59 L6.41 19 L12 13.41 L17.59 19 L19 17.59 L13.41 12 Z"),
            [Onay] = (Yesil, "M9 16.17 L4.83 12 L3.41 13.41 L9 19 L21 7 L19.59 5.59 Z"),
            [Excel] = (Yesil, "M3 3 V21 H21 V3 Z M11 19 H5 V13 H11 Z M11 11 H5 V5 H11 Z M19 19 H13 V13 H19 Z M19 11 H13 V5 H19 Z"),
            [Pdf] = (Kirmizi, "M14 2 H6 C4.9 2 4.01 2.9 4.01 4 L4 20 C4 21.1 4.89 22 5.99 22 H18 C19.1 22 20 21.1 20 20 V8 Z M16 18 H8 V16 H16 Z M16 14 H8 V12 H16 Z M13 9 V3.5 L18.5 9 Z"),
            [Yazdir] = (Gri, "M19 8 H5 C3.34 8 2 9.34 2 11 V17 H6 V21 H18 V17 H22 V11 C22 9.34 20.66 8 19 8 Z M16 19 H8 V14 H16 Z M18 3 H6 V7 H18 Z"),
            [Gonder] = (Mavi, "M2.01 21 L23 12 L2.01 3 L2 10 L17 12 L2 14 Z"),

            [Kullanicilar] = (Mor, "M16 11 C17.66 11 18.99 9.66 18.99 8 C18.99 6.34 17.66 5 16 5 C14.34 5 13 6.34 13 8 C13 9.66 14.34 11 16 11 Z M8 11 C9.66 11 10.99 9.66 10.99 8 C10.99 6.34 9.66 5 8 5 C6.34 5 5 6.34 5 8 C5 9.66 6.34 11 8 11 Z M8 13 C5.67 13 1 14.17 1 16.5 V19 H15 V16.5 C15 14.17 10.33 13 8 13 Z M16 13 C15.71 13 15.38 13.02 15.03 13.05 C16.19 13.89 17 15.02 17 16.5 V19 H23 V16.5 C23 14.17 18.33 13 16 13 Z"),
            [Kampanya] = (Turuncu, "M21.41 11.58 L12.41 2.58 C12.05 2.22 11.55 2 11 2 H4 C2.9 2 2 2.9 2 4 V11 C2 11.55 2.22 12.05 2.59 12.42 L11.59 21.42 C11.95 21.78 12.45 22 13 22 C13.55 22 14.05 21.78 14.41 21.41 L21.41 14.41 C21.78 14.05 22 13.55 22 13 C22 12.45 21.77 11.94 21.41 11.58 Z M5.5 7 C4.67 7 4 6.33 4 5.5 C4 4.67 4.67 4 5.5 4 C6.33 4 7 4.67 7 5.5 C7 6.33 6.33 7 5.5 7 Z"),
            [Cikis] = (Kirmizi, "M17 7 L15.59 8.41 L18.17 11 H8 V13 H18.17 L15.59 15.58 L17 17 L22 12 Z M4 5 H12 V3 H4 C2.9 3 2 3.9 2 5 V19 C2 20.1 2.9 21 4 21 H12 V19 H4 Z"),
            [Anahtar] = (Turuncu, "M12.65 10 C11.83 7.67 9.61 6 7 6 C3.69 6 1 8.69 1 12 C1 15.31 3.69 18 7 18 C9.61 18 11.83 16.33 12.65 14 H17 V18 H21 V14 H23 V10 Z M7 14 C5.9 14 5 13.1 5 12 C5 10.9 5.9 10 7 10 C8.1 10 9 10.9 9 12 C9 13.1 8.1 14 7 14 Z"),
            [Kilit] = (Gri, "M18 8 H17 V6 C17 3.24 14.76 1 12 1 C9.24 1 7 3.24 7 6 V8 H6 C4.9 8 4 8.9 4 10 V20 C4 21.1 4.9 22 6 22 H18 C19.1 22 20 21.1 20 20 V10 C20 8.9 19.1 8 18 8 Z M12 17 C10.9 17 10 16.1 10 15 C10 13.9 10.9 13 12 13 C13.1 13 14 13.9 14 15 C14 16.1 13.1 17 12 17 Z M15.1 8 H8.9 V6 C8.9 4.29 10.29 2.9 12 2.9 C13.71 2.9 15.1 4.29 15.1 6 Z"),
            [Goster] = (Gri, "M12 4.5 C7 4.5 2.73 7.61 1 12 C2.73 16.39 7 19.5 12 19.5 C17 19.5 21.27 16.39 23 12 C21.27 7.61 17 4.5 12 4.5 Z M12 17 C9.24 17 7 14.76 7 12 C7 9.24 9.24 7 12 7 C14.76 7 17 9.24 17 12 C17 14.76 14.76 17 12 17 Z M12 9 C10.34 9 9 10.34 9 12 C9 13.66 10.34 15 12 15 C13.66 15 15 13.66 15 12 C15 10.34 13.66 9 12 9 Z"),
            [Gizle] = (Gri, "M12 4.5 C7 4.5 2.73 7.61 1 12 C2.73 16.39 7 19.5 12 19.5 C17 19.5 21.27 16.39 23 12 C21.27 7.61 17 4.5 12 4.5 Z M12 17 C9.24 17 7 14.76 7 12 C7 9.24 9.24 7 12 7 C14.76 7 17 9.24 17 12 C17 14.76 14.76 17 12 17 Z M12 9 C10.34 9 9 10.34 9 12 C9 13.66 10.34 15 12 15 C13.66 15 15 13.66 15 12 C15 10.34 13.66 9 12 9 Z|M3.27 2 L22 20.73 L20.73 22 L2 3.27 Z"),
        };

        private static readonly Dictionary<string, SvgImage?> onbellek = new();

        /// <summary>
        /// İkonu GDI+ ile doğrudan çizer (özel çizilen bantlar ve kartlar için).
        /// Yol verisi yalnızca M, L, H, V, C, Z komutlarını kullandığı için küçük bir ayrıştırıcı yeterlidir.
        /// </summary>
        public static void Ciz(Graphics g, string ad, RectangleF hedef, Color renk)
        {
            if (!cizimler.TryGetValue(ad, out var cizim))
                return;

            var durum = g.Save();
            g.TranslateTransform(hedef.X, hedef.Y);
            g.ScaleTransform(hedef.Width / 24f, hedef.Height / 24f);
            using var firca = new SolidBrush(renk);
            foreach (string parca in cizim.Yol.Split('|'))
            {
                using var yol = YolOlustur(parca);
                g.FillPath(firca, yol);
            }
            g.Restore(durum);
        }

        private static System.Drawing.Drawing2D.GraphicsPath YolOlustur(string veri)
        {
            var yol = new System.Drawing.Drawing2D.GraphicsPath(System.Drawing.Drawing2D.FillMode.Alternate);
            var parcalar = System.Text.RegularExpressions.Regex
                .Matches(veri, @"[MLHVCZ]|-?\d*\.?\d+")
                .Select(m => m.Value)
                .ToArray();
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            PointF konum = PointF.Empty, baslangic = PointF.Empty;
            char komut = 'M';
            int i = 0;

            float Sayi() => float.Parse(parcalar[i++], ci);

            while (i < parcalar.Length)
            {
                if (char.IsLetter(parcalar[i][0]))
                    komut = parcalar[i++][0];

                switch (komut)
                {
                    case 'M':
                        yol.StartFigure();
                        konum = baslangic = new PointF(Sayi(), Sayi());
                        komut = 'L'; // M'den sonra gelen sayı çiftleri çizgi kabul edilir
                        break;
                    case 'L':
                    {
                        var p = new PointF(Sayi(), Sayi());
                        yol.AddLine(konum, p);
                        konum = p;
                        break;
                    }
                    case 'H':
                    {
                        var p = new PointF(Sayi(), konum.Y);
                        yol.AddLine(konum, p);
                        konum = p;
                        break;
                    }
                    case 'V':
                    {
                        var p = new PointF(konum.X, Sayi());
                        yol.AddLine(konum, p);
                        konum = p;
                        break;
                    }
                    case 'C':
                    {
                        var c1 = new PointF(Sayi(), Sayi());
                        var c2 = new PointF(Sayi(), Sayi());
                        var p = new PointF(Sayi(), Sayi());
                        yol.AddBezier(konum, c1, c2, p);
                        konum = p;
                        break;
                    }
                    case 'Z':
                        yol.CloseFigure();
                        konum = baslangic;
                        komut = 'L'; // Z'den sonra yanlışlıkla sayı gelirse sonsuz döngüye girmesin
                        break;
                    default:
                        i++; // tanınmayan parça: atla
                        break;
                }
            }
            return yol;
        }

        /// <summary>Adı verilen ikonu döndürür. İkon yoksa veya oluşturulamazsa null döner (uygulama ikonsuz devam eder).</summary>
        public static SvgImage? Getir(string ad)
        {
            if (onbellek.TryGetValue(ad, out var hazir))
                return hazir;

            SvgImage? ikon = null;
            if (cizimler.TryGetValue(ad, out var cizim))
            {
                try
                {
                    var svg = new StringBuilder(
                        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">");
                    foreach (string parca in cizim.Yol.Split('|'))
                        svg.Append($"<path fill=\"{cizim.Renk}\" fill-rule=\"evenodd\" d=\"{parca}\" />");
                    svg.Append("</svg>");
                    using var akis = new MemoryStream(Encoding.UTF8.GetBytes(svg.ToString()));
                    ikon = SvgImage.FromStream(akis);
                }
                catch
                {
                    ikon = null;
                }
            }

            onbellek[ad] = ikon;
            return ikon;
        }
    }
}
