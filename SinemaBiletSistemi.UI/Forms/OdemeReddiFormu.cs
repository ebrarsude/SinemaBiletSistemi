using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>
    /// Banka ödemeyi onaylamadığında (ör. yetersiz bakiye) açılan pencere.
    /// Müşteriye ne olduğunu açıklar ve nasıl devam edeceğini seçtirir.
    /// </summary>
    [DesignerCategory("")]
    public class OdemeReddiFormu : XtraForm
    {
        public enum Secenek
        {
            BaskaKart,
            KoltuklariDegistir,
            Vazgec
        }

        /// <summary>Müşterinin seçtiği yol. Pencere kapatılırsa "başka kart" kabul edilir.</summary>
        public Secenek Secim { get; private set; } = Secenek.BaskaKart;

        public OdemeReddiFormu(string neden, string aciklama, decimal tutar)
        {
            Text = "Ödeme onaylanmadı";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 420);
            IconOptions.SvgImage = Ikonlar.Getir(Ikonlar.Iptal);
            Appearance.BackColor = Tema.KartZemini;
            Appearance.Options.UseBackColor = true;

            var simge = new UyariSimgesi { Location = new Point((520 - 72) / 2, 22), Size = new Size(72, 72) };

            var lblBaslik = Etiket(neden, new Font("Segoe UI Semibold", 17f), Tema.Koyu ? Color.FromArgb(255, 110, 120) : Color.FromArgb(200, 40, 50), 30, 104, 460, 36);
            lblBaslik.Appearance.TextOptions.HAlignment = HorzAlignment.Center;

            var lblAciklama = Etiket(aciklama, new Font("Segoe UI", 10.5f), Tema.SolukYazi, 30, 142, 460, 62);
            lblAciklama.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            lblAciklama.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var lblSoru = Etiket("Nasıl devam etmek istersiniz?", new Font("Segoe UI Semibold", 10.5f), Tema.Yazi, 30, 212, 460, 24);
            lblSoru.Appearance.TextOptions.HAlignment = HorzAlignment.Center;

            var btnBaskaKart = SecenekButonu($"Başka bir kartla öde  ({tutar:c2})", Ikonlar.Onay, 244, ana: true);
            btnBaskaKart.Click += (_, _) => Kapat(Secenek.BaskaKart);

            var btnKoltuk = SecenekButonu("Koltukları veya bilet türünü değiştir", Ikonlar.Salon, 298);
            btnKoltuk.Click += (_, _) => Kapat(Secenek.KoltuklariDegistir);

            var btnVazgec = SecenekButonu("Vazgeç, filmlere dön", Ikonlar.Iptal, 352);
            btnVazgec.Click += (_, _) => Kapat(Secenek.Vazgec);

            Controls.AddRange(new Control[] { simge, lblBaslik, lblAciklama, lblSoru, btnBaskaKart, btnKoltuk, btnVazgec });
            AcceptButton = btnBaskaKart;
        }

        private void Kapat(Secenek secim)
        {
            Secim = secim;
            DialogResult = DialogResult.OK;
            Close();
        }

        private static SimpleButton SecenekButonu(string metin, string ikon, int y, bool ana = false)
        {
            var buton = new SimpleButton
            {
                Text = metin,
                Location = new Point(70, y),
                Size = new Size(380, 44),
                Cursor = Cursors.Hand
            };
            buton.ImageOptions.SvgImage = Ikonlar.Getir(ikon);
            buton.ImageOptions.SvgImageSize = new Size(18, 18);
            buton.Appearance.Font = new Font("Segoe UI Semibold", 10.5f);
            buton.Appearance.Options.UseFont = true;
            if (ana)
            {
                buton.Appearance.BackColor = Tema.Vurgu;
                buton.Appearance.ForeColor = Color.White;
                buton.Appearance.Options.UseBackColor = true;
                buton.Appearance.Options.UseForeColor = true;
                buton.AppearanceHovered.BackColor = Tema.VurguKoyu;
                buton.AppearanceHovered.ForeColor = Color.White;
                buton.AppearanceHovered.Options.UseBackColor = true;
                buton.AppearanceHovered.Options.UseForeColor = true;
            }
            return buton;
        }

        private static LabelControl Etiket(string metin, Font font, Color renk, int x, int y, int genislik, int yukseklik)
        {
            var etiket = new LabelControl
            {
                Text = metin,
                Location = new Point(x, y),
                Size = new Size(genislik, yukseklik),
                AutoSizeMode = LabelAutoSizeMode.None
            };
            etiket.Appearance.Font = font;
            etiket.Appearance.ForeColor = renk;
            etiket.Appearance.Options.UseFont = true;
            etiket.Appearance.Options.UseForeColor = true;
            return etiket;
        }

        /// <summary>Kırmızı halka içinde kart ve çarpı işareti.</summary>
        [DesignerCategory("")]
        private sealed class UyariSimgesi : Control
        {
            public UyariSimgesi()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                         | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
                BackColor = Color.Transparent;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                var dis = new RectangleF(2, 2, Width - 5, Height - 5);
                using (var halka = new SolidBrush(Tema.Koyu ? Color.FromArgb(70, 34, 40) : Color.FromArgb(255, 235, 236)))
                    g.FillEllipse(halka, dis);

                // Küçük kart çizimi
                var kart = new RectangleF(Width * 0.24f, Height * 0.32f, Width * 0.52f, Height * 0.34f);
                using (var kartYolu = Tema.Yuvarlak(kart, 4))
                using (var kartFirca = new SolidBrush(Color.FromArgb(200, 40, 50)))
                    g.FillPath(kartFirca, kartYolu);
                using (var serit = new SolidBrush(Color.FromArgb(120, 20, 30)))
                    g.FillRectangle(serit, kart.X, kart.Y + kart.Height * 0.22f, kart.Width, kart.Height * 0.2f);

                // Sağ altta çarpı rozeti
                var rozet = new RectangleF(Width * 0.58f, Height * 0.56f, Width * 0.28f, Height * 0.28f);
                using (var beyaz = new SolidBrush(Tema.KartZemini))
                    g.FillEllipse(beyaz, RectangleF.Inflate(rozet, 2, 2));
                using (var kirmizi = new SolidBrush(Color.FromArgb(200, 40, 50)))
                    g.FillEllipse(kirmizi, rozet);
                using var kalem = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                float p = rozet.Width * 0.3f;
                g.DrawLine(kalem, rozet.Left + p, rozet.Top + p, rozet.Right - p, rozet.Bottom - p);
                g.DrawLine(kalem, rozet.Right - p, rozet.Top + p, rozet.Left + p, rozet.Bottom - p);
            }
        }
    }
}
