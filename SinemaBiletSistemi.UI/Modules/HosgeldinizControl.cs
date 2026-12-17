using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Uygulama açıldığında ortada görünen karşılama ekranı.
    /// </summary>
    [DesignerCategory("")] // Kodla oluşturulan ekran; tasarımcıda açılmasın
    public class HosgeldinizControl : XtraUserControl
    {
        public HosgeldinizControl()
        {
            Dock = DockStyle.Fill;

            var baslik = new LabelControl
            {
                Text = "🎬 Sinema Bilet Satış ve Koltuk Takip Sistemi",
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Top,
                Height = 70
            };
            baslik.Appearance.Font = new Font("Segoe UI Semibold", 22f);
            baslik.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;

            var altBaslik = new LabelControl
            {
                Text = "Soldaki menüden ya da üstteki şeritten bir modül seçerek başlayın.",
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Top,
                Height = 40
            };
            altBaslik.Appearance.Font = new Font("Segoe UI", 11f);
            altBaslik.Appearance.ForeColor = Color.Gray;
            altBaslik.Appearance.TextOptions.HAlignment = HorzAlignment.Center;

            var bilgi = new LabelControl
            {
                Text =
                    "Modüller\n\n" +
                    "•  Filmler — vizyondaki filmlerin yönetimi\n" +
                    "•  Salonlar ve Koltuklar — salon ve koltuk planları\n" +
                    "•  Seanslar — film, salon, tarih ve fiyat bilgisi\n" +
                    "•  Bilet Satışı — koltuk haritası üzerinden satış\n" +
                    "•  Müşteriler — müşteri kayıtları\n" +
                    "•  Raporlar — satış ve doluluk raporları\n" +
                    "•  Yapay Zekâ Asistanı — film önerisi",
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 30, 0, 0)
            };
            bilgi.Appearance.Font = new Font("Segoe UI", 11f);
            bilgi.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            bilgi.Appearance.TextOptions.VAlignment = VertAlignment.Top;

            // Dock sırası: önce Fill, sonra Top'lar eklenir (son eklenen en üste yerleşir)
            Controls.Add(bilgi);
            Controls.Add(altBaslik);
            Controls.Add(baslik);
        }
    }
}
