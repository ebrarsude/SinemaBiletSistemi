using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Satın alma sonunda gösterilen bilet: solda film ve seans bilgileri, sağda yırtılabilir koçan,
    /// koltuk numarası ve bilet kodundan üretilen barkod çizgileri.
    /// </summary>
    [DesignerCategory("")]
    public class BiletGorseli : Control
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public BiletSatiri? Bilet { get; set; }

        public BiletGorseli()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(520, 170);
            Margin = new Padding(8);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Bilet == null)
                return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            var r = new RectangleF(4, 4, Width - 10, Height - 12);
            float kocanX = r.Right - 150;

            // Bilet şekli: köşeler yuvarlak, koçan çizgisinin üstünde ve altında yarım daire çentik
            using var sekil = Tema.Yuvarlak(r, 12);
            using var bolge = new Region(sekil);
            using (var centikler = new GraphicsPath())
            {
                centikler.AddEllipse(kocanX - 10, r.Top - 10, 20, 20);
                centikler.AddEllipse(kocanX - 10, r.Bottom - 10, 20, 20);
                bolge.Exclude(centikler);
            }

            g.TranslateTransform(2, 4);
            using (var golge = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
                g.FillRegion(golge, bolge);
            g.ResetTransform();

            using (var zemin = new LinearGradientBrush(r, Color.White, Color.FromArgb(248, 246, 252), 0f))
                g.FillRegion(zemin, bolge);

            // Sol renkli şerit
            var eski = g.Clip;
            g.SetClip(bolge, CombineMode.Intersect);
            using (var serit = new LinearGradientBrush(new RectangleF(r.X, r.Y, 10, r.Height), Tema.Vurgu, Tema.Mor, 90f))
                g.FillRectangle(serit, r.X, r.Y, 10, r.Height);
            g.Clip = eski;

            // Koçan ayırma çizgisi
            using (var kesik = new Pen(Color.FromArgb(200, 200, 210), 1.5f) { DashStyle = DashStyle.Dash })
                g.DrawLine(kesik, kocanX, r.Top + 12, kocanX, r.Bottom - 12);

            using var etiket = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            using var filmFont = new Font("Segoe UI Semibold", 15f);
            using var deger = new Font("Segoe UI Semibold", 10f);
            using var koltukFont = new Font("Segoe UI", 26f, FontStyle.Bold);
            using var koduFont = new Font("Consolas", 7.5f);
            using var gri = new SolidBrush(Color.FromArgb(140, 145, 160));
            using var koyu = new SolidBrush(Color.FromArgb(32, 34, 46));
            using var vurgu = new SolidBrush(Tema.Vurgu);
            var tekSatir = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            float x = r.X + 26;
            g.DrawString("SİNEMA BİLETİ", etiket, vurgu, x, r.Y + 14);
            g.DrawString(Bilet.FilmAdi, filmFont, koyu, new RectangleF(x, r.Y + 30, kocanX - x - 14, 30), tekSatir);

            float y = r.Y + 74;
            float sutun = (kocanX - x - 14) / 3f;
            Alan(g, "TARİH", Bilet.SeansZamani.ToString("dd MMM yyyy"), x, y, sutun);
            Alan(g, "SAAT", Bilet.SeansZamani.ToString("HH:mm"), x + sutun, y, sutun);
            Alan(g, "SALON", Bilet.SalonAdi, x + 2 * sutun, y, sutun);
            y += 42;
            Alan(g, "BİLET TÜRÜ", Bilet.TurAdi, x, y, sutun);
            Alan(g, "ÜCRET", Bilet.OdenenTutar.ToString("c2"), x + sutun, y, sutun);
            Alan(g, "SAHİBİ", Bilet.MusteriAdi, x + 2 * sutun, y, sutun);

            // Koçan
            var kocan = new RectangleF(kocanX + 10, r.Y + 12, r.Right - kocanX - 22, r.Height - 24);
            var orta = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("KOLTUK", etiket, gri, new RectangleF(kocan.X, kocan.Y + 2, kocan.Width, 14), orta);
            g.DrawString(Bilet.KoltukKodu, koltukFont, vurgu, new RectangleF(kocan.X, kocan.Y + 14, kocan.Width, 46), orta);

            // Bilet kodundan türetilen barkod çizgileri (her kodun deseni farklıdır)
            float barkodY = kocan.Y + 66, barkodH = 40;
            float bx = kocan.X + 8;
            using (var siyah = new SolidBrush(Color.FromArgb(30, 30, 40)))
            {
                int tohum = 17;
                foreach (char c in Bilet.BiletKodu)
                    tohum = unchecked(tohum * 31 + c);
                var rastgele = new Random(tohum);
                while (bx < kocan.Right - 10)
                {
                    float kalinlik = rastgele.Next(1, 4);
                    g.FillRectangle(siyah, bx, barkodY, kalinlik, barkodH);
                    bx += kalinlik + rastgele.Next(1, 3);
                }
            }
            g.DrawString(Bilet.BiletKodu, koduFont, gri, new RectangleF(kocan.X, barkodY + barkodH + 4, kocan.Width, 14), orta);

            void Alan(Graphics gr, string baslik, string metin, float ax, float ay, float aw)
            {
                gr.DrawString(baslik, etiket, gri, ax, ay);
                gr.DrawString(metin, deger, koyu, new RectangleF(ax, ay + 14, aw - 6, 20), tekSatir);
            }
        }
    }
}
