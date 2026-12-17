using System.ComponentModel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    [DesignerCategory("")]
    public class SalonDuzenleForm : DuzenlemeFormuTemel
    {
        private readonly Salon salon;
        private readonly SalonServisi servis = new();

        private readonly TextEdit txtAd;
        private readonly ComboBoxEdit cmbTip;
        private readonly SpinEdit spnSira;
        private readonly SpinEdit spnKoltuk;
        private readonly LabelControl lblBilgi;
        private readonly KoltukHaritasiControl onizleme;

        public SalonDuzenleForm(Salon? duzenlenecek = null)
            : base(duzenlenecek == null ? "Yeni Salon" : $"Salon Düzenle – {duzenlenecek.Ad}", 680, 640)
        {
            salon = duzenlenecek ?? new Salon { Tip = SalonTipi.Standart, SiraSayisi = 8, SiraBasinaKoltuk = 12 };

            txtAd = Duzen.Satir("Salon adı *", MetinKutusu(salon.Ad, 50, "Örn: Salon 5 – IMAX"));

            cmbTip = Duzen.Satir("Salon tipi *", new ComboBoxEdit());
            Secenekler.Doldur(cmbTip, Secenekler.SalonTipleri, salon.Tip);

            spnSira = Duzen.Satir("Sıra sayısı *", SayiKutusu(salon.SiraSayisi, 1, Entities.KoltukPlaniUretici.EnFazlaSira));
            spnKoltuk = Duzen.Satir("Sıra başına koltuk *", SayiKutusu(salon.SiraBasinaKoltuk, 2, Entities.KoltukPlaniUretici.EnFazlaKoltuk));

            lblBilgi = Duzen.BilgiSatiri("", 46);

            onizleme = Duzen.Satir("Koltuk planı\nönizlemesi", new KoltukHaritasiControl(), 270);

            Duzen.Bitir();

            cmbTip.SelectedIndexChanged += (_, _) => OnizlemeyiGuncelle();
            spnSira.EditValueChanged += (_, _) => OnizlemeyiGuncelle();
            spnKoltuk.EditValueChanged += (_, _) => OnizlemeyiGuncelle();

            AlanEsle(nameof(Salon.Ad), txtAd);
            AlanEsle(nameof(Salon.SiraSayisi), spnSira);
            AlanEsle(nameof(Salon.SiraBasinaKoltuk), spnKoltuk);

            OnizlemeyiGuncelle();
        }

        private void OnizlemeyiGuncelle()
        {
            var tip = Secenekler.Deger(cmbTip, SalonTipi.Standart);
            int sira = (int)spnSira.Value;
            int koltuk = (int)spnKoltuk.Value;

            var plan = SalonServisi.OnizlemePlani(tip, sira, koltuk);
            onizleme.Yukle(plan);

            int vip = plan.Count(k => k.Tip == KoltukTipi.VIP);
            int engelli = plan.Count(k => k.Tip == KoltukTipi.Engelli);
            string uyari = salon.Id > 0
                ? "\nNot: Bilet satılmış bir salonun planı değiştirilemez."
                : "";
            lblBilgi.Text = $"Kapasite: {plan.Count} koltuk  (VIP: {vip}, Engelli: {engelli}). " +
                            $"Koltuklar kayıt sırasında otomatik oluşturulur.{uyari}";
        }

        protected override void Kaydet()
        {
            salon.Ad = txtAd.Text;
            salon.Tip = Secenekler.Deger(cmbTip, salon.Tip);
            salon.SiraSayisi = (int)spnSira.Value;
            salon.SiraBasinaKoltuk = (int)spnKoltuk.Value;

            servis.Kaydet(salon);
        }
    }
}
