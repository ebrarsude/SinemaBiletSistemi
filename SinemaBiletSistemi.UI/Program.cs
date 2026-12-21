using System.IO;
using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Ayarlar;
using SinemaBiletSistemi.Business.YapayZeka;
using SinemaBiletSistemi.UI.Forms;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın giriş noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Tarih, para birimi (₺) ve sayı biçimleri Türkçe olsun
            var turkce = new CultureInfo("tr-TR");
            CultureInfo.DefaultThreadCurrentCulture = turkce;
            CultureInfo.DefaultThreadCurrentUICulture = turkce;
            Thread.CurrentThread.CurrentCulture = turkce;
            Thread.CurrentThread.CurrentUICulture = turkce;

            ApplicationConfiguration.Initialize();

            // DevExpress görünüm ayarları: modern "WXI" teması
            // Varsayılan görünüm: koyu tema (WXI – Darkness paleti). Görünüm menüsünden değiştirilebilir.
            UserLookAndFeel.Default.SetSkinStyle("WXI", "Darkness");
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);

            // Ayarlar (veritabanı yolu, yapay zekâ API anahtarı) appsettings.json dosyasından okunur
            var ayarlar = UygulamaAyarlari.Yukle(Path.Combine(AppContext.BaseDirectory, "appsettings.json"));

            // Açılış ekranı gösterilirken veritabanı arka planda hazırlanır
            var hata = AcilisEkrani.Calistir(() => VeritabaniBaslatici.Baslat(ayarlar.ConnectionStrings.SinemaDb));
            if (hata != null)
            {
                XtraMessageBox.Show(
                    "Veritabanı hazırlanırken bir hata oluştu, uygulama başlatılamıyor:\n\n" + hata.Message,
                    Marka.Ad, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                // Giriş ekranı → ana pencere döngüsü.
                // Personel girişi → ana pencere, "Müşteri olarak devam et" → bilet kiosku.
                // Kullanıcı "Çıkış Yap" derse tekrar giriş ekranına dönülür;
                // giriş ekranı veya ana pencere kapatılırsa uygulama sona erer.
                while (true)
                {
                    DialogResult secim;
                    using (var giris = new GirisFormu())
                        secim = giris.ShowDialog();

                    // Müşteri modu: şifresiz bilet satın alma ekranı
                    if (secim == DialogResult.Yes)
                    {
                        using var kiosk = new MusteriKioskFormu(OneriServisiFabrikasi.Olustur(ayarlar.YapayZeka));
                        Application.Run(kiosk);
                        if (kiosk.GiriseDon)
                            continue;
                        break;
                    }

                    if (secim != DialogResult.OK)
                        break;

                    using var anaPencere = new MainForm(ayarlar);
                    Application.Run(anaPencere);

                    if (!anaPencere.CikisYapildi)
                        break;
                }
            }
            catch (Exception ex)
            {
                // Beklenmeyen bir hata olursa uygulama sessizce kapanmasın, kullanıcıya bilgi verilsin
                XtraMessageBox.Show(
                    "Beklenmeyen bir hata oluştu:\n\n" + ex.Message,
                    Marka.Ad, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
