using System.ComponentModel;
using System.Drawing.Drawing2D;

using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Ana sayfadaki özet kartı: başlık, büyük değer ve kısa açıklama.
    /// Solda renkli bir şerit bulunur.
    /// </summary>
    [DesignerCategory("")]
    public class KpiKarti : Control
    {
        private string baslik = "";
        private string deger = "";
        private string aciklama = "";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color Vurgu { get; set; } = Color.FromArgb(46, 125, 230);

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Baslik { get => baslik; set { baslik = value; Invalidate(); } }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Deger { get => deger; set { deger = value; Invalidate(); } }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Aciklama { get => aciklama; set { aciklama = value; Invalidate(); } }

        public KpiKarti()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Margin = new Padding(6);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var kart = new RectangleF(1, 1, Width - 3, Height - 3);
            using var yol = Yuvarlak(kart, 10);
            using var dolgu = new SolidBrush(Tema.KartZemini);
            using var kenar = new Pen(Tema.KartKenari);
            g.FillPath(dolgu, yol);

            // Sağ üst köşede kartın renginde yumuşak süs halkaları
            var eskiKirpma = g.Clip;
            g.SetClip(yol, CombineMode.Intersect);
            using (var halka1 = new SolidBrush(Color.FromArgb(Tema.Koyu ? 40 : 26, Vurgu)))
            using (var halka2 = new SolidBrush(Color.FromArgb(Tema.Koyu ? 26 : 16, Vurgu)))
            {
                float cap = Math.Min(kart.Height * 1.1f, 120);
                g.FillEllipse(halka1, kart.Right - cap * 0.62f, kart.Top - cap * 0.42f, cap, cap);
                g.FillEllipse(halka2, kart.Right - cap * 0.95f, kart.Top - cap * 0.2f, cap, cap);
            }
            g.Clip = eskiKirpma;

            g.DrawPath(kenar, yol);

            // Sol renkli şerit
            var serit = new RectangleF(kart.X, kart.Y + 12, 5, kart.Height - 24);
            using (var seritFirca = new SolidBrush(Vurgu))
            using (var seritYol = Yuvarlak(serit, 2.5f))
                g.FillPath(seritFirca, seritYol);

            float x = kart.X + 18;
            using var baslikFont = new Font("Segoe UI", 9.5f);
            using var degerFont = new Font("Segoe UI Semibold", Math.Clamp(Math.Min(Height / 4.2f, Width / 8f), 13f, 24f));
            using var aciklamaFont = new Font("Segoe UI", 8.5f);
            using var griFirca = new SolidBrush(Tema.SolukYazi);
            using var koyuFirca = new SolidBrush(Tema.Yazi);
            using var vurguFirca = new SolidBrush(Vurgu);

            var tekSatir = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            float genislik = kart.Width - 26;

            g.DrawString(Baslik, baslikFont, griFirca, new RectangleF(x, kart.Y + 12, genislik, 20), tekSatir);
            g.DrawString(Deger, degerFont, koyuFirca, new RectangleF(x, kart.Y + 32, genislik, degerFont.Height + 4), tekSatir);
            g.DrawString(Aciklama, aciklamaFont, vurguFirca, new RectangleF(x, kart.Bottom - 26, genislik, 18), tekSatir);
        }

        private static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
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
