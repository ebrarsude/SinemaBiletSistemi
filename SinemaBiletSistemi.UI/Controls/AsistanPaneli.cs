using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Business.YapayZeka;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Yapay zekâ film öneri sohbeti (hazır sorular + sohbet geçmişi + soru kutusu).
    /// Hem gişe ekranındaki "Yapay Zekâ Asistanı" modülünde hem müşteri (kiosk) ekranında kullanılır.
    /// Bulut servisi (Gemini) yanıt veremezse otomatik olarak çevrimdışı öneri motoruna geçer.
    /// </summary>
    [DesignerCategory("")]
    public class AsistanPaneli : XtraUserControl
    {
        private readonly IOneriServisi oneriServisi;
        private readonly KuralTabanliOneriServisi yedekServis = new();
        private readonly string karsilamaMetni;

        private readonly RichTextBox sohbet;
        private readonly TextEdit txtIstek;
        private readonly SimpleButton btnGonder;
        private bool calisiyor;

        /// <summary>Asistan bir cevap verdiğinde cevabın metniyle tetiklenir (ör. önerilen filmleri bulmak için).</summary>
        public event EventHandler<string>? CevapGeldi;

        /// <summary>"Asistan düşünüyor..." gibi durum değişiklikleri.</summary>
        public event EventHandler<string>? DurumDegisti;

        public AsistanPaneli(IOneriServisi oneriServisi, string karsilamaMetni, IEnumerable<string> hazirSorular,
                             string ipucu, bool hazirSorularAltAlta = false)
        {
            this.oneriServisi = oneriServisi;
            this.karsilamaMetni = karsilamaMetni;

            // ---------------- Hazır sorular ----------------
            var hazirAlan = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                BackColor = Color.Transparent,
                WrapContents = hazirSorularAltAlta,
                AutoScroll = !hazirSorularAltAlta,
                AutoSize = hazirSorularAltAlta,
                Height = 46,
                Padding = new Padding(0, 4, 0, 4)
            };
            foreach (var soru in hazirSorular)
            {
                var b = new SimpleButton { Text = soru, Height = 32, Margin = new Padding(0, 0, 8, 6), Cursor = Cursors.Hand };
                b.Width = TextRenderer.MeasureText(soru, b.Font).Width + 26;
                b.Click += async (_, _) => await GonderAsync(soru);
                hazirAlan.Controls.Add(b);
            }

            // ---------------- Sohbet alanı ----------------
            sohbet = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Tema.KartZemini,
                Font = new Font("Segoe UI", 10.5f),
                DetectUrls = false
            };
            var sohbetCercevesi = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
            sohbetCercevesi.Appearance.BackColor = Tema.KartZemini;
            sohbetCercevesi.Appearance.Options.UseBackColor = true;
            sohbetCercevesi.Controls.Add(sohbet);

            // ---------------- Giriş alanı ----------------
            var girisPaneli = new PanelControl { Dock = DockStyle.Bottom, Height = 56, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0, 10, 0, 4) };
            txtIstek = new TextEdit { Dock = DockStyle.Fill };
            txtIstek.Properties.NullValuePrompt = ipucu;
            txtIstek.Properties.NullValuePromptShowForEmptyValue = true;
            txtIstek.Properties.MaxLength = 500;
            txtIstek.Properties.Appearance.Font = new Font("Segoe UI", 11f);
            txtIstek.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await GonderAsync(txtIstek.Text);
                }
            };

            btnGonder = new SimpleButton { Text = "Gönder", Dock = DockStyle.Right, Width = 110 };
            btnGonder.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Gonder);
            btnGonder.Appearance.Font = new Font("Segoe UI Semibold", 10f);
            btnGonder.Click += async (_, _) => await GonderAsync(txtIstek.Text);

            var bosluk = new Label { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
            girisPaneli.Controls.Add(txtIstek);
            girisPaneli.Controls.Add(bosluk);
            girisPaneli.Controls.Add(btnGonder);

            Controls.Add(sohbetCercevesi);
            Controls.Add(girisPaneli);
            Controls.Add(hazirAlan);

            KarsilamaYaz();
        }

        public void Temizle()
        {
            sohbet.Clear();
            KarsilamaYaz();
        }

        public void SoruKutusunaOdaklan() => txtIstek.Focus();

        private void KarsilamaYaz()
        {
            string motor = oneriServisi.CevrimiciMi
                ? "Şu anda Google Gemini yapay zekâ modeli ile çalışıyorum."
                : "Şu anda çevrimdışı öneri motoruyla çalışıyorum.";
            MesajEkle("Asistan", $"{karsilamaMetni}\n{motor}", Color.FromArgb(60, 192, 116));
        }

        private async Task GonderAsync(string istek)
        {
            istek = (istek ?? "").Trim();
            if (calisiyor) return;
            if (istek.Length == 0)
            {
                txtIstek.Focus();
                return;
            }

            calisiyor = true;
            btnGonder.Enabled = false;
            txtIstek.Enabled = false;
            txtIstek.Text = "";
            MesajEkle("Siz", istek, Color.FromArgb(90, 150, 240));
            DurumDegisti?.Invoke(this, "Asistan düşünüyor...");
            Cursor = Cursors.WaitCursor;

            try
            {
                string cevap = await oneriServisi.OneriAlAsync(istek);
                MesajEkle("Asistan", cevap, Color.FromArgb(60, 192, 116));
                CevapGeldi?.Invoke(this, cevap);
            }
            catch (Exception ex)
            {
                // Bulut servisi çalışmazsa çevrimdışı motorla yine de öneri yapılır
                string sebep = ex is OneriHatasi ? ex.Message : "Beklenmeyen hata: " + ex.Message;
                MesajEkle("Sistem", $"{sebep}\nÇevrimdışı öneri motoruyla yanıt veriliyor.", Color.FromArgb(230, 150, 40));
                try
                {
                    string yedek = await yedekServis.OneriAlAsync(istek);
                    MesajEkle("Asistan", yedek, Color.FromArgb(60, 192, 116));
                    CevapGeldi?.Invoke(this, yedek);
                }
                catch (Exception ic)
                {
                    MesajEkle("Sistem", "Öneri oluşturulamadı: " + ic.Message, Color.FromArgb(230, 80, 80));
                }
            }
            finally
            {
                calisiyor = false;
                btnGonder.Enabled = true;
                txtIstek.Enabled = true;
                DurumDegisti?.Invoke(this, "");
                Cursor = Cursors.Default;
                txtIstek.Focus();
            }
        }

        private void MesajEkle(string kimden, string metin, Color renk)
        {
            if (sohbet.TextLength > 0)
                sohbet.AppendText(Environment.NewLine);

            sohbet.SelectionStart = sohbet.TextLength;
            sohbet.SelectionLength = 0;
            sohbet.SelectionColor = renk;
            sohbet.SelectionFont = new Font("Segoe UI Semibold", 10.5f);
            sohbet.AppendText($"{kimden}  ({DateTime.Now:HH:mm})" + Environment.NewLine);

            sohbet.SelectionColor = Tema.Yazi;
            sohbet.SelectionFont = new Font("Segoe UI", 10.5f);
            sohbet.AppendText(metin.Replace("\r\n", "\n").Replace("\n", Environment.NewLine) + Environment.NewLine);

            sohbet.SelectionStart = sohbet.TextLength;
            sohbet.ScrollToCaret();
        }
    }
}
