using DevExpress.XtraEditors;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// Kullanıcıya gösterilen bütün mesaj kutuları tek yerden, aynı görünümle gösterilir.
    /// </summary>
    public static class Mesaj
    {
        public static void Bilgi(string mesaj, string baslik = "Bilgi") =>
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Uyari(string mesaj, string baslik = "Uyarı") =>
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Hata(string mesaj, string baslik = "Hata") =>
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static bool Onay(string mesaj, string baslik = "Onay") =>
            XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }
}
