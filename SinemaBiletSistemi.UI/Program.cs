using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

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
            ApplicationConfiguration.Initialize();

            // DevExpress görünüm ayarları: modern "WXI" teması
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                // Beklenmeyen bir hata olursa uygulama sessizce kapanmasın, kullanıcıya bilgi verilsin
                XtraMessageBox.Show(
                    "Beklenmeyen bir hata oluştu:\n\n" + ex.Message,
                    "Sinema Bilet Sistemi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
