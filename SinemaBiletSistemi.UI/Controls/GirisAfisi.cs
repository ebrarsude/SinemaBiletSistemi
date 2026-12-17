using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Giriş ekranının sol tarafındaki sinema salonu temalı afiş.
    /// Üstte ışık saçan perde, ortada uygulama adı, altta perspektifli koltuk sıraları çizilir.
    /// Tamamen kodla çizildiği için hiçbir resim dosyasına ihtiyaç duymaz.
    /// </summary>
    [DesignerCategory("")]
    public class GirisAfisi : Control
    {
        private static readonly Color UstRenk = Color.FromArgb(22, 20, 44);
        private static readonly Color AltRenk = Color.FromArgb(96, 20, 44);
        private static readonly Color BosKoltuk = Color.FromArgb(78, 70, 120);
        private static readonly Color DoluKoltuk = Color.FromArgb(205, 52, 72);
        private static readonly Color SeciliKoltuk = Color.FromArgb(46, 170, 100);

        public GirisAfisi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            var alan = ClientRectangle;
            if (alan.Width <= 0 || alan.Height <= 0)
                return;

            // Arka plan: koyu mordan bordoya geçiş
            using (var arka = new LinearGradientBrush(alan, UstRenk, AltRenk, 65f))
                g.FillRectangle(arka, alan);

            PerdeCiz(g, alan);
            BaslikCiz(g, alan);
            KoltuklariCiz(g, alan);

            using var altYaziFont = new Font("Segoe UI", 8.5f);
            using var altYaziFirca = new SolidBrush(Color.FromArgb(150, 255, 255, 255));
            var ortala = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("NTP Dönem Projesi  ·  Ebrar Sude Yıldırım", altYaziFont, altYaziFirca,
                new RectangleF(0, alan.Height - 30, alan.Width, 20), ortala);
        }

        /// <summary>Üstte kavisli beyaz perde ve aşağı doğru sönen ışık huzmesi.</summary>
        private static void PerdeCiz(Graphics g, Rectangle alan)
        {
            float kenar = alan.Width * 0.12f;
            var perde = new RectangleF(kenar, 34, alan.Width - 2 * kenar, 46);

            // Işık huzmesi (perdeden izleyicilere doğru)
            using (var huzme = new GraphicsPath())
            {
                huzme.AddPolygon(new[]
                {
                    new PointF(perde.Left + 10, perde.Top + 14),
                    new PointF(perde.Right - 10, perde.Top + 14),
                    new PointF(alan.Width + 40, alan.Height * 0.78f),
                    new PointF(-40, alan.Height * 0.78f)
                });
                using var huzmeFirca = new LinearGradientBrush(
                    new RectangleF(0, perde.Top, alan.Width, alan.Height * 0.78f - perde.Top),
                    Color.FromArgb(46, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f);
                g.FillPath(huzmeFirca, huzme);
            }

            // Perdenin kendisi: hafif kavisli parlak çizgi
            using var parlama = new Pen(Color.FromArgb(60, 255, 255, 255), 12f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var cizgi = new Pen(Color.FromArgb(235, 255, 255, 255), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(parlama, perde, 200, 140);
            g.DrawArc(cizgi, perde, 200, 140);

            using var perdeFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            using var perdeFirca = new SolidBrush(Color.FromArgb(130, 255, 255, 255));
            g.DrawString("P E R D E", perdeFont, perdeFirca,
                new RectangleF(0, perde.Top + 26, alan.Width, 16), new StringFormat { Alignment = StringAlignment.Center });
        }

        /// <summary>Logo (bilet simgesi), uygulama adı ve kısa açıklama.</summary>
        private static void BaslikCiz(Graphics g, Rectangle alan)
        {
            float ortaX = alan.Width / 2f;
            float logoY = alan.Height * 0.27f;

            // Yuvarlak logo zemini
            var daire = new RectangleF(ortaX - 32, logoY, 64, 64);
            using (var logoFirca = new LinearGradientBrush(daire, Color.FromArgb(240, 70, 90), Color.FromArgb(160, 30, 60), 45f))
                g.FillEllipse(logoFirca, daire);
            using (var halka = new Pen(Color.FromArgb(90, 255, 255, 255), 2f))
                g.DrawEllipse(halka, RectangleF.Inflate(daire, 5, 5));

            // Logonun içinde bilet şekli (iki yanında yarım daire çentikler)
            var bilet = new RectangleF(ortaX - 18, logoY + 20, 36, 24);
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
                g.DrawLine(kesik, ortaX + 4, bilet.Top + 3, ortaX + 4, bilet.Bottom - 3);

            var ortala = new StringFormat { Alignment = StringAlignment.Center };
            using var baslikFont = new Font("Segoe UI Semibold", 21f);
            using var altFont = new Font("Segoe UI", 10.5f);
            using var beyazFirca = new SolidBrush(Color.White);
            using var soluk = new SolidBrush(Color.FromArgb(190, 255, 255, 255));

            float yaziY = logoY + 84;
            g.DrawString("Sinema Bilet Sistemi", baslikFont, beyazFirca, new RectangleF(0, yaziY, alan.Width, 40), ortala);
            g.DrawString("Bilet satış ve koltuk takip otomasyonu", altFont, soluk, new RectangleF(0, yaziY + 42, alan.Width, 24), ortala);
        }

        /// <summary>
        /// Alta doğru büyüyen koltuk sıraları (perspektif). Bazı koltuklar dolu (kırmızı),
        /// bazıları seçili (yeşil) gösterilerek uygulamadaki koltuk haritası hatırlatılır.
        /// </summary>
        private static void KoltuklariCiz(Graphics g, Rectangle alan)
        {
            const int siraSayisi = 5;
            float y = alan.Height * 0.62f;

            // Hangi koltukların dolu / seçili çizileceği (sabit desen)
            int[][] dolu = { new[] { 2, 3 }, new[] { 5, 6, 9 }, new[] { 1, 4, 5 }, new[] { 7, 8 }, new[] { 2, 10 } };
            int[][] secili = { System.Array.Empty<int>(), System.Array.Empty<int>(), new[] { 7, 8 }, System.Array.Empty<int>(), System.Array.Empty<int>() };

            for (int sira = 0; sira < siraSayisi; sira++)
            {
                int koltukSayisi = 9 + sira;
                float olcek = 0.7f + sira * 0.1f;
                float koltukG = 22 * olcek;
                float koltukY = 18 * olcek;
                float bosluk = 6 * olcek;
                float toplam = koltukSayisi * koltukG + (koltukSayisi - 1) * bosluk;
                float x = (alan.Width - toplam) / 2f;
                int saydamlik = 120 + sira * 30;

                for (int k = 0; k < koltukSayisi; k++)
                {
                    Color renk = secili[sira].Contains(k) ? SeciliKoltuk
                               : dolu[sira].Contains(k) ? DoluKoltuk
                               : BosKoltuk;
                    var r = new RectangleF(x + k * (koltukG + bosluk), y, koltukG, koltukY);

                    using var yol = Yuvarlak(r, 4 * olcek);
                    using var firca = new SolidBrush(Color.FromArgb(Math.Min(255, saydamlik), renk));
                    g.FillPath(firca, yol);

                    // Koltuğun sırtı (üstte ince açık şerit)
                    using var sirt = new SolidBrush(Color.FromArgb(Math.Min(255, saydamlik) / 2, Color.White));
                    g.FillRectangle(sirt, r.X + 3, r.Y + 2, r.Width - 6, 2.2f * olcek);
                }

                y += koltukY + 10 * olcek;
            }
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
