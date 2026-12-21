using System.Drawing.Drawing2D;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// Uygulamanın adı ve sloganı. Ad değiştirilmek istenirse yalnızca burası değiştirilir;
    /// pencere başlıkları, giriş ekranı ve kiosk başlığı bu değerleri kullanır.
    /// </summary>
    public static class Marka
    {
        public const string Ad = "SinePerde";
        public const string Slogan = "Sinema bilet satış ve koltuk takip otomasyonu";
        public const string Surum = "1.0";

        /// <summary>
        /// Uygulama logosu: kırmızı daire içinde çentikli bilet. Giriş ekranı ve açılış ekranı ortak kullanır.
        /// </summary>
        /// <param name="merkez">Logonun merkezi.</param>
        /// <param name="olcek">1 = 64 piksel çaplı logo.</param>
        public static void LogoCiz(Graphics g, PointF merkez, float olcek = 1f)
        {
            var durum = g.Save();
            g.TranslateTransform(merkez.X, merkez.Y);
            g.ScaleTransform(olcek, olcek);

            var daire = new RectangleF(-32, -32, 64, 64);
            using (var logoFirca = new LinearGradientBrush(daire, Color.FromArgb(240, 70, 90), Color.FromArgb(160, 30, 60), 45f))
                g.FillEllipse(logoFirca, daire);
            using (var halka = new Pen(Color.FromArgb(90, 255, 255, 255), 2f))
                g.DrawEllipse(halka, RectangleF.Inflate(daire, 5, 5));

            var bilet = new RectangleF(-18, -12, 36, 24);
            using (var biletYolu = new GraphicsPath())
            {
                biletYolu.AddRectangle(bilet);
                biletYolu.AddEllipse(bilet.Left - 5, bilet.Top + 7, 10, 10);
                biletYolu.AddEllipse(bilet.Right - 5, bilet.Top + 7, 10, 10);
                biletYolu.FillMode = FillMode.Alternate;
                using var beyaz = new SolidBrush(Color.White);
                g.FillPath(beyaz, biletYolu);
            }
            using (var kesik = new Pen(Color.FromArgb(200, 30, 60), 1.6f) { DashStyle = DashStyle.Dash })
                g.DrawLine(kesik, 4, bilet.Top + 3, 4, bilet.Bottom - 3);

            g.Restore(durum);
        }
    }
}
