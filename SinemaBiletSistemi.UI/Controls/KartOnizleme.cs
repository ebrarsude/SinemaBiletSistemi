using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SinemaBiletSistemi.Business.Odeme;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Ödeme ekranında, yazılan kart bilgilerini canlı gösteren kredi kartı çizimi.
    /// Kart numarası yazıldıkça markası (Visa, Mastercard...) ve rengi değişir.
    /// </summary>
    [DesignerCategory("")]
    public class KartOnizleme : Control
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Numara { get; set; } = "";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Sahip { get; set; } = "";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SonKullanma { get; set; } = "";

        public KartOnizleme()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(340, 200);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            float genislik = Math.Min(Width - 8, (Height - 8) * 1.586f);
            float yukseklik = genislik / 1.586f;
            var kart = new RectangleF((Width - genislik) / 2, (Height - yukseklik) / 2, genislik, yukseklik);
            float o = genislik / 340f;

            string rakamlar = SimuleOdemeServisi.SadeceRakam(Numara);
            string marka = rakamlar.Length > 0 ? SimuleOdemeServisi.Marka(rakamlar) : "";
            (Color ust, Color alt) = marka switch
            {
                "Visa" => (Color.FromArgb(30, 60, 160), Color.FromArgb(20, 140, 200)),
                "Mastercard" => (Color.FromArgb(40, 40, 50), Color.FromArgb(120, 40, 60)),
                "American Express" => (Color.FromArgb(30, 110, 140), Color.FromArgb(60, 170, 170)),
                "Troy" => (Color.FromArgb(20, 120, 90), Color.FromArgb(40, 170, 120)),
                _ => (Tema.Gece, Tema.Mor)
            };

            using (var golgeYolu = Tema.Yuvarlak(new RectangleF(kart.X + 2, kart.Y + 5, kart.Width, kart.Height), 16 * o))
            using (var golge = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                g.FillPath(golge, golgeYolu);

            using var kartYolu = Tema.Yuvarlak(kart, 16 * o);
            using (var zemin = new LinearGradientBrush(kart, ust, alt, 35f))
                g.FillPath(zemin, kartYolu);

            var eski = g.Clip;
            g.SetClip(kartYolu, CombineMode.Intersect);
            using (var isik = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
            {
                g.FillEllipse(isik, kart.Right - 180 * o, kart.Top - 120 * o, 260 * o, 260 * o);
                g.FillEllipse(isik, kart.Left - 60 * o, kart.Bottom - 90 * o, 200 * o, 200 * o);
            }
            g.Clip = eski;

            // Çip
            var cip = new RectangleF(kart.X + 26 * o, kart.Y + 58 * o, 42 * o, 32 * o);
            using (var cipYolu = Tema.Yuvarlak(cip, 6 * o))
            using (var cipFirca = new LinearGradientBrush(cip, Color.FromArgb(240, 210, 120), Color.FromArgb(190, 150, 60), 45f))
                g.FillPath(cipFirca, cipYolu);

            using var beyaz = new SolidBrush(Color.White);
            using var soluk = new SolidBrush(Color.FromArgb(190, 255, 255, 255));
            using var markaFont = new Font("Segoe UI", 13f * o, FontStyle.Bold | FontStyle.Italic);
            using var numaraFont = new Font("Consolas", 17f * o, FontStyle.Bold);
            using var kucukFont = new Font("Segoe UI", 7f * o);
            using var yaziFont = new Font("Segoe UI Semibold", 10.5f * o);

            g.DrawString(string.IsNullOrEmpty(marka) ? "SİNEMA PAY" : marka.ToUpperInvariant(), markaFont, beyaz,
                new RectangleF(kart.X, kart.Y + 18 * o, kart.Width - 24 * o, 30 * o),
                new StringFormat { Alignment = StringAlignment.Far });

            // Numara: yazılmayan haneler "•" ile gösterilir
            var gosterim = new char[16];
            for (int i = 0; i < 16; i++)
                gosterim[i] = i < rakamlar.Length ? rakamlar[i] : '•';
            string numaraMetni = $"{new string(gosterim, 0, 4)} {new string(gosterim, 4, 4)} {new string(gosterim, 8, 4)} {new string(gosterim, 12, 4)}";
            g.DrawString(numaraMetni, numaraFont, beyaz, kart.X + 26 * o, kart.Y + 104 * o);

            g.DrawString("KART SAHİBİ", kucukFont, soluk, kart.X + 26 * o, kart.Bottom - 50 * o);
            string sahip = string.IsNullOrWhiteSpace(Sahip) ? "AD SOYAD" : Sahip.Trim().ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            g.DrawString(sahip, yaziFont, beyaz, new RectangleF(kart.X + 26 * o, kart.Bottom - 38 * o, kart.Width - 130 * o, 22 * o),
                new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });

            g.DrawString("SON KUL.", kucukFont, soluk, kart.Right - 88 * o, kart.Bottom - 50 * o);
            g.DrawString(string.IsNullOrWhiteSpace(SonKullanma) ? "AA/YY" : SonKullanma, yaziFont, beyaz, kart.Right - 88 * o, kart.Bottom - 38 * o);
        }
    }
}
