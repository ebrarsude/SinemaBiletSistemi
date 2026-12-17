using System.ComponentModel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.Guvenlik;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>Giriş yapmış kullanıcının kendi şifresini değiştirdiği pencere.</summary>
    [DesignerCategory("")]
    public class SifreDegistirFormu : DuzenlemeFormuTemel
    {
        private readonly KullaniciServisi servis = new();
        private readonly TextEdit txtEski;
        private readonly TextEdit txtYeni;
        private readonly TextEdit txtTekrar;

        public SifreDegistirFormu()
            : base($"Şifre Değiştir – {Oturum.Aktif?.AdSoyad}", 500, 330)
        {
            IconOptions.SvgImage = Ikonlar.Getir(Ikonlar.Anahtar);

            txtEski = Duzen.Satir("Mevcut şifre *", SifreKutusu());
            txtYeni = Duzen.Satir("Yeni şifre *", SifreKutusu());
            txtTekrar = Duzen.Satir("Yeni şifre (tekrar) *", SifreKutusu());
            Duzen.BilgiSatiri("Şifre en az 6 karakter olmalı, en az bir harf ve bir rakam içermeli, boşluk içermemeli.", 44);
            Duzen.Bitir();

            AlanEsle("EskiSifre", txtEski);
            AlanEsle("YeniSifre", txtYeni);
            AlanEsle("YeniSifreTekrar", txtTekrar);
        }

        private static TextEdit SifreKutusu()
        {
            var kutu = new TextEdit();
            kutu.Properties.UseSystemPasswordChar = true;
            kutu.Properties.MaxLength = 64;
            return kutu;
        }

        protected override void Kaydet()
        {
            servis.SifreDegistir(txtEski.Text, txtYeni.Text, txtTekrar.Text);
            Mesaj.Bilgi("Şifreniz değiştirildi. Bir sonraki girişte yeni şifrenizi kullanın.");
        }
    }
}
