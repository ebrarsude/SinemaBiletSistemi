using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business;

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
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);

            try
            {
                VeritabaniBaslatici.Baslat();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hazırlanırken bir hata oluştu, uygulama başlatılamıyor:\n\n" + ex.Message,
                    "Sinema Bilet Sistemi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                // Beklenmeyen bir hata olursa uygulama sessizce kapanmasın, kullanıcıya bilgi verilsin
                XtraMessageBox.Show(
                    "Beklenmeyen bir hata oluştu:\n\n" + ex.Message,
                    "Sinema Bilet Sistemi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
