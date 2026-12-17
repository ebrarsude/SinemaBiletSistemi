using System.ComponentModel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    [DesignerCategory("")]
    public class FilmDuzenleForm : DuzenlemeFormuTemel
    {
        private readonly Film film;
        private readonly FilmServisi servis = new();

        private readonly TextEdit txtAd;
        private readonly ComboBoxEdit cmbTur;
        private readonly SpinEdit spnSure;
        private readonly ComboBoxEdit cmbYas;
        private readonly TextEdit txtYonetmen;
        private readonly DateEdit dtVizyon;
        private readonly SpinEdit spnPuan;
        private readonly CheckEdit chkVizyonda;
        private readonly MemoEdit memAciklama;

        public FilmDuzenleForm(Film? duzenlenecek = null)
            : base(duzenlenecek == null ? "Yeni Film" : $"Film Düzenle – {duzenlenecek.Ad}", 560, 560)
        {
            film = duzenlenecek ?? new Film
            {
                Tur = FilmTuru.Aksiyon,
                SureDakika = 120,
                YasSiniri = YasSiniri.Yas13,
                Puan = 7,
                VizyonTarihi = DateTime.Today,
                VizyondaMi = true
            };

            txtAd = Duzen.Satir("Film adı *", MetinKutusu(film.Ad, 150, "Örn: Yıldızlararası"));

            cmbTur = Duzen.Satir("Tür *", new ComboBoxEdit());
            Secenekler.Doldur(cmbTur, Secenekler.FilmTurleri, film.Tur);

            spnSure = Duzen.Satir("Süre (dakika) *", SayiKutusu(film.SureDakika, 30, 300, 5));

            cmbYas = Duzen.Satir("Yaş sınırı *", new ComboBoxEdit());
            Secenekler.Doldur(cmbYas, Secenekler.YasSinirlari, film.YasSiniri);

            txtYonetmen = Duzen.Satir("Yönetmen", MetinKutusu(film.Yonetmen, 100));
            dtVizyon = Duzen.Satir("Vizyon tarihi", TarihKutusu(film.VizyonTarihi));
            spnPuan = Duzen.Satir("Puan (0 – 10)", SayiKutusu((decimal)film.Puan, 0, 10, 0.1m, ondalikli: true));
            spnPuan.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            spnPuan.Properties.DisplayFormat.FormatString = "0.0";

            chkVizyonda = Duzen.Satir("Durum", new CheckEdit { Checked = film.VizyondaMi });
            chkVizyonda.Properties.Caption = "Vizyonda (seans açılabilir)";

            memAciklama = Duzen.Satir("Açıklama / Özet", new MemoEdit { Text = film.Aciklama ?? "" }, 110);
            memAciklama.Properties.MaxLength = 1000;

            Duzen.BilgiSatiri("* ile işaretli alanların doldurulması zorunludur.");
            Duzen.Bitir();

            AlanEsle(nameof(Film.Ad), txtAd);
            AlanEsle(nameof(Film.Tur), cmbTur);
            AlanEsle(nameof(Film.SureDakika), spnSure);
            AlanEsle(nameof(Film.Yonetmen), txtYonetmen);
            AlanEsle(nameof(Film.VizyonTarihi), dtVizyon);
            AlanEsle(nameof(Film.Puan), spnPuan);
            AlanEsle(nameof(Film.Aciklama), memAciklama);
        }

        protected override void Kaydet()
        {
            film.Ad = txtAd.Text;
            film.Tur = Secenekler.Deger(cmbTur, film.Tur);
            film.SureDakika = (int)spnSure.Value;
            film.YasSiniri = Secenekler.Deger(cmbYas, film.YasSiniri);
            film.Yonetmen = txtYonetmen.Text;
            film.VizyonTarihi = dtVizyon.EditValue == null ? DateTime.Today : dtVizyon.DateTime.Date;
            film.Puan = Math.Round((double)spnPuan.Value, 1);
            film.VizyondaMi = chkVizyonda.Checked;
            film.Aciklama = memAciklama.Text;

            servis.Kaydet(film);
        }
    }
}
