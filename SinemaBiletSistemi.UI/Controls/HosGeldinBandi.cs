using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Ana sayfanın en üstündeki renkli karşılama bandı.
    /// Solda saate göre selamlama ve günün özeti, sağda sıradaki seans kutusu ve
    /// tıklanabilir "Bilet Sat" düğmesi bulunur.
    /// </summary>
    [DesignerCategory("")]
    public class HosGeldinBandi : Control
    {
        private RectangleF dugmeAlani;
        private bool dugmeUzerinde;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Selam { get; set; } = "";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string AltYazi { get; set; } = "";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SeansSatiri? SiradakiSeans { get; set; }

        /// <summary>"Bilet Sat" düğmesine tıklanınca tetiklenir.</summary>
        public event EventHandler? BiletSatTiklandi;

        public HosGeldinBandi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw
                     | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 150;
            Margin = new Padding(6);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool uzerinde = dugmeAlani.Contains(e.Location);
            if (uzerinde != dugmeUzerinde)
            {
                dugmeUzerinde = uzerinde;
                Cursor = uzerinde ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (dugmeUzerinde)
            {
                dugmeUzerinde = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && dugmeAlani.Contains(e.Location))
                BiletSatTiklandi?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            var bant = new RectangleF(6, 4, Width - 13, Height - 9);
            if (bant.Width < 50 || bant.Height < 50)
                return;

            using var bantYolu = Tema.Yuvarlak(bant, 14);
            using (var zemin = new LinearGradientBrush(bant, Tema.Gece, Tema.VurguKoyu, 0f))
            {
                var karisim = new ColorBlend
                {
                    Colors = new[] { Tema.Gece, Tema.Mor, Tema.VurguKoyu },
                    Positions = new[] { 0f, 0.55f, 1f }
                };
                zemin.InterpolationColors = karisim;
                g.FillPath(zemin, bantYolu);
            }

            // Dekoratif halkalar ve perde ışığı
            var eskiKirpma = g.Clip;
            g.SetClip(bantYolu, CombineMode.Intersect);
            using (var isik = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
            {
                g.FillEllipse(isik, bant.Right - 360, bant.Top - 160, 340, 340);
                g.FillEllipse(isik, bant.Left + bant.Width * 0.35f, bant.Bottom - 50, 220, 220);
            }
            using (var halka = new Pen(Color.FromArgb(30, 255, 255, 255), 2f))
                g.DrawEllipse(halka, bant.Right - 250, bant.Top - 90, 300, 300);
            g.Clip = eskiKirpma;

            // ---- Sol: selamlama ----
            float solX = bant.X + 28;
            bool dar = bant.Width < 760;
            float sagKutuGenisligi = dar ? 0 : 330;
            float yaziGenisligi = bant.Width - 56 - sagKutuGenisligi;

            using var buyukFont = new Font("Segoe UI Semibold", dar ? 17f : 20f);
            using var altFont = new Font("Segoe UI", 10f);
            using var beyaz = new SolidBrush(Color.White);
            using var soluk = new SolidBrush(Color.FromArgb(205, 255, 255, 255));
            var tekSatir = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            g.DrawString(Selam, buyukFont, beyaz, new RectangleF(solX, bant.Y + 26, yaziGenisligi, 40), tekSatir);
            g.DrawString(AltYazi, altFont, soluk, new RectangleF(solX, bant.Y + 68, yaziGenisligi, 44),
                new StringFormat { Trimming = StringTrimming.EllipsisWord });

            // ---- Bilet Sat düğmesi ----
            using var dugmeFont = new Font("Segoe UI Semibold", 10.5f);
            const string dugmeMetni = "Bilet Sat  →";
            var dugmeBoyut = g.MeasureString(dugmeMetni, dugmeFont);
            dugmeAlani = new RectangleF(solX, bant.Bottom - 48, dugmeBoyut.Width + 30, 34);

            using (var dugmeYolu = Tema.Yuvarlak(dugmeAlani, 17))
            using (var dugmeFirca = new SolidBrush(dugmeUzerinde ? Color.White : Color.FromArgb(235, 255, 255, 255)))
                g.FillPath(dugmeFirca, dugmeYolu);
            using (var dugmeYazi = new SolidBrush(Tema.VurguKoyu))
                g.DrawString(dugmeMetni, dugmeFont, dugmeYazi, dugmeAlani.X + 15, dugmeAlani.Y + (34 - dugmeBoyut.Height) / 2);

            // ---- Sağ: sıradaki seans kutusu ----
            if (dar)
                return;

            var kutu = new RectangleF(bant.Right - sagKutuGenisligi - 20, bant.Y + 18, sagKutuGenisligi, bant.Height - 36);
            using (var kutuYolu = Tema.Yuvarlak(kutu, 12))
            using (var cam = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
            using (var camKenar = new Pen(Color.FromArgb(60, 255, 255, 255)))
            {
                g.FillPath(cam, kutuYolu);
                g.DrawPath(camKenar, kutuYolu);
            }

            using var etiketFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            using var filmFont = new Font("Segoe UI Semibold", 13f);
            using var bilgiFont = new Font("Segoe UI", 9.5f);
            float kx = kutu.X + 18;
            float kg = kutu.Width - 36;

            g.DrawString("SIRADAKİ SEANS", etiketFont, soluk, kx, kutu.Y + 12);

            if (SiradakiSeans == null)
            {
                g.DrawString("Bugün için satışa açık seans kalmadı.", bilgiFont, beyaz,
                    new RectangleF(kx, kutu.Y + 40, kg, 40));
                return;
            }

            var s = SiradakiSeans;
            g.DrawString(s.FilmAdi, filmFont, beyaz, new RectangleF(kx, kutu.Y + 30, kg, 26), tekSatir);
            g.DrawString($"{s.Baslangic:HH:mm}  ·  {s.SalonAdi}  ·  {s.Bos} boş koltuk", bilgiFont, soluk,
                new RectangleF(kx, kutu.Y + 58, kg, 20), tekSatir);

            // Doluluk çubuğu
            var cubuk = new RectangleF(kx, kutu.Bottom - 24, kg - 44, 8);
            using (var cubukYolu = Tema.Yuvarlak(cubuk, 4))
            using (var cubukZemin = new SolidBrush(Color.FromArgb(60, 255, 255, 255)))
                g.FillPath(cubukZemin, cubukYolu);
            float oran = Math.Clamp(s.DolulukYuzde / 100f, 0f, 1f);
            if (oran > 0)
            {
                var dolu = new RectangleF(cubuk.X, cubuk.Y, Math.Max(8, cubuk.Width * oran), cubuk.Height);
                Color renk = oran >= 0.85f ? Color.FromArgb(255, 120, 120)
                           : oran >= 0.5f ? Color.FromArgb(255, 200, 90)
                           : Color.FromArgb(120, 230, 160);
                using var doluYolu = Tema.Yuvarlak(dolu, 4);
                using var doluFirca = new SolidBrush(renk);
                g.FillPath(doluFirca, doluYolu);
            }
            g.DrawString($"%{s.DolulukYuzde}", bilgiFont, beyaz, cubuk.Right + 8, cubuk.Y - 7);
        }
    }
}
