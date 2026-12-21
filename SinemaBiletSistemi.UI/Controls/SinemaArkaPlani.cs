using System.ComponentModel;
using System.Drawing.Drawing2D;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Sinema salonu havası veren arka plan: koyu zemin üzerinde mor ve bordo ışık halkaları,
    /// projektörden süzülen ince ışık huzmesi ve alt kenarda soluk film şeridi.
    /// İçine konan saydam paneller bu arka planın üzerinde görünür.
    /// Çizim bir kez resme dönüştürülüp saklanır; yalnızca boyut ya da tema değişince yeniden çizilir.
    /// </summary>
    [DesignerCategory("")]
    public class SinemaArkaPlani : Panel
    {
        private Bitmap? onbellek;
        private bool onbellekKoyu;

        public SinemaArkaPlani()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        /// <summary>Tema açık olsa bile koyu çizilsin mi (açılış ekranı için).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ZorlaKoyu { get; set; }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            bool koyu = ZorlaKoyu || Tema.Koyu;
            if (onbellek == null || onbellek.Size != ClientSize || onbellekKoyu != koyu)
            {
                onbellek?.Dispose();
                onbellek = new Bitmap(ClientSize.Width, ClientSize.Height);
                onbellekKoyu = koyu;
                using var g = Graphics.FromImage(onbellek);
                Ciz(g, new Rectangle(Point.Empty, ClientSize), koyu);
            }
            e.Graphics.DrawImageUnscaled(onbellek, 0, 0);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Invalidate(true);
        }

        private static void Ciz(Graphics g, Rectangle r, bool koyu)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Zemin
            using (var zemin = new LinearGradientBrush(r,
                       koyu ? Color.FromArgb(17, 16, 28) : Color.FromArgb(246, 244, 252),
                       koyu ? Color.FromArgb(30, 22, 42) : Color.FromArgb(236, 238, 248), 60f))
                g.FillRectangle(zemin, r);

            // Işık halkaları
            int a = koyu ? 1 : 0;
            Tema.IsikHalkasi(g, new PointF(r.Width * 0.10f, r.Height * 0.05f), Math.Max(r.Width, r.Height) * 0.45f, Tema.Mor, koyu ? 95 : 40);
            Tema.IsikHalkasi(g, new PointF(r.Width * 0.95f, r.Height * 0.95f), Math.Max(r.Width, r.Height) * 0.42f, Tema.Vurgu, koyu ? 70 : 30);
            Tema.IsikHalkasi(g, new PointF(r.Width * 0.70f, r.Height * 0.25f), Math.Max(r.Width, r.Height) * 0.25f, Color.FromArgb(46, 110, 220), koyu ? 40 : 18);

            // Projektörden gelen ince ışık huzmesi
            using (var huzme = new GraphicsPath())
            {
                huzme.AddPolygon(new[]
                {
                    new PointF(r.Width * 0.62f, 0), new PointF(r.Width * 0.70f, 0),
                    new PointF(r.Width * 0.45f, r.Height), new PointF(r.Width * 0.18f, r.Height)
                });
                using var isik = new LinearGradientBrush(new RectangleF(0, 0, r.Width, r.Height + 1),
                    Color.FromArgb(koyu ? 22 : 30, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f);
                g.FillPath(isik, huzme);
            }

            // Toz zerrecikleri (huzme içinde, sabit desen)
            var rastgele = new Random(7);
            using (var toz = new SolidBrush(Color.FromArgb(koyu ? 40 : 0, 255, 255, 255)))
            {
                for (int i = 0; i < 70 * a; i++)
                {
                    float t = (float)rastgele.NextDouble();
                    float y = t * r.Height;
                    float solX = r.Width * (0.62f - 0.44f * t), sagX = r.Width * (0.70f - 0.25f * t);
                    float x = solX + (float)rastgele.NextDouble() * (sagX - solX);
                    float boy = 1f + (float)rastgele.NextDouble() * 1.6f;
                    g.FillEllipse(toz, x, y, boy, boy);
                }
            }

            // Alt kenarda soluk film şeridi
            float seritY = r.Height - 26;
            using (var serit = new SolidBrush(Color.FromArgb(koyu ? 18 : 10, 255, 255, 255)))
                g.FillRectangle(serit, 0, seritY, r.Width, 20);
            using (var delik = new SolidBrush(koyu ? Color.FromArgb(70, 0, 0, 0) : Color.FromArgb(25, 0, 0, 0)))
                for (float x = 8; x < r.Width; x += 22)
                {
                    g.FillRectangle(delik, x, seritY + 3, 10, 5);
                    g.FillRectangle(delik, x, seritY + 12, 10, 5);
                }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                onbellek?.Dispose();
            base.Dispose(disposing);
        }
    }
}
