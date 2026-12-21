using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Bütün modül ekranlarının ortak atası.
    /// Üstte başlık, açıklama ve işlem butonları; altında modülün kendi içeriği bulunur.
    /// Hata yakalama ve "Yenile" davranışı burada tek bir kez yazılmıştır.
    /// </summary>
    [DesignerCategory("")]
    public abstract class ModulTemel : XtraUserControl
    {
        private readonly FlowLayoutPanel butonAlani;
        protected readonly PanelControl UstPanel;
        private readonly ModulBandi modulBandi;

        protected ModulTemel(string baslik, string aciklama, string? ikon = null)
        {
            Dock = DockStyle.Fill;
            Padding = new Padding(18, 12, 18, 14);

            UstPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 130,
                BorderStyle = BorderStyles.NoBorder
            };

            // Renk geçişli başlık bandı (ikon + başlık + açıklama)
            modulBandi = new ModulBandi(baslik, aciklama, ikon ?? IkonBul(baslik))
            {
                Dock = DockStyle.Top
            };

            butonAlani = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
            };

            UstPanel.Controls.Add(butonAlani);
            UstPanel.Controls.Add(modulBandi);
            Controls.Add(UstPanel);
        }

        /// <summary>Kendi karşılama bandı olan ekranlar (Ana Sayfa) için ortak başlık bandını gizler.</summary>
        protected void BaslikBandiniGizle()
        {
            modulBandi.Visible = false;
            UstPanel.Height = 52;
        }

        /// <summary>Başlığa göre uygun ikonu seçer; alt sınıflar ikon vermezse kullanılır.</summary>
        private static string? IkonBul(string baslik) => baslik switch
        {
            "Ana Sayfa" => Ikonlar.AnaSayfa,
            "Filmler" => Ikonlar.Film,
            "Seanslar" => Ikonlar.Seans,
            "Bilet Satışı" => Ikonlar.Bilet,
            "Müşteriler" => Ikonlar.Musteri,
            "Raporlar" => Ikonlar.Rapor,
            "Kampanyalar" => Ikonlar.Kampanya,
            "Kullanıcılar" => Ikonlar.Kullanicilar,
            "Yapay Zekâ Asistanı" => Ikonlar.Asistan,
            _ when baslik.StartsWith("Salon") => Ikonlar.Salon,
            _ => Ikonlar.Bilgi
        };

        protected void IcerikEkle(Control icerik)
        {
            icerik.Dock = DockStyle.Fill;
            Controls.Add(icerik);
            icerik.BringToFront(); // Doldurma (Fill) en son yerleşsin, başlığın altında kalsın
        }

        /// <summary>Üst kısımdaki işlem çubuğuna buton ekler.</summary>
        protected SimpleButton Buton(string metin, string ikon, Action tiklama, string? ipucu = null)
        {
            var buton = new SimpleButton
            {
                Text = metin,
                Height = 36,
                Margin = new Padding(0, 0, 8, 0),
                Cursor = Cursors.Hand
            };
            buton.ImageOptions.SvgImage = Ikonlar.Getir(ikon);
            buton.ImageOptions.SvgImageSize = new Size(18, 18);
            buton.Width = TextRenderer.MeasureText(metin, buton.Font).Width + 58;
            if (ipucu != null)
                buton.SuperTip = IpucuOlustur(metin, ipucu);

            buton.Click += (_, _) => GuvenliCalistir(tiklama);
            butonAlani.Controls.Add(buton);
            return buton;
        }

        /// <summary>İşlem çubuğuna buton dışında bir kontrol (tarih kutusu, filtre vb.) ekler.</summary>
        protected T AracEkle<T>(T kontrol, int genislik, string? etiket = null) where T : Control
        {
            if (etiket != null)
            {
                var lbl = new LabelControl { Text = etiket, Margin = new Padding(6, 10, 4, 0) };
                butonAlani.Controls.Add(lbl);
            }
            kontrol.Width = genislik;
            kontrol.Margin = new Padding(0, 7, 8, 0);
            butonAlani.Controls.Add(kontrol);
            return kontrol;
        }

        protected void Ayrac()
        {
            butonAlani.Controls.Add(new Label { Width = 14, Height = 30, BackColor = Color.Transparent });
        }

        private static SuperToolTip IpucuOlustur(string baslik, string metin)
        {
            var ipucu = new SuperToolTip();
            ipucu.Items.AddTitle(baslik);
            ipucu.Items.Add(metin);
            return ipucu;
        }

        /// <summary>Verileri veritabanından yeniden yükler. Her modül kendi içeriğine göre yazar.</summary>
        public virtual void Yenile() { }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!DesignMode)
                GuvenliCalistir(Yenile);
        }

        /// <summary>
        /// Bir işlemi çalıştırır; iş kuralı hatalarını uyarı olarak,
        /// beklenmeyen hataları hata mesajı olarak gösterir. Uygulama hiçbir zaman çökmez.
        /// </summary>
        protected static void GuvenliCalistir(Action islem)
        {
            try
            {
                islem();
            }
            catch (DogrulamaHatasi ex)
            {
                Mesaj.Uyari(ex.Message);
            }
            catch (Exception ex)
            {
                Mesaj.Hata("İşlem sırasında beklenmeyen bir hata oluştu:\n\n" + ex.Message);
            }
        }
    }
}
