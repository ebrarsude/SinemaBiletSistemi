using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Henüz geliştirilmemiş modüller için geçici ekran.
    /// İlgili adım tamamlandığında yerini gerçek modül ekranı alacak.
    /// </summary>
    [DesignerCategory("")] // Kodla oluşturulan ekran; tasarımcıda açılmasın
    public class YapimAsamasindaControl : XtraUserControl
    {
        public YapimAsamasindaControl(string modulAdi, int adimNo)
        {
            Dock = DockStyle.Fill;

            var mesaj = new LabelControl
            {
                Text = $"{modulAdi}\n\nBu modül {adimNo}. adımda eklenecek.",
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Fill
            };
            mesaj.Appearance.Font = new Font("Segoe UI", 14f);
            mesaj.Appearance.ForeColor = Color.Gray;
            mesaj.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            mesaj.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            Controls.Add(mesaj);
        }
    }
}
