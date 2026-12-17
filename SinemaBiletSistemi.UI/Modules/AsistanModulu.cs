using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Business.YapayZeka;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Yapay zekâ destekli film öneri asistanı.
    /// Gişe görevlisi müşterinin isteğini yazar; asistan vizyondaki filmler ve yaklaşan seanslar arasından öneri yapar.
    /// Gemini kullanılamazsa otomatik olarak çevrimdışı öneri motoruna geçilir.
    /// </summary>
    [DesignerCategory("")]
    public class AsistanModulu : ModulTemel
    {
        private readonly IOneriServisi oneriServisi;
        private readonly KuralTabanliOneriServisi yedekServis = new();

        private readonly RichTextBox sohbet;
        private readonly TextEdit txtIstek;
        private readonly SimpleButton btnGonder;
        private readonly LabelControl lblDurum;
        private bool calisiyor;

        private static readonly string[] HazirSorular =
        {
            "Bu akşam aksiyon filmi izlemek istiyorum",
            "Çocuklarla izleyebileceğimiz bir film",
            "2 saatten kısa bir komedi var mı?",
            "En yüksek puanlı film hangisi?",
            "Sevgilimle romantik bir film",
            "Bilim kurgu seviyorum, ne önerirsin?"
        };

        public AsistanModulu(IOneriServisi oneriServisi)
            : base("Yapay Zekâ Asistanı", "Müşterinin isteğini yazın; asistan vizyondaki filmler ve yaklaşan seanslar arasından öneri yapsın.")
        {
            this.oneriServisi = oneriServisi;

            Buton("Sohbeti Temizle", Ikonlar.Sil, SohbetiTemizle);
            lblDurum = AracEkle(new LabelControl(), 520);
            lblDurum.Text = $"Kullanılan motor: {oneriServisi.Ad}";
            lblDurum.Appearance.ForeColor = oneriServisi.CevrimiciMi ? Color.FromArgb(46, 140, 80) : Color.FromArgb(200, 120, 20);

            // ---------------- Hazır sorular ----------------
            var hazirAlan = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.Transparent,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(0, 4, 0, 4)
            };
            foreach (var soru in HazirSorular)
            {
                var b = new SimpleButton { Text = soru, Height = 32, Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand };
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
                BackColor = Color.White,
                Font = new Font("Segoe UI", 10.5f),
                DetectUrls = false
            };
            var sohbetCercevesi = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
            sohbetCercevesi.Appearance.BackColor = Color.White;
            sohbetCercevesi.Appearance.Options.UseBackColor = true;
            sohbetCercevesi.Controls.Add(sohbet);

            // ---------------- Giriş alanı ----------------
            var girisPaneli = new PanelControl { Dock = DockStyle.Bottom, Height = 56, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(0, 10, 0, 4) };
            txtIstek = new TextEdit { Dock = DockStyle.Fill };
            txtIstek.Properties.NullValuePrompt = "Örn: Yarın akşam ailece izleyebileceğimiz, 2 saatten kısa bir film...";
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

            btnGonder = new SimpleButton { Text = "Gönder", Dock = DockStyle.Right, Width = 130 };
            btnGonder.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Gonder);
            btnGonder.Appearance.Font = new Font("Segoe UI Semibold", 10f);
            btnGonder.Click += async (_, _) => await GonderAsync(txtIstek.Text);

            var bosluk = new Label { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
            girisPaneli.Controls.Add(txtIstek);
            girisPaneli.Controls.Add(bosluk);
            girisPaneli.Controls.Add(btnGonder);

            var kapsayici = new PanelControl { BorderStyle = BorderStyles.NoBorder };
            kapsayici.Controls.Add(sohbetCercevesi);
            kapsayici.Controls.Add(girisPaneli);
            kapsayici.Controls.Add(hazirAlan);
            IcerikEkle(kapsayici);

            KarsilamaYaz();
        }

        private void KarsilamaYaz()
        {
            MesajEkle("Asistan",
                "Merhaba! Ben film öneri asistanınızım. Müşterinin ne izlemek istediğini yazın; " +
                "vizyondaki filmler ve önümüzdeki günlerin seansları arasından en uygun olanları önereyim.\n" +
                (oneriServisi.CevrimiciMi
                    ? "Şu anda Google Gemini yapay zekâ modeli ile çalışıyorum."
                    : "Şu anda çevrimdışı öneri motoruyla çalışıyorum. appsettings.json dosyasına Gemini API anahtarı eklenirse yapay zekâ modeliyle daha doğal yanıtlar verebilirim."),
                Color.FromArgb(46, 140, 80));
        }

        private void SohbetiTemizle()
        {
            sohbet.Clear();
            KarsilamaYaz();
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
            MesajEkle("Siz", istek, Color.FromArgb(46, 110, 200));
            string oncekiDurum = lblDurum.Text;
            lblDurum.Text = "Asistan düşünüyor...";
            Cursor = Cursors.WaitCursor;

            try
            {
                string cevap = await oneriServisi.OneriAlAsync(istek);
                MesajEkle("Asistan", cevap, Color.FromArgb(46, 140, 80));
            }
            catch (Exception ex)
            {
                // Bulut servisi çalışmazsa çevrimdışı motorla yine de öneri yapılır
                string sebep = ex is OneriHatasi ? ex.Message : "Beklenmeyen hata: " + ex.Message;
                MesajEkle("Sistem", $"{sebep}\nÇevrimdışı öneri motoruyla yanıt veriliyor.", Color.FromArgb(200, 120, 20));
                try
                {
                    string yedek = await yedekServis.OneriAlAsync(istek);
                    MesajEkle("Asistan", yedek, Color.FromArgb(46, 140, 80));
                }
                catch (Exception ic)
                {
                    Mesaj.Hata("Öneri oluşturulamadı:\n\n" + ic.Message);
                }
            }
            finally
            {
                calisiyor = false;
                btnGonder.Enabled = true;
                txtIstek.Enabled = true;
                lblDurum.Text = oncekiDurum;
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

            sohbet.SelectionColor = Color.FromArgb(40, 44, 52);
            sohbet.SelectionFont = new Font("Segoe UI", 10.5f);
            sohbet.AppendText(metin.Replace("\r\n", "\n").Replace("\n", Environment.NewLine) + Environment.NewLine);

            sohbet.SelectionStart = sohbet.TextLength;
            sohbet.ScrollToCaret();
        }
    }
}
