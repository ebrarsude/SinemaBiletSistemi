using System.ComponentModel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.UI.Forms
{
    [DesignerCategory("")]
    public class MusteriDuzenleForm : DuzenlemeFormuTemel
    {
        private readonly Musteri musteri;
        private readonly MusteriServisi servis = new();

        private readonly TextEdit txtAd;
        private readonly TextEdit txtSoyad;
        private readonly TextEdit txtTelefon;
        private readonly TextEdit txtEposta;
        private readonly DateEdit dtDogum;

        /// <summary>Kaydedilen müşterinin Id'si (bilet satış ekranı yeni müşteriyi seçmek için kullanır).</summary>
        public int KaydedilenId { get; private set; }

        public MusteriDuzenleForm(Musteri? duzenlenecek = null)
            : base(duzenlenecek == null ? "Yeni Müşteri" : $"Müşteri Düzenle – {duzenlenecek.AdSoyad}", 520, 380)
        {
            musteri = duzenlenecek ?? new Musteri();

            txtAd = Duzen.Satir("Ad *", MetinKutusu(musteri.Ad, 50));
            txtSoyad = Duzen.Satir("Soyad *", MetinKutusu(musteri.Soyad, 50));
            txtTelefon = Duzen.Satir("Cep telefonu *", MetinKutusu(musteri.Telefon, 20, "05XX XXX XX XX"));
            txtEposta = Duzen.Satir("E-posta", MetinKutusu(musteri.Eposta, 100, "ornek@mail.com"));
            dtDogum = Duzen.Satir("Doğum tarihi", TarihKutusu(musteri.DogumTarihi));
            dtDogum.Properties.MaxValue = DateTime.Today;
            dtDogum.Properties.NullText = "Belirtilmedi";

            Duzen.BilgiSatiri("Doğum tarihi, çocuk bileti satışında yaş kontrolü için kullanılır. " +
                              "Telefon numarası otomatik olarak 05XX XXX XX XX biçimine getirilir.", 48);
            Duzen.Bitir();

            AlanEsle(nameof(Musteri.Ad), txtAd);
            AlanEsle(nameof(Musteri.Soyad), txtSoyad);
            AlanEsle(nameof(Musteri.Telefon), txtTelefon);
            AlanEsle(nameof(Musteri.Eposta), txtEposta);
            AlanEsle(nameof(Musteri.DogumTarihi), dtDogum);
        }

        protected override void Kaydet()
        {
            musteri.Ad = txtAd.Text;
            musteri.Soyad = txtSoyad.Text;
            musteri.Telefon = txtTelefon.Text;
            musteri.Eposta = txtEposta.Text;
            musteri.DogumTarihi = dtDogum.EditValue == null ? null : dtDogum.DateTime.Date;

            KaydedilenId = servis.Kaydet(musteri);
        }
    }
}
