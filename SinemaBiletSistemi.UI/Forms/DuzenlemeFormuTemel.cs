using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>
    /// Ekleme / düzenleme pencerelerinin ortak atası.
    /// Altta "Kaydet" ve "İptal" butonları bulunur. İş katmanından gelen doğrulama hatası,
    /// ilgili giriş kutusunun yanında kırmızı uyarı simgesiyle gösterilir.
    /// </summary>
    [DesignerCategory("")]
    public abstract class DuzenlemeFormuTemel : XtraForm
    {
        protected readonly FormDuzeni Duzen;
        protected readonly SimpleButton KaydetButonu;
        protected readonly SimpleButton IptalButonu;

        private readonly DXErrorProvider hataSaglayici = new();
        private readonly Dictionary<string, Control> alanKontrolleri = new();

        protected DuzenlemeFormuTemel(string baslik, int genislik = 540, int yukseklik = 520)
        {
            Text = baslik;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(genislik, yukseklik);

            Duzen = new FormDuzeni();

            var altPanel = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = 62,
                BorderStyle = BorderStyles.NoBorder
            };

            var butonlar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 12, 16, 0),
                BackColor = Color.Transparent
            };

            KaydetButonu = new SimpleButton { Text = "Kaydet", Size = new Size(130, 38) };
            KaydetButonu.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Onay);
            KaydetButonu.ImageOptions.SvgImageSize = new Size(18, 18);
            KaydetButonu.Appearance.Font = new Font("Segoe UI Semibold", 10f);
            KaydetButonu.Click += (_, _) => KaydetTiklandi();

            IptalButonu = new SimpleButton { Text = "İptal", Size = new Size(110, 38), DialogResult = DialogResult.Cancel };
            IptalButonu.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Iptal);
            IptalButonu.ImageOptions.SvgImageSize = new Size(18, 18);

            butonlar.Controls.Add(KaydetButonu);
            butonlar.Controls.Add(IptalButonu);
            altPanel.Controls.Add(butonlar);

            Controls.Add(Duzen);
            Controls.Add(altPanel);

            AcceptButton = KaydetButonu;
            CancelButton = IptalButonu;
        }

        /// <summary>İş katmanındaki alan adını (ör. "Ad") ekrandaki giriş kutusuyla eşleştirir.</summary>
        protected void AlanEsle(string alan, Control kontrol) => alanKontrolleri[alan] = kontrol;

        /// <summary>Giriş kutularındaki değerleri okuyup iş katmanına kaydettirir.</summary>
        protected abstract void Kaydet();

        private void KaydetTiklandi()
        {
            hataSaglayici.ClearErrors();
            try
            {
                Kaydet();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (DogrulamaHatasi ex)
            {
                if (ex.Alan != null && alanKontrolleri.TryGetValue(ex.Alan, out var kontrol))
                {
                    hataSaglayici.SetError(kontrol, ex.Message);
                    kontrol.Focus();
                }
                Mesaj.Uyari(ex.Message, "Lütfen kontrol edin");
            }
            catch (Exception ex)
            {
                Mesaj.Hata("Kayıt sırasında beklenmeyen bir hata oluştu:\n\n" + ex.Message);
            }
        }

        // Sık kullanılan giriş kutularını hazır ayarlarla oluşturan küçük yardımcılar

        protected static TextEdit MetinKutusu(string? deger, int enFazla, string? ipucu = null)
        {
            var kutu = new TextEdit { Text = deger ?? "" };
            kutu.Properties.MaxLength = enFazla;
            if (ipucu != null)
            {
                kutu.Properties.NullValuePrompt = ipucu;
                kutu.Properties.NullValuePromptShowForEmptyValue = true;
            }
            return kutu;
        }

        protected static SpinEdit SayiKutusu(decimal deger, decimal en, decimal enCok, decimal artis = 1, bool ondalikli = false)
        {
            var kutu = new SpinEdit();
            kutu.Properties.MinValue = en;
            kutu.Properties.MaxValue = enCok;
            kutu.Properties.Increment = artis;
            kutu.Properties.IsFloatValue = ondalikli;
            kutu.Value = Math.Clamp(deger, en, enCok);
            return kutu;
        }

        protected static DateEdit TarihKutusu(DateTime? deger)
        {
            var kutu = new DateEdit();
            kutu.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            kutu.Properties.DisplayFormat.FormatString = "dd MMMM yyyy";
            kutu.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            kutu.Properties.EditFormat.FormatString = "dd.MM.yyyy";
            if (deger.HasValue)
                kutu.DateTime = deger.Value;
            else
                kutu.EditValue = null;
            return kutu;
        }
    }
}
