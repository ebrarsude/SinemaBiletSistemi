using System.ComponentModel;
using DevExpress.XtraEditors;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// Düzenleme pencerelerinde "etiket – giriş kutusu" satırlarını alt alta,
    /// hizalı şekilde dizen iki sütunlu tablo düzeni.
    /// </summary>
    [DesignerCategory("")]
    public class FormDuzeni : TableLayoutPanel
    {
        public FormDuzeni(int etiketGenisligi = 140)
        {
            Dock = DockStyle.Fill;
            ColumnCount = 2;
            RowCount = 0;
            ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, etiketGenisligi));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Padding = new Padding(20, 16, 20, 8);
            BackColor = Color.Transparent;
            AutoScroll = true;
        }

        /// <summary>Yeni bir satır ekler: solda etiket, sağda giriş kutusu.</summary>
        public T Satir<T>(string etiket, T kontrol, int yukseklik = 30) where T : Control
        {
            int satir = RowCount;
            RowCount++;
            RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik + 10));

            var etiketKontrolu = new LabelControl
            {
                Text = etiket,
                Anchor = AnchorStyles.Left
            };

            kontrol.Dock = DockStyle.Fill;
            kontrol.Margin = new Padding(0, 5, 0, 5);

            Controls.Add(etiketKontrolu, 0, satir);
            Controls.Add(kontrol, 1, satir);
            return kontrol;
        }

        /// <summary>İki sütunu kaplayan bilgi satırı ekler (ör. hesaplanan bitiş saati).</summary>
        public LabelControl BilgiSatiri(string metin = "", int yukseklik = 40)
        {
            int satir = RowCount;
            RowCount++;
            RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik));

            var etiket = new LabelControl
            {
                Text = metin,
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Fill
            };
            etiket.Appearance.ForeColor = Color.FromArgb(60, 110, 170);
            etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            Controls.Add(etiket, 0, satir);
            SetColumnSpan(etiket, 2);
            return etiket;
        }

        /// <summary>İki sütunu birden kaplayan, etiketsiz bir satır ekler (ör. kart önizlemesi, onay kutusu).</summary>
        public T GenisSatir<T>(T kontrol, int yukseklik = 30) where T : Control
        {
            int satir = RowCount;
            RowCount++;
            RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik + 10));
            kontrol.Dock = DockStyle.Fill;
            kontrol.Margin = new Padding(0, 5, 0, 5);
            Controls.Add(kontrol, 0, satir);
            SetColumnSpan(kontrol, 2);
            return kontrol;
        }

        /// <summary>Son satırdan sonra kalan boşluğu doldurur, böylece satırlar yukarıda toplanır.</summary>
        public void Bitir()
        {
            RowCount++;
            RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        }
    }
}
