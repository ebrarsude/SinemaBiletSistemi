using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Yönetim ekranlarının başlık bandı: renk geçişli zemin, ikon, başlık ve kısa açıklama.
    /// Bütün modüller aynı bandı kullandığı için uygulama baştan sona tutarlı görünür.
    /// </summary>
    [DesignerCategory("")]
    public class ModulBandi : Control
    {
        private readonly string baslik;
        private readonly string aciklama;
        private readonly string? ikon;

        public ModulBandi(string baslik, string aciklama, string? ikon)
        {
            this.baslik = baslik;
            this.aciklama = aciklama;
            this.ikon = ikon;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 78;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            var bant = new RectangleF(0, 2, Width - 1, Height - 8);
            if (bant.Width < 40) return;

            using var yol = Tema.Yuvarlak(bant, 12);
            using (var zemin = new LinearGradientBrush(bant, Tema.Gece, Tema.VurguKoyu, 0f))
            {
                zemin.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Tema.Gece, Tema.Mor, Tema.VurguKoyu },
                    Positions = new[] { 0f, 0.6f, 1f }
                };
                g.FillPath(zemin, yol);
            }

            // Sağ tarafta süs halkaları
            var eski = g.Clip;
            g.SetClip(yol, CombineMode.Intersect);
            using (var halka = new Pen(Color.FromArgb(34, 255, 255, 255), 2f))
            {
                g.DrawEllipse(halka, bant.Right - 220, bant.Top - 90, 240, 240);
                g.DrawEllipse(halka, bant.Right - 140, bant.Top - 40, 200, 200);
            }
            Tema.IsikHalkasi(g, new PointF(bant.Right - 120, bant.Top + 10), 150, Color.White, 22);
            g.Clip = eski;

            // İkon (yarı saydam daire içinde)
            float x = bant.X + 18;
            if (ikon != null)
            {
                var daire = new RectangleF(x, bant.Y + (bant.Height - 46) / 2, 46, 46);
                using (var dolgu = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                    g.FillEllipse(dolgu, daire);
                Ikonlar.Ciz(g, ikon, RectangleF.Inflate(daire, -11, -11), Color.White);
                x = daire.Right + 14;
            }

            var tekSatir = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            using var baslikFont = new Font("Segoe UI Semibold", 16f);
            using var aciklamaFont = new Font("Segoe UI", 9.5f);
            using var beyaz = new SolidBrush(Color.White);
            using var soluk = new SolidBrush(Color.FromArgb(205, 255, 255, 255));
            float genislik = bant.Right - x - 20;
            g.DrawString(baslik, baslikFont, beyaz, new RectangleF(x, bant.Y + 9, genislik, 32), tekSatir);
            g.DrawString(aciklama, aciklamaFont, soluk, new RectangleF(x + 1, bant.Y + 41, genislik, 22), tekSatir);
        }
    }
}
