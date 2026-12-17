using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Ana sayfadaki vizyon filmi kartı: üstte kodla çizilmiş afiş, altta süre, tür ve
    /// sıradaki seans bilgisi. Fare üzerine gelince kart hafifçe yükselir ve kenarı renklenir.
    /// </summary>
    [DesignerCategory("")]
    public class FilmAfisiKarti : Control
    {
        public const int KartGenisligi = 176;
        public const int KartYuksekligi = 292;

        private bool uzerinde;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public VizyonFilmi? Film { get; set; }

        public FilmAfisiKarti()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(KartGenisligi, KartYuksekligi);
            Margin = new Padding(6, 4, 10, 4);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            uzerinde = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            uzerinde = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Film == null)
                return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // Üzerine gelince 3 piksel yukarı kalkar
            float kayma = uzerinde ? 0 : 3;
            var kart = new RectangleF(3, 2 + kayma, Width - 7, Height - 8);

            // Gölge
            using (var golgeYolu = Tema.Yuvarlak(new RectangleF(kart.X + 1, kart.Y + 3, kart.Width, kart.Height), 12))
            using (var golge = new SolidBrush(Color.FromArgb(uzerinde ? 46 : 22, 0, 0, 0)))
                g.FillPath(golge, golgeYolu);

            using (var kartYolu = Tema.Yuvarlak(kart, 12))
            {
                using var beyaz = new SolidBrush(Color.White);
                g.FillPath(beyaz, kartYolu);
                using var kenar = new Pen(uzerinde ? Tema.Vurgu : Color.FromArgb(226, 228, 236), uzerinde ? 2f : 1f);
                g.DrawPath(kenar, kartYolu);
            }

            // Afiş
            var afis = new RectangleF(kart.X + 6, kart.Y + 6, kart.Width - 12, 196);
            Tema.AfisCiz(g, afis, Film.Ad, Film.Tur, Film.Puan, Film.YasSiniri, 1f, 9f);

            // Alt bilgiler
            float x = kart.X + 10;
            float y = afis.Bottom + 8;
            float genislik = kart.Width - 20;
            var tekSatir = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            using var turFont = new Font("Segoe UI Semibold", 9f);
            using var bilgiFont = new Font("Segoe UI", 8.5f);
            using var koyu = new SolidBrush(Color.FromArgb(40, 44, 56));
            using var gri = new SolidBrush(Color.FromArgb(120, 126, 140));

            g.DrawString($"{Film.TurAdi}  ·  {Film.SureMetni}", turFont, koyu, new RectangleF(x, y, genislik, 18), tekSatir);
            y += 22;

            // Sıradaki seans: varsa vurgulu "rozet", yoksa gri yazı
            if (Film.SiradakiSeans.HasValue)
            {
                string saat = Film.SiradakiSeans.Value.ToString("HH:mm");
                using var rozetFont = new Font("Segoe UI Semibold", 8.5f);
                var boyut = g.MeasureString(saat, rozetFont);
                var rozet = new RectangleF(x, y, boyut.Width + 12, 20);
                using (var rozetYolu = Tema.Yuvarlak(rozet, 10))
                using (var rozetFirca = new SolidBrush(uzerinde ? Tema.Vurgu : Color.FromArgb(232, 240, 252)))
                    g.FillPath(rozetFirca, rozetYolu);
                using (var rozetYazi = new SolidBrush(uzerinde ? Color.White : Color.FromArgb(36, 100, 200)))
                    g.DrawString(saat, rozetFont, rozetYazi, rozet.X + 6, rozet.Y + 2);

                g.DrawString($"bugün {Film.BugunkuSeans} seans", bilgiFont, gri,
                    new RectangleF(rozet.Right + 6, y + 2, genislik - rozet.Width - 6, 18), tekSatir);
            }
            else
            {
                g.DrawString(Film.SeansMetni, bilgiFont, gri, new RectangleF(x, y + 2, genislik, 18), tekSatir);
            }
        }
    }
}
