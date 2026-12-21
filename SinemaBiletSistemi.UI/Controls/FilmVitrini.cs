using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Müşteri ekranının üstündeki büyük "vitrin": öne çıkan filmi bulanık afiş zemini,
    /// büyük başlık, oyuncular, kısa konu ve "Bilet Al" düğmesiyle gösterir.
    /// Birkaç saniyede bir yumuşak geçişle sıradaki filme kayar; noktalara tıklanarak film seçilebilir.
    /// </summary>
    [DesignerCategory("")]
    public class FilmVitrini : Control
    {
        private const int GecisSuresiMs = 450;
        private const int BeklemeMs = 6500;

        private List<VizyonFilmi> filmler = new();
        private int sira;
        private int oncekiSira = -1;
        private float gecis = 1f;              // 0 → 1: önceki filmden yenisine geçiş
        private DateTime gecisBaslangici;
        private readonly System.Windows.Forms.Timer animasyon = new() { Interval = 16 };
        private readonly System.Windows.Forms.Timer degistirici = new() { Interval = BeklemeMs };
        private RectangleF biletDugmesi;
        private readonly List<RectangleF> noktalar = new();
        private bool dugmeUzerinde;

        /// <summary>"Bilet Al" düğmesine ya da afişe tıklanınca öne çıkan filmle tetiklenir.</summary>
        public event Action<VizyonFilmi>? BiletAlTiklandi;

        public FilmVitrini()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 300;
            Cursor = Cursors.Default;

            animasyon.Tick += (_, _) =>
            {
                gecis = Math.Min(1f, (float)(DateTime.Now - gecisBaslangici).TotalMilliseconds / GecisSuresiMs);
                if (gecis >= 1f)
                    animasyon.Stop();
                Invalidate();
            };
            degistirici.Tick += (_, _) => Goster((sira + 1) % Math.Max(1, filmler.Count));
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<VizyonFilmi> Filmler
        {
            get => filmler;
            set
            {
                filmler = value?.ToList() ?? new();
                sira = 0;
                oncekiSira = -1;
                gecis = 1f;
                degistirici.Enabled = filmler.Count > 1;
                Invalidate();
            }
        }

        private void Goster(int yeniSira)
        {
            if (filmler.Count == 0 || yeniSira == sira)
                return;
            oncekiSira = sira;
            sira = yeniSira;
            gecis = 0f;
            gecisBaslangici = DateTime.Now;
            animasyon.Start();
            // Kullanıcı elle seçtiyse sayaç baştan başlasın
            degistirici.Stop();
            degistirici.Start();
        }

        // ------------------------------------------------------------------
        // Çizim
        // ------------------------------------------------------------------
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            if (r.Width < 200 || filmler.Count == 0)
                return;

            using var sekil = Tema.Yuvarlak(r, 16);
            var eskiKirpma = g.Clip;
            g.SetClip(sekil, CombineMode.Intersect);

            // Önceki film tamamen, yenisi üstüne artan saydamlıkla çizilir (yumuşak geçiş)
            if (gecis < 1f && oncekiSira >= 0 && oncekiSira < filmler.Count)
                FilmCiz(g, r, filmler[oncekiSira], 1f);
            FilmCiz(g, r, filmler[sira], gecis < 1f ? Yumusat(gecis) : 1f);

            NoktalariCiz(g, r);
            g.Clip = eskiKirpma;

            using var kenar = new Pen(Color.FromArgb(60, 255, 255, 255), 1f);
            g.DrawPath(kenar, sekil);
        }

        private static float Yumusat(float t) => t * t * (3 - 2 * t);

        private void FilmCiz(Graphics g, RectangleF r, VizyonFilmi film, float opaklik)
        {
            // Katmanları ayrı bir resme çizip saydamlıkla aktarmak yerine,
            // opaklık 1 değilse önce resme çizilir (geçiş sırasında birkaç kare için).
            if (opaklik < 0.999f)
            {
                using var katman = new Bitmap((int)r.Width + 1, (int)r.Height + 1);
                using (var kg = Graphics.FromImage(katman))
                {
                    kg.SmoothingMode = SmoothingMode.AntiAlias;
                    kg.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    FilmIcerigi(kg, r, film, false);
                }
                using var ozellik = new System.Drawing.Imaging.ImageAttributes();
                ozellik.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = opaklik });
                g.DrawImage(katman, new Rectangle(0, 0, katman.Width, katman.Height),
                    0, 0, katman.Width, katman.Height, GraphicsUnit.Pixel, ozellik);
                return;
            }
            FilmIcerigi(g, r, film, true);
        }

        private void FilmIcerigi(Graphics g, RectangleF r, VizyonFilmi film, bool asil)
        {
            var (turUst, turAlt) = Tema.TurRenkleri(film.Tur);

            // 1) Zemin: bulanık afiş ya da tür renginde geçiş
            var bulanik = Tema.BulanikResim(film.Afis);
            if (bulanik != null)
                Tema.KaplayarakCiz(g, bulanik, r);
            else
                using (var zemin = new LinearGradientBrush(r, turUst, turAlt, 35f))
                    g.FillRectangle(zemin, r);

            // 2) Okunabilirlik için soldan sağa koyulaşan perde
            using (var perde = new LinearGradientBrush(r, Color.FromArgb(235, 12, 10, 22), Color.FromArgb(70, 12, 10, 22), 0f))
                g.FillRectangle(perde, r);
            using (var alt = new LinearGradientBrush(new RectangleF(r.X, r.Bottom - 90, r.Width, 91),
                       Color.FromArgb(0, 0, 0, 0), Color.FromArgb(150, 0, 0, 0), 90f))
                g.FillRectangle(alt, r.X, r.Bottom - 90, r.Width, 90);
            Tema.IsikHalkasi(g, new PointF(r.X + r.Width * 0.12f, r.Y), r.Height * 1.1f, Tema.Vurgu, 55);

            // 3) Sağda afiş (hafif gölgeli)
            float afisY = r.Y + 24, afisH = r.Height - 48, afisW = afisH * 2f / 3f;
            var afisAlani = new RectangleF(r.Right - afisW - 34, afisY, afisW, afisH);
            using (var golge = Tema.Yuvarlak(new RectangleF(afisAlani.X + 6, afisAlani.Y + 10, afisAlani.Width, afisAlani.Height), 12))
            using (var golgeFirca = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                g.FillPath(golgeFirca, golge);
            Tema.AfisCiz(g, afisAlani, film.Ad, film.Tur, film.Puan, film.YasSiniri, 0.9f, 12f, film.Afis);

            // 4) Metinler
            float x = r.X + 36, genislik = afisAlani.X - x - 30, y = r.Y + 28;
            using var beyaz = new SolidBrush(Color.White);
            using var soluk = new SolidBrush(Color.FromArgb(200, 255, 255, 255));
            using var cokSoluk = new SolidBrush(Color.FromArgb(160, 255, 255, 255));
            var sarmali = new StringFormat { Trimming = StringTrimming.EllipsisWord };
            var tekSatir = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            // Rozet
            using (var rozetFont = new Font("Segoe UI Semibold", 8.5f))
            {
                string rozet = film.SiradakiSeans.HasValue ? "BUGÜN VİZYONDA" : "VİZYONDA";
                var boyut = g.MeasureString(rozet, rozetFont);
                var rozetAlani = new RectangleF(x, y, boyut.Width + 18, 24);
                using (var yol = Tema.Yuvarlak(rozetAlani, 12))
                using (var dolgu = new SolidBrush(Tema.Vurgu))
                    g.FillPath(dolgu, yol);
                g.DrawString(rozet, rozetFont, beyaz, rozetAlani.X + 9, rozetAlani.Y + 4);
            }
            y += 34;

            using (var baslikFont = new Font("Segoe UI Semibold", r.Height > 280 ? 28f : 24f))
            {
                g.DrawString(film.Ad, baslikFont, beyaz, new RectangleF(x - 2, y, genislik, 52), tekSatir);
                y += baslikFont.GetHeight(g) + 4;
            }

            using (var bilgiFont = new Font("Segoe UI", 10.5f))
            {
                string bilgi = $"★ {film.Puan:0.0}     {film.TurAdi}     {film.SureMetni}     {film.YasMetni}";
                g.DrawString(bilgi, bilgiFont, soluk, new RectangleF(x, y, genislik, 24), tekSatir);
                y += 28;

                if (!string.IsNullOrWhiteSpace(film.Oyuncular))
                {
                    g.DrawString("Oyuncular: " + film.Oyuncular, bilgiFont, cokSoluk, new RectangleF(x, y, genislik, 22), tekSatir);
                    y += 26;
                }
            }

            float dugmeY = r.Bottom - 70;
            if (!string.IsNullOrWhiteSpace(film.Aciklama))
                using (var konuFont = new Font("Segoe UI", 10f))
                {
                    float yukseklik = Math.Max(0, dugmeY - y - 12);
                    g.DrawString(film.Aciklama, konuFont, soluk, new RectangleF(x, y + 2, Math.Min(genislik, 640), yukseklik), sarmali);
                }

            // 5) "Bilet Al" düğmesi
            var dugme = new RectangleF(x, dugmeY, 170, 44);
            using (var yol = Tema.Yuvarlak(dugme, 22))
            {
                var renk = asil && dugmeUzerinde ? Color.FromArgb(225, 52, 82) : Tema.Vurgu;
                using var dolgu = new LinearGradientBrush(dugme, renk, Tema.VurguKoyu, 90f);
                g.FillPath(dolgu, yol);
            }
            Ikonlar.Ciz(g, Ikonlar.Bilet, new RectangleF(dugme.X + 22, dugme.Y + 12, 20, 20), Color.White);
            using (var dugmeFont = new Font("Segoe UI Semibold", 11f))
                g.DrawString("Bilet Al", dugmeFont, beyaz, dugme.X + 52, dugme.Y + 11);

            if (asil)
                biletDugmesi = dugme;
        }

        private void NoktalariCiz(Graphics g, RectangleF r)
        {
            noktalar.Clear();
            if (filmler.Count < 2)
                return;

            float x = r.X + 36 + 200, y = r.Bottom - 48;
            for (int i = 0; i < filmler.Count; i++)
            {
                bool secili = i == sira;
                var nokta = new RectangleF(x, y, secili ? 24 : 8, 8);
                using (var yol = Tema.Yuvarlak(nokta, 4))
                using (var firca = new SolidBrush(secili ? Color.White : Color.FromArgb(110, 255, 255, 255)))
                    g.FillPath(firca, yol);
                noktalar.Add(RectangleF.Inflate(nokta, 4, 8));
                x = nokta.Right + 10;
            }
        }

        // ------------------------------------------------------------------
        // Fare
        // ------------------------------------------------------------------
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool uzerinde = biletDugmesi.Contains(e.Location);
            bool noktada = noktalar.Any(n => n.Contains(e.Location));
            Cursor = uzerinde || noktada ? Cursors.Hand : Cursors.Default;
            if (uzerinde != dugmeUzerinde)
            {
                dugmeUzerinde = uzerinde;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (dugmeUzerinde)
            {
                dugmeUzerinde = false;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (filmler.Count == 0)
                return;

            for (int i = 0; i < noktalar.Count; i++)
                if (noktalar[i].Contains(e.Location))
                {
                    Goster(i);
                    return;
                }

            if (biletDugmesi.Contains(e.Location))
                BiletAlTiklandi?.Invoke(filmler[sira]);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animasyon.Dispose();
                degistirici.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
