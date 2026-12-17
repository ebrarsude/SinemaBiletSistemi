using System.ComponentModel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>Yönetici tarafından kullanıcı ekleme / düzenleme penceresi.</summary>
    [DesignerCategory("")]
    public class KullaniciDuzenleForm : DuzenlemeFormuTemel
    {
        private readonly Kullanici kullanici;
        private readonly KullaniciServisi servis = new();

        private readonly TextEdit txtKullaniciAdi;
        private readonly TextEdit txtAdSoyad;
        private readonly ComboBoxEdit cmbRol;
        private readonly CheckEdit chkAktif;
        private readonly TextEdit txtSifre;
        private readonly TextEdit txtSifreTekrar;

        public int KaydedilenId { get; private set; }

        public KullaniciDuzenleForm(Kullanici? duzenlenecek = null)
            : base(duzenlenecek == null ? "Yeni Kullanıcı" : $"Kullanıcı Düzenle – {duzenlenecek.AdSoyad}", 540, 450)
        {
            kullanici = duzenlenecek ?? new Kullanici();
            bool yeni = duzenlenecek == null;

            txtKullaniciAdi = Duzen.Satir("Kullanıcı adı *", MetinKutusu(kullanici.KullaniciAdi, 30, "ör. ayse.kaya"));
            txtAdSoyad = Duzen.Satir("Ad soyad *", MetinKutusu(kullanici.AdSoyad, 100));

            cmbRol = Duzen.Satir("Rol *", new ComboBoxEdit());
            Secenekler.Doldur(cmbRol, Secenekler.Roller, kullanici.Rol);

            chkAktif = Duzen.Satir("Durum", new CheckEdit { Text = "Hesap aktif (giriş yapabilir)", Checked = kullanici.Aktif });

            txtSifre = Duzen.Satir(yeni ? "Şifre *" : "Yeni şifre", SifreKutusu(yeni ? null : "Değiştirmeyecekseniz boş bırakın"));
            txtSifreTekrar = Duzen.Satir(yeni ? "Şifre (tekrar) *" : "Yeni şifre (tekrar)", SifreKutusu(null));

            Duzen.BilgiSatiri(
                "Yönetici bütün ekranları kullanır. Gişe görevlisi yalnızca Ana Sayfa, Bilet Satışı, Müşteriler ve " +
                "Yapay Zekâ Asistanı ekranlarını görür. Şifre en az 6 karakter olmalı, harf ve rakam içermeli.", 62);
            Duzen.Bitir();

            AlanEsle(nameof(Kullanici.KullaniciAdi), txtKullaniciAdi);
            AlanEsle(nameof(Kullanici.AdSoyad), txtAdSoyad);
            AlanEsle(nameof(Kullanici.Rol), cmbRol);
            AlanEsle("Sifre", txtSifre);
            AlanEsle("SifreTekrar", txtSifreTekrar);
        }

        private static TextEdit SifreKutusu(string? ipucu)
        {
            var kutu = new TextEdit();
            kutu.Properties.UseSystemPasswordChar = true;
            kutu.Properties.MaxLength = 64;
            if (ipucu != null)
            {
                kutu.Properties.NullValuePrompt = ipucu;
                kutu.Properties.NullValuePromptShowForEmptyValue = true;
            }
            return kutu;
        }

        protected override void Kaydet()
        {
            kullanici.KullaniciAdi = txtKullaniciAdi.Text;
            kullanici.AdSoyad = txtAdSoyad.Text;
            kullanici.Rol = Secenekler.Deger(cmbRol, KullaniciRolu.GiseGorevlisi);
            kullanici.Aktif = chkAktif.Checked;

            KaydedilenId = servis.Kaydet(kullanici, txtSifre.Text, txtSifreTekrar.Text);
        }
    }
}
