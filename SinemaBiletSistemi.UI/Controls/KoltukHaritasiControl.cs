using System.ComponentModel;
using System.Drawing.Drawing2D;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Salonun koltuk düzenini sinema salonu görünümünde çizen özel kontrol.
    /// Boş, dolu, seçili, VIP ve engelli koltuklar farklı renklerle gösterilir.
    /// Seçim modu açıksa boş koltuklara tıklanarak seçim yapılır.
    /// </summary>
    [DesignerCategory("")]
    public class KoltukHaritasiControl : Control
    {
        // ---- Renkler (koyu "sinema salonu" teması) ----
        private static readonly Color ArkaPlan = Color.FromArgb(27, 30, 42);
        private static readonly Color YaziRengi = Color.FromArgb(150, 158, 178);

        private static readonly (Color Dolgu, Color Kenar, Color Yazi) BosNormal =
            (Color.FromArgb(58, 66, 87), Color.FromArgb(95, 105, 130), Color.FromArgb(200, 206, 219));
        private static readonly (Color Dolgu, Color Kenar, Color Yazi) BosVip =
            (Color.FromArgb(92, 74, 30), Color.FromArgb(224, 176, 64), Color.FromArgb(245, 217, 138));
        private static readonly (Color Dolgu, Color Kenar, Color Yazi) BosEngelli =
            (Color.FromArgb(31, 74, 107), Color.FromArgb(79, 163, 224), Color.FromArgb(191, 227, 255));
        private static readonly (Color Dolgu, Color Kenar, Color Yazi) DoluRenk =
            (Color.FromArgb(142, 47, 58), Color.FromArgb(184, 66, 79), Color.FromArgb(240, 192, 197));
        private static readonly (Color Dolgu, Color Kenar, Color Yazi) SeciliRenk =
            (Color.FromArgb(46, 158, 91), Color.FromArgb(110, 224, 154), Color.White);

        private List<KoltukDurum> koltuklar = new();
        private readonly Dictionary<int, RectangleF> konumlar = new();
        private readonly HashSet<int> secililer = new();
        private readonly ToolTip ipucu = new() { InitialDelay = 200, ReshowDelay = 100 };
        private int? uzerindekiKoltuk;

        /// <summary>Açıksa boş koltuklara tıklanarak seçim yapılabilir (bilet satışı).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool SecimYapilabilir { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int EnFazlaSecim { get; set; } = BiletServisiSabitleri.EnFazlaBilet;

        /// <summary>Koltuğun üzerine gelince gösterilecek açıklamayı üreten fonksiyon (ör. fiyat bilgisi).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<KoltukDurum, string>? IpucuMetni { get; set; }

        /// <summary>Koltuk yoksa ortada gösterilecek yazı.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string BosMetin { get; set; } = "Koltuk planı yok.";

        public event EventHandler? SecimDegisti;
        public event EventHandler<KoltukDurum>? DoluKoltukTiklandi;

        public IReadOnlyCollection<int> SeciliKoltukIdleri => secililer;

        public List<KoltukDurum> SeciliKoltuklar =>
            koltuklar.Where(k => secililer.Contains(k.KoltukId)).ToList();

        public KoltukHaritasiControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.ResizeRedraw, true);
            BackColor = ArkaPlan;
            Font = new Font("Segoe UI", 8.5f);
            MinimumSize = new Size(200, 160);
        }

        /// <summary>Koltuk listesini yükler ve yeniden çizer.</summary>
        public void Yukle(IEnumerable<KoltukDurum> liste, bool secimiKoru = false)
        {
            koltuklar = liste.ToList();

            if (secimiKoru)
                secililer.RemoveWhere(id => !koltuklar.Any(k => k.KoltukId == id && !k.Dolu));
            else
                secililer.Clear();

            uzerindekiKoltuk = null;
            Invalidate();
            SecimDegisti?.Invoke(this, EventArgs.Empty);
        }

        public void SecimiTemizle()
        {
            secililer.Clear();
            Invalidate();
            SecimDegisti?.Invoke(this, EventArgs.Empty);
        }

        // =====================================================================
        // Çizim
        // =====================================================================
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);
            konumlar.Clear();

            if (koltuklar.Count == 0)
            {
                using var bosFirca = new SolidBrush(YaziRengi);
                using var bosFont = new Font("Segoe UI", 11f);
                var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(BosMetin, bosFont, bosFirca, ClientRectangle, bicim);
                return;
            }

            var siralar = koltuklar.Select(k => k.SiraHarfi).Distinct()
                .OrderBy(s => s.Length).ThenBy(s => s, StringComparer.Ordinal).ToList();
            int enFazlaNo = koltuklar.Max(k => k.Numara);
            bool koridorVar = enFazlaNo >= 8;
            int koridorSonrasi = enFazlaNo / 2;

            const float ustBosluk = 16, perdeYuksekligi = 26, perdeAltBosluk = 28, aciklamaYuksekligi = 36, yanBosluk = 46;

            float kullanilabilirGenislik = Width - 2 * yanBosluk;
            float kullanilabilirYukseklik = Height - ustBosluk - perdeYuksekligi - perdeAltBosluk - aciklamaYuksekligi - 10;

            float hucre = Math.Min(
                kullanilabilirGenislik / (enFazlaNo + (koridorVar ? 0.8f : 0f)),
                kullanilabilirYukseklik / siralar.Count);
            hucre = Math.Clamp(hucre, 12f, 46f);
            float koltukBoyu = hucre * 0.84f;
            float koridor = koridorVar ? hucre * 0.8f : 0f;

            float izgaraGenisligi = enFazlaNo * hucre + koridor;
            float izgaraYuksekligi = siralar.Count * hucre;
            float solX = (Width - izgaraGenisligi) / 2f;
            float perdeY = ustBosluk;
            float ustY = perdeY + perdeYuksekligi + perdeAltBosluk;
            float bosAlan = kullanilabilirYukseklik - izgaraYuksekligi;
            if (bosAlan > 0) ustY += bosAlan / 3f; // ızgarayı dikeyde biraz ortala

            PerdeCiz(g, solX - 10, perdeY, izgaraGenisligi + 20, perdeYuksekligi);

            using var siraFont = new Font("Segoe UI Semibold", Math.Max(7f, hucre * 0.32f));
            using var noFont = new Font("Segoe UI", Math.Max(6.5f, hucre * 0.27f));
            using var siraFirca = new SolidBrush(YaziRengi);
            var ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            for (int r = 0; r < siralar.Count; r++)
            {
                float y = ustY + r * hucre;
                // Sıra harfleri iki yanda
                g.DrawString(siralar[r], siraFont, siraFirca, new RectangleF(solX - 34, y, 28, hucre), ortala);
                g.DrawString(siralar[r], siraFont, siraFirca, new RectangleF(solX + izgaraGenisligi + 6, y, 28, hucre), ortala);

                foreach (var koltuk in koltuklar.Where(k => k.SiraHarfi == siralar[r]))
                {
                    float x = solX + (koltuk.Numara - 1) * hucre + (koridorVar && koltuk.Numara > koridorSonrasi ? koridor : 0);
                    var kutu = new RectangleF(
                        x + (hucre - koltukBoyu) / 2f,
                        y + (hucre - koltukBoyu) / 2f,
                        koltukBoyu, koltukBoyu);
                    konumlar[koltuk.KoltukId] = kutu;

                    KoltukCiz(g, koltuk, kutu, noFont, ortala, koltukBoyu >= 20);
                }
            }

            AciklamaCiz(g, Height - aciklamaYuksekligi);
        }

        private void PerdeCiz(Graphics g, float x, float y, float genislik, float yukseklik)
        {
            // Hafif kavisli, parlayan perde
            using var yol = new GraphicsPath();
            yol.AddBezier(x, y + yukseklik * 0.55f, x + genislik * 0.25f, y, x + genislik * 0.75f, y, x + genislik, y + yukseklik * 0.55f);
            using var kalem = new Pen(Color.FromArgb(220, 230, 255), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var parlama = new Pen(Color.FromArgb(50, 160, 190, 255), 14f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawPath(parlama, yol);
            g.DrawPath(kalem, yol);

            using var font = new Font("Segoe UI Semibold", 8f);
            using var firca = new SolidBrush(YaziRengi);
            var bicim = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("P E R D E", font, firca, new RectangleF(x, y + yukseklik * 0.55f + 2, genislik, 16), bicim);
        }

        private void KoltukCiz(Graphics g, KoltukDurum koltuk, RectangleF kutu, Font font, StringFormat ortala, bool numaraYaz)
        {
            var renk = koltuk.Dolu ? DoluRenk
                : secililer.Contains(koltuk.KoltukId) ? SeciliRenk
                : koltuk.Tip == KoltukTipi.VIP ? BosVip
                : koltuk.Tip == KoltukTipi.Engelli ? BosEngelli
                : BosNormal;

            float yaricap = kutu.Width * 0.28f;
            using var yol = YuvarlakDikdortgen(kutu, yaricap);
            using var dolgu = new SolidBrush(renk.Dolgu);
            g.FillPath(dolgu, yol);

            // Koltuğun sırtlığını andıran üst şerit
            var sirtlik = new RectangleF(kutu.X + kutu.Width * 0.15f, kutu.Y + kutu.Height * 0.1f, kutu.Width * 0.7f, kutu.Height * 0.16f);
            using (var sirtFirca = new SolidBrush(Color.FromArgb(40, Color.White)))
            using (var sirtYol = YuvarlakDikdortgen(sirtlik, sirtlik.Height / 2f))
                g.FillPath(sirtFirca, sirtYol);

            bool uzerinde = uzerindekiKoltuk == koltuk.KoltukId;
            using var kenar = new Pen(uzerinde ? Color.White : renk.Kenar, uzerinde ? 2.2f : 1.2f);
            g.DrawPath(kenar, yol);

            if (numaraYaz)
            {
                using var yazi = new SolidBrush(renk.Yazi);
                var yaziAlani = new RectangleF(kutu.X, kutu.Y + kutu.Height * 0.12f, kutu.Width, kutu.Height * 0.88f);
                g.DrawString(koltuk.Numara.ToString(), font, yazi, yaziAlani, ortala);
            }
        }

        private void AciklamaCiz(Graphics g, float y)
        {
            var ogeler = new List<(string Ad, Color Renk)>
            {
                ("Boş", BosNormal.Dolgu),
                ("VIP", BosVip.Kenar),
                ("Engelli", BosEngelli.Kenar),
                ("Dolu", DoluRenk.Kenar)
            };
            if (SecimYapilabilir)
                ogeler.Insert(3, ("Seçili", SeciliRenk.Dolgu));

            using var font = new Font("Segoe UI", 9f);
            using var yaziFirca = new SolidBrush(YaziRengi);

            float toplam = ogeler.Sum(o => 22 + g.MeasureString(o.Ad, font).Width + 18);
            float x = (Width - toplam) / 2f;

            foreach (var (ad, renk) in ogeler)
            {
                var kare = new RectangleF(x, y + 10, 14, 14);
                using var yol = YuvarlakDikdortgen(kare, 4);
                using var firca = new SolidBrush(renk);
                g.FillPath(firca, yol);
                x += 20;
                g.DrawString(ad, font, yaziFirca, x, y + 8);
                x += g.MeasureString(ad, font).Width + 18;
            }
        }

        private static GraphicsPath YuvarlakDikdortgen(RectangleF r, float yaricap)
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

        // =====================================================================
        // Fare etkileşimi
        // =====================================================================
        private KoltukDurum? KoltukBul(Point nokta)
        {
            foreach (var (id, kutu) in konumlar)
            {
                if (kutu.Contains(nokta))
                    return koltuklar.FirstOrDefault(k => k.KoltukId == id);
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var koltuk = KoltukBul(e.Location);
            int? yeni = koltuk?.KoltukId;
            if (yeni == uzerindekiKoltuk) return;

            uzerindekiKoltuk = yeni;
            Cursor = koltuk != null && (SecimYapilabilir || koltuk.Dolu) ? Cursors.Hand : Cursors.Default;
            Invalidate();

            if (koltuk == null)
            {
                ipucu.Hide(this);
            }
            else
            {
                string metin = IpucuMetni?.Invoke(koltuk) ?? VarsayilanIpucu(koltuk);
                ipucu.Show(metin, this, e.X + 14, e.Y + 18, 4000);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            uzerindekiKoltuk = null;
            ipucu.Hide(this);
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;

            var koltuk = KoltukBul(e.Location);
            if (koltuk == null) return;

            if (koltuk.Dolu)
            {
                DoluKoltukTiklandi?.Invoke(this, koltuk);
                return;
            }

            if (!SecimYapilabilir) return;

            if (!secililer.Remove(koltuk.KoltukId))
            {
                if (secililer.Count >= EnFazlaSecim)
                {
                    System.Media.SystemSounds.Beep.Play();
                    ipucu.Show($"Tek seferde en fazla {EnFazlaSecim} koltuk seçebilirsiniz.", this, e.X + 14, e.Y + 18, 2500);
                    return;
                }
                secililer.Add(koltuk.KoltukId);
            }

            Invalidate();
            SecimDegisti?.Invoke(this, EventArgs.Empty);
        }

        private static string VarsayilanIpucu(KoltukDurum k)
        {
            string durum = k.Dolu ? $"Dolu – {k.MusteriAdi} ({k.BiletTuruAdi})" : "Boş";
            return $"Koltuk {k.Kod}  •  {k.Tip.Metin()}\n{durum}";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ipucu.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Koltuk haritasının iş katmanındaki sabitlere bağımlılığını tek yerde toplar.</summary>
    internal static class BiletServisiSabitleri
    {
        public const int EnFazlaBilet = SinemaBiletSistemi.Business.Servisler.BiletServisi.TekSeferdeEnFazlaBilet;
    }
}
