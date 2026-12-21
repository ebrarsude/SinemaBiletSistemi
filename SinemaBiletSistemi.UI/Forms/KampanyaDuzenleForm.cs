using System.ComponentModel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>Kampanya ekleme / düzenleme. Seçilen türe göre yalnızca gerekli alanlar açılır.</summary>
    [DesignerCategory("")]
    public class KampanyaDuzenleForm : DuzenlemeFormuTemel
    {
        private readonly Kampanya kampanya;
        private readonly KampanyaServisi servis = new();

        private readonly TextEdit txtAd;
        private readonly ComboBoxEdit cmbTur;
        private readonly SpinEdit spnYuzde;
        private readonly ComboBoxEdit cmbGun;
        private readonly SpinEdit spnSaat;
        private readonly SpinEdit spnAl;
        private readonly SpinEdit spnOde;
        private readonly DateEdit dtBaslangic;
        private readonly DateEdit dtBitis;
        private readonly CheckEdit chkAktif;
        private readonly MemoEdit memAciklama;
        private readonly LabelControl lblOrnek;

        public int KaydedilenId { get; private set; }

        public KampanyaDuzenleForm(Kampanya? duzenlenecek = null)
            : base(duzenlenecek == null ? "Yeni Kampanya" : $"Kampanya Düzenle – {duzenlenecek.Ad}", 560, 660)
        {
            kampanya = duzenlenecek ?? new Kampanya { Gun = DayOfWeek.Tuesday, SaatOncesi = 14 };

            txtAd = Duzen.Satir("Kampanya adı *", MetinKutusu(kampanya.Ad, 80, "Örn: Salı İndirimi"));

            cmbTur = Duzen.Satir("Tür *", new ComboBoxEdit());
            Secenekler.Doldur(cmbTur, Secenekler.KampanyaTurleri, kampanya.Tur);

            spnYuzde = Duzen.Satir("İndirim (%)", SayiKutusu(kampanya.IndirimYuzde, 1, 90));
            cmbGun = Duzen.Satir("Gün", new ComboBoxEdit());
            Secenekler.Doldur(cmbGun, Secenekler.Gunler, kampanya.Gun ?? DayOfWeek.Tuesday);
            spnSaat = Duzen.Satir("Bu saatten önce", SayiKutusu(kampanya.SaatOncesi ?? 14, 10, 23));
            spnSaat.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Custom;
            spnSaat.Properties.DisplayFormat.FormatString = "00':00'";
            spnAl = Duzen.Satir("Al (bilet)", SayiKutusu(kampanya.AlAdet, 2, 10));
            spnOde = Duzen.Satir("Öde (bilet)", SayiKutusu(kampanya.OdeAdet, 1, 9));

            dtBaslangic = Duzen.Satir("Başlangıç *", TarihKutusu(kampanya.BaslangicTarihi));
            dtBitis = Duzen.Satir("Bitiş", TarihKutusu(kampanya.BitisTarihi));
            dtBitis.Properties.NullText = "Süresiz";
            dtBitis.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;

            chkAktif = Duzen.Satir("Durum", new CheckEdit { Text = "Aktif (satışta uygulanır)", Checked = kampanya.Aktif });
            memAciklama = Duzen.Satir("Açıklama", new MemoEdit { Text = kampanya.Aciklama ?? "" }, 60);
            memAciklama.Properties.MaxLength = 300;

            lblOrnek = Duzen.BilgiSatiri("", 40);
            lblOrnek.Appearance.ForeColor = Color.FromArgb(60, 192, 116);
            Duzen.BilgiSatiri("Bir satışta kampanyalar birleşmez; müşteri için en avantajlı olan otomatik seçilir.", 34);
            Duzen.Bitir();

            AlanEsle(nameof(Kampanya.Ad), txtAd);
            AlanEsle(nameof(Kampanya.Tur), cmbTur);
            AlanEsle(nameof(Kampanya.IndirimYuzde), spnYuzde);
            AlanEsle(nameof(Kampanya.Gun), cmbGun);
            AlanEsle(nameof(Kampanya.SaatOncesi), spnSaat);
            AlanEsle(nameof(Kampanya.AlAdet), spnAl);
            AlanEsle(nameof(Kampanya.OdeAdet), spnOde);
            AlanEsle(nameof(Kampanya.BitisTarihi), dtBitis);
            AlanEsle(nameof(Kampanya.Aciklama), memAciklama);

            cmbTur.SelectedIndexChanged += (_, _) => AlanlariAyarla();
            foreach (var kutu in new BaseEdit[] { spnYuzde, cmbGun, spnSaat, spnAl, spnOde })
                kutu.EditValueChanged += (_, _) => OrnegiGuncelle();
            AlanlariAyarla();
        }

        private KampanyaTuru SeciliTur => Secenekler.Deger(cmbTur, KampanyaTuru.GunIndirimi);

        /// <summary>Yalnızca seçilen türün kullandığı alanlar açık kalır.</summary>
        private void AlanlariAyarla()
        {
            var tur = SeciliTur;
            spnYuzde.Enabled = tur != KampanyaTuru.AlOde;
            cmbGun.Enabled = tur == KampanyaTuru.GunIndirimi;
            spnSaat.Enabled = tur == KampanyaTuru.MatineIndirimi;
            spnAl.Enabled = spnOde.Enabled = tur == KampanyaTuru.AlOde;
            OrnegiGuncelle();
        }

        private void OrnegiGuncelle()
        {
            var ornek = FormdanOku(new Kampanya());
            lblOrnek.Text = $"Kural: {ornek.KosulMetni}";
        }

        private Kampanya FormdanOku(Kampanya hedef)
        {
            hedef.Tur = SeciliTur;
            hedef.IndirimYuzde = (int)spnYuzde.Value;
            hedef.Gun = hedef.Tur == KampanyaTuru.GunIndirimi ? Secenekler.Deger(cmbGun, DayOfWeek.Tuesday) : null;
            hedef.SaatOncesi = hedef.Tur == KampanyaTuru.MatineIndirimi ? (int)spnSaat.Value : null;
            hedef.AlAdet = (int)spnAl.Value;
            hedef.OdeAdet = (int)spnOde.Value;
            return hedef;
        }

        protected override void Kaydet()
        {
            FormdanOku(kampanya);
            kampanya.Ad = txtAd.Text;
            kampanya.BaslangicTarihi = dtBaslangic.EditValue == null ? DateTime.Today : dtBaslangic.DateTime.Date;
            kampanya.BitisTarihi = dtBitis.EditValue == null ? null : dtBitis.DateTime.Date;
            kampanya.Aktif = chkAktif.Checked;
            kampanya.Aciklama = memAciklama.Text;
            KaydedilenId = servis.Kaydet(kampanya);
        }
    }
}
