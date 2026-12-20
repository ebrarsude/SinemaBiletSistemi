using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Business;
using System.Globalization;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>
    /// Uygulama açılınca gösterilen giriş ekranı.
    /// Solda sinema temalı afiş, sağda kullanıcı adı / şifre alanları bulunur.
    /// Özellikler: şifreyi göster/gizle, Caps Lock uyarısı, "beni hatırla",
    /// hatalı girişte pencerenin sallanması ve 5 hatalı denemede hesap kilidi (iş katmanında).
    /// </summary>
    [DesignerCategory("")]
    public class GirisFormu : XtraForm
    {
        private static readonly Color Vurgu = Color.FromArgb(200, 36, 64);
        private static readonly Color VurguKoyu = Color.FromArgb(160, 24, 50);
        private static readonly Color HataRengi = Color.FromArgb(200, 40, 50);

        private static readonly string HatirlaDosyasi = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SinemaBiletSistemi", "son_kullanici.txt");

        private readonly KullaniciServisi servis = new();

        private readonly TextEdit txtKullanici;
        private readonly ButtonEdit txtSifre;
        private readonly CheckEdit chkHatirla;
        private readonly LabelControl lblHata;
        private readonly LabelControl lblCapsLock;
        private readonly SimpleButton btnGiris;

        private readonly LabelControl lblSaat;
        private readonly System.Windows.Forms.Timer saatZamanlayici = new() { Interval = 1000 };
        private readonly System.Windows.Forms.Timer belirmeZamanlayici = new() { Interval = 15 };
        private readonly System.Windows.Forms.Timer sallamaZamanlayici = new() { Interval = 16 };
        private int sallamaAdimi;
        private Point sallamaBaslangici;

        public GirisFormu()
        {
            Text = "Sinema Bilet Sistemi – Giriş";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(900, 600);
            Opacity = 0; // açılışta yavaşça belirir (OnShown)
            ShowInTaskbar = true;
            KeyPreview = true;
            IconOptions.SvgImage = Ikonlar.Getir(Ikonlar.Film);
            Appearance.BackColor = Color.White;
            Appearance.Options.UseBackColor = true;

            // ---------------- Sol: afiş ----------------
            var afis = new GirisAfisi { Dock = DockStyle.Left, Width = 400 };
            afis.MouseDown += PencereyiSurukle;
            AfisVerileriniYukle(afis);

            // ---------------- Sağ: giriş alanı ----------------
            var sag = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder };
            sag.Appearance.BackColor = Color.White;
            sag.Appearance.Options.UseBackColor = true;
            sag.MouseDown += PencereyiSurukle;

            var btnKapat = new SimpleButton
            {
                Text = "✕",
                Size = new Size(42, 34),
                Location = new Point(500 - 42 - 6, 6),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AllowFocus = false,
                PaintStyle = DevExpress.XtraEditors.Controls.PaintStyles.Light,
                Cursor = Cursors.Hand
            };
            btnKapat.Appearance.Font = new Font("Segoe UI", 11f);
            btnKapat.Appearance.ForeColor = Color.Gray;
            btnKapat.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            const int sol = 60;
            const int genislik = 380;
            // Sol üstte canlı tarih / saat
            lblSaat = Etiket("", new Font("Segoe UI", 9f), Color.FromArgb(140, 145, 160), sol, 18, 300, 20);
            SaatiGuncelle();
            saatZamanlayici.Tick += (_, _) => SaatiGuncelle();
            saatZamanlayici.Start();

            int y = 84;

            var lblBaslik = Etiket($"{Tema.Selamlama()}!", new Font("Segoe UI Semibold", 24f), Color.FromArgb(30, 32, 44), sol, y, genislik, 48);
            y += 50;
            var lblAlt = Etiket("Sinema Bilet Sistemi'ne hoş geldiniz.\nDevam etmek için hesabınızla giriş yapın.",
                new Font("Segoe UI", 10.5f), Color.FromArgb(120, 125, 140), sol, y, genislik, 44);
            y += 64;

            var lblKullanici = Etiket("Kullanıcı adı", new Font("Segoe UI Semibold", 9.5f), Color.FromArgb(70, 75, 90), sol, y, genislik, 20);
            y += 24;
            txtKullanici = new TextEdit { Location = new Point(sol, y), Size = new Size(genislik, 42) };
            GirisKutusuHazirla(txtKullanici.Properties, "Kullanıcı adınızı yazın");
            txtKullanici.Properties.ContextImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Musteri);
            txtKullanici.Properties.ContextImageOptions.SvgImageSize = new Size(18, 18);
            txtKullanici.Properties.MaxLength = 30;
            y += 56;

            var lblSifre = Etiket("Şifre", new Font("Segoe UI Semibold", 9.5f), Color.FromArgb(70, 75, 90), sol, y, genislik, 20);

            // Caps Lock uyarısı "Şifre" etiketinin sağında görünür
            lblCapsLock = Etiket("⚠  Caps Lock açık", new Font("Segoe UI Semibold", 9f), Color.FromArgb(205, 120, 20), sol + genislik - 160, y, 160, 20);
            lblCapsLock.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            lblCapsLock.Visible = false;
            y += 24;
            txtSifre = new ButtonEdit { Location = new Point(sol, y), Size = new Size(genislik, 42) };
            GirisKutusuHazirla(txtSifre.Properties, "Şifrenizi yazın");
            txtSifre.Properties.ContextImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Kilit);
            txtSifre.Properties.ContextImageOptions.SvgImageSize = new Size(18, 18);
            txtSifre.Properties.UseSystemPasswordChar = true;
            txtSifre.Properties.MaxLength = 64;
            txtSifre.Properties.Buttons.Clear();
            var gozButonu = new EditorButton(ButtonPredefines.Glyph) { ToolTip = "Şifreyi göster / gizle" };
            gozButonu.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Goster);
            gozButonu.ImageOptions.SvgImageSize = new Size(18, 18);
            txtSifre.Properties.Buttons.Add(gozButonu);
            txtSifre.ButtonClick += (_, _) => SifreyiGosterGizle(gozButonu);
            y += 52;

            chkHatirla = new CheckEdit
            {
                Text = "Beni hatırla",
                Location = new Point(sol - 2, y),
                Size = new Size(150, 24),
            };
            chkHatirla.Properties.Appearance.ForeColor = Color.FromArgb(90, 95, 110);

            var sifremiUnuttum = new HyperlinkLabelControl
            {
                Text = "Şifremi unuttum",
                Location = new Point(sol + genislik - 120, y + 3),
                Size = new Size(120, 20),
                AutoSizeMode = LabelAutoSizeMode.None,
                Cursor = Cursors.Hand
            };
            sifremiUnuttum.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            sifremiUnuttum.Click += (_, _) => Mesaj.Bilgi(
                "Güvenlik nedeniyle şifreler kimseye gösterilemez.\n\n" +
                "Şifrenizi sıfırlamak için sistem yöneticinize başvurun. Yönetici, Kullanıcılar ekranından " +
                "size yeni bir şifre tanımlayabilir.", "Şifremi unuttum");
            y += 40;

            btnGiris = new SimpleButton
            {
                Text = "Giriş Yap",
                Location = new Point(sol, y),
                Size = new Size(genislik, 46),
                Cursor = Cursors.Hand
            };
            btnGiris.Appearance.Font = new Font("Segoe UI Semibold", 11.5f);
            btnGiris.Appearance.BackColor = Vurgu;
            btnGiris.Appearance.ForeColor = Color.White;
            btnGiris.Appearance.Options.UseBackColor = true;
            btnGiris.Appearance.Options.UseForeColor = true;
            btnGiris.Appearance.Options.UseFont = true;
            btnGiris.AppearanceHovered.BackColor = VurguKoyu;
            btnGiris.AppearanceHovered.ForeColor = Color.White;
            btnGiris.AppearanceHovered.Options.UseBackColor = true;
            btnGiris.AppearanceHovered.Options.UseForeColor = true;
            btnGiris.AppearancePressed.BackColor = VurguKoyu;
            btnGiris.AppearancePressed.Options.UseBackColor = true;
            btnGiris.Click += (_, _) => GirisYap();
            y += 54;

            // Müşteri modu: şifresiz, sadece bilet satın alma ekranı
            var btnMusteri = new SimpleButton
            {
                Text = "Müşteri olarak devam et  (bilet al)",
                Location = new Point(sol, y),
                Size = new Size(genislik, 42),
                Cursor = Cursors.Hand
            };
            btnMusteri.Appearance.Font = new Font("Segoe UI Semibold", 10.5f);
            btnMusteri.Appearance.ForeColor = Vurgu;
            btnMusteri.Appearance.Options.UseFont = true;
            btnMusteri.Appearance.Options.UseForeColor = true;
            btnMusteri.Click += (_, _) =>
            {
                DialogResult = DialogResult.Yes;
                Close();
            };
            y += 50;

            lblHata = new LabelControl
            {
                Location = new Point(sol, y),
                Size = new Size(genislik, 40),
                AutoSizeMode = LabelAutoSizeMode.None,
                Visible = false
            };
            lblHata.Appearance.Font = new Font("Segoe UI", 9.5f);
            lblHata.Appearance.ForeColor = HataRengi;
            lblHata.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            lblHata.Appearance.TextOptions.HAlignment = HorzAlignment.Center;

            // Alt bilgi: deneme hesapları (tıklayınca alanlar dolar)
            var demo = new HyperlinkLabelControl
            {
                Location = new Point(sol, 562),
                Size = new Size(genislik, 20),
                AutoSizeMode = LabelAutoSizeMode.None,
                AllowHtmlString = true,
                Text = "Deneme hesapları:  <href=admin>admin / admin123</href>   ·   <href=gise>gise / gise123</href>"
            };
            demo.Appearance.ForeColor = Color.FromArgb(140, 145, 160);
            demo.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            demo.HyperlinkClick += (_, e) => DenemeHesabiniDoldur(e.Link);

            sag.Controls.AddRange(new Control[]
            {
                btnKapat, lblSaat, lblBaslik, lblAlt, lblKullanici, txtKullanici, lblSifre, txtSifre,
                lblCapsLock, chkHatirla, sifremiUnuttum, btnGiris, btnMusteri, lblHata, demo
            });

            Controls.Add(sag);
            Controls.Add(afis);

            AcceptButton = btnGiris;

            // Caps Lock uyarısı
            txtSifre.KeyUp += (_, _) => CapsLockKontrol();
            txtSifre.Enter += (_, _) => CapsLockKontrol();
            txtSifre.Leave += (_, _) => lblCapsLock.Visible = false;

            // Yazmaya başlayınca eski hata mesajı kaybolsun
            txtKullanici.EditValueChanged += (_, _) => lblHata.Visible = false;
            txtSifre.EditValueChanged += (_, _) => lblHata.Visible = false;

            sallamaZamanlayici.Tick += (_, _) => SallamaAdimi();

            SonKullaniciyiYukle();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                // Kenarlıksız pencerenin etrafında gölge olsun
                const int CS_DROPSHADOW = 0x20000;
                var p = base.CreateParams;
                p.ClassStyle |= CS_DROPSHADOW;
                return p;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            // Yumuşak açılış: pencere ~0,2 saniyede görünür hale gelir
            belirmeZamanlayici.Tick += (_, _) =>
            {
                Opacity = Math.Min(1, Opacity + 0.08);
                if (Opacity >= 1)
                    belirmeZamanlayici.Stop();
            };
            belirmeZamanlayici.Start();

            Activate();
            if (string.IsNullOrEmpty(txtKullanici.Text))
                txtKullanici.Focus();
            else
                txtSifre.Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // İnce dış çerçeve
            using var kalem = new Pen(Color.FromArgb(210, 212, 220));
            e.Graphics.DrawRectangle(kalem, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        // ------------------------------------------------------------------
        // Giriş işlemi
        // ------------------------------------------------------------------
        private void GirisYap()
        {
            lblHata.Visible = false;
            try
            {
                Cursor = Cursors.WaitCursor;
                btnGiris.Enabled = false;
                btnGiris.Text = "Kontrol ediliyor...";
                btnGiris.Refresh();

                servis.GirisYap(txtKullanici.Text, txtSifre.Text);

                SonKullaniciyiKaydet();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (DogrulamaHatasi ex)
            {
                HataGoster(ex.Message);
                if (ex.Alan == "Sifre")
                {
                    txtSifre.Text = "";
                    txtSifre.Focus();
                }
                else
                {
                    txtKullanici.Focus();
                    txtKullanici.SelectAll();
                }
            }
            catch (Exception ex)
            {
                Mesaj.Hata("Giriş sırasında beklenmeyen bir hata oluştu:\n\n" + ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
                btnGiris.Enabled = true;
                btnGiris.Text = "Giriş Yap";
            }
        }

        /// <summary>Sol taraftaki afiş için vizyondaki filmleri ve kısa özeti okur.</summary>
        private static void AfisVerileriniYukle(GirisAfisi afis)
        {
            try
            {
                var rapor = new RaporServisi();
                afis.Filmler = rapor.VizyondakiFilmler(3);
                var ozet = rapor.Ozet();
                afis.Ozet = $"{ozet.VizyondakiFilm} film vizyonda  ·  bugün {ozet.BugunkuSeans} seans";
            }
            catch
            {
                // Veriler okunamazsa afiş sadece başlık ve koltuklarla çizilir
            }
        }

        private void SaatiGuncelle() =>
            lblSaat.Text = DateTime.Now.ToString("d MMMM yyyy, dddd  ·  HH:mm", new CultureInfo("tr-TR"));

        private void HataGoster(string mesaj)
        {
            lblHata.Text = mesaj;
            lblHata.Visible = true;
            Salla();
        }

        private void DenemeHesabiniDoldur(string? hesap)
        {
            (string ad, string sifre) = hesap == "gise" ? ("gise", "gise123") : ("admin", "admin123");
            txtKullanici.Text = ad;
            txtSifre.Text = sifre;
            btnGiris.Focus();
        }

        private void SifreyiGosterGizle(EditorButton buton)
        {
            bool gizli = txtSifre.Properties.UseSystemPasswordChar;
            txtSifre.Properties.UseSystemPasswordChar = !gizli;
            buton.ImageOptions.SvgImage = Ikonlar.Getir(gizli ? Ikonlar.Gizle : Ikonlar.Goster);
            txtSifre.Focus();
            txtSifre.SelectionStart = txtSifre.Text.Length;
        }

        private void CapsLockKontrol() =>
            lblCapsLock.Visible = Control.IsKeyLocked(Keys.CapsLock);

        // ------------------------------------------------------------------
        // Beni hatırla: sadece kullanıcı adı saklanır, şifre asla saklanmaz
        // ------------------------------------------------------------------
        private void SonKullaniciyiYukle()
        {
            try
            {
                if (File.Exists(HatirlaDosyasi))
                {
                    txtKullanici.Text = File.ReadAllText(HatirlaDosyasi).Trim();
                    chkHatirla.Checked = txtKullanici.Text.Length > 0;
                }
            }
            catch
            {
                // Dosya okunamazsa önemli değil, boş başlanır
            }
        }

        private void SonKullaniciyiKaydet()
        {
            try
            {
                if (chkHatirla.Checked)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(HatirlaDosyasi)!);
                    File.WriteAllText(HatirlaDosyasi, txtKullanici.Text.Trim().ToLowerInvariant());
                }
                else if (File.Exists(HatirlaDosyasi))
                {
                    File.Delete(HatirlaDosyasi);
                }
            }
            catch
            {
                // Kaydedilemezse girişi engellemeye gerek yok
            }
        }

        // ------------------------------------------------------------------
        // Hatalı girişte pencereyi sağa sola sallama animasyonu
        // ------------------------------------------------------------------
        private static readonly int[] SallamaDeseni = { -12, 12, -10, 10, -7, 7, -4, 4, -2, 2, 0 };

        private void Salla()
        {
            if (sallamaZamanlayici.Enabled)
                return;
            sallamaBaslangici = Location;
            sallamaAdimi = 0;
            sallamaZamanlayici.Start();
        }

        private void SallamaAdimi()
        {
            if (sallamaAdimi >= SallamaDeseni.Length)
            {
                sallamaZamanlayici.Stop();
                Location = sallamaBaslangici;
                return;
            }
            Location = new Point(sallamaBaslangici.X + SallamaDeseni[sallamaAdimi], sallamaBaslangici.Y);
            sallamaAdimi++;
        }

        // ------------------------------------------------------------------
        // Kenarlıksız pencereyi fareyle sürükleyebilmek için
        // ------------------------------------------------------------------
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private void PencereyiSurukle(object? sender, MouseEventArgs e)
        {
            const int WM_NCLBUTTONDOWN = 0xA1;
            const int HTCAPTION = 0x2;
            if (e.Button != MouseButtons.Left)
                return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        // ------------------------------------------------------------------
        // Küçük yardımcılar
        // ------------------------------------------------------------------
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

        private static void GirisKutusuHazirla(DevExpress.XtraEditors.Repository.RepositoryItemTextEdit ozellikler, string ipucu)
        {
            ozellikler.AutoHeight = false;
            ozellikler.Appearance.Font = new Font("Segoe UI", 11f);
            ozellikler.Appearance.Options.UseFont = true;
            ozellikler.NullValuePrompt = ipucu;
            ozellikler.NullValuePromptShowForEmptyValue = true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                sallamaZamanlayici.Dispose();
                saatZamanlayici.Dispose();
                belirmeZamanlayici.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
