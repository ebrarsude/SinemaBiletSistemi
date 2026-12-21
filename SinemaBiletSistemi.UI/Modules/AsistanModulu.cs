using System.ComponentModel;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.YapayZeka;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Yapay zekâ destekli film öneri asistanı (gişe tarafı).
    /// Gişe görevlisi müşterinin isteğini yazar; asistan vizyondaki filmler ve yaklaşan seanslar arasından öneri yapar.
    /// Sohbet kısmı müşteri ekranıyla ortak olan AsistanPaneli kontrolüdür.
    /// </summary>
    [DesignerCategory("")]
    public class AsistanModulu : ModulTemel
    {
        private static readonly string[] HazirSorular =
        {
            "Bu akşam aksiyon filmi izlemek istiyorum",
            "Çocuklarla izleyebileceğimiz bir film",
            "2 saatten kısa bir komedi var mı?",
            "En yüksek puanlı film hangisi?",
            "Sevgilimle romantik bir film",
            "Bilim kurgu seviyorum, ne önerirsin?"
        };

        public AsistanModulu(IOneriServisi oneriServisi)
            : base("Yapay Zekâ Asistanı", "Müşterinin isteğini yazın; asistan vizyondaki filmler ve yaklaşan seanslar arasından öneri yapsın.")
        {
            var panel = new AsistanPaneli(
                oneriServisi,
                "Merhaba! Ben film öneri asistanınızım. Müşterinin ne izlemek istediğini yazın; " +
                "vizyondaki filmler ve önümüzdeki günlerin seansları arasından en uygun olanları önereyim." +
                (oneriServisi.CevrimiciMi ? "" : "\nappsettings.json dosyasına Gemini API anahtarı eklenirse yapay zekâ modeliyle daha doğal yanıtlar verebilirim."),
                HazirSorular,
                "Örn: Yarın akşam ailece izleyebileceğimiz, 2 saatten kısa bir film...");

            Buton("Sohbeti Temizle", Ikonlar.Sil, panel.Temizle);
            var lblDurum = AracEkle(new LabelControl(), 520);
            string motor = $"Kullanılan motor: {oneriServisi.Ad}";
            lblDurum.Text = motor;
            lblDurum.Appearance.ForeColor = oneriServisi.CevrimiciMi ? Color.FromArgb(60, 192, 116) : Color.FromArgb(230, 150, 40);
            panel.DurumDegisti += (_, durum) => lblDurum.Text = string.IsNullOrEmpty(durum) ? motor : durum;

            IcerikEkle(panel);
        }
    }
}
