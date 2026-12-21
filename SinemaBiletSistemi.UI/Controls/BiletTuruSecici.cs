using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Controls
{
    /// <summary>
    /// Seçilen her koltuk için ayrı bilet türü seçtiren liste:
    ///   A5 (VIP)   [Öğrenci ▼]   ₺140,00
    ///   A6         [Tam     ▼]   ₺160,00
    /// Böylece bir satın almada farklı bilet türleri (ör. 2 tam + 1 öğrenci) birlikte alınabilir.
    /// Hem gişe ekranında hem müşteri (kiosk) ekranında kullanılır.
    /// </summary>
    [DesignerCategory("")]
    public class BiletTuruSecici : XtraScrollableControl
    {
        private readonly Dictionary<int, BiletTuru> turler = new();
        private List<KoltukDurum> koltuklar = new();

        /// <summary>Koltuk ve bilet türüne göre fiyatı hesaplayan fonksiyon (ekran tarafından verilir).</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<KoltukDurum, BiletTuru, decimal> FiyatHesapla { get; set; } = (_, _) => 0m;

        /// <summary>Yeni seçilen koltuklara verilecek tür.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public BiletTuru VarsayilanTur { get; set; } = BiletTuru.Tam;

        /// <summary>Bir koltuk eklendiğinde/çıkarıldığında ya da türü değiştiğinde tetiklenir.</summary>
        public event EventHandler? Degisti;

        /// <summary>Koltuk Id → seçilen bilet türü.</summary>
        public IReadOnlyDictionary<int, BiletTuru> Turler => turler;

        public BiletTuruSecici()
        {
            AutoScroll = true;
            Padding = new Padding(0, 2, 6, 2);
        }

        public BiletTuru TurGetir(int koltukId) =>
            turler.TryGetValue(koltukId, out var tur) ? tur : VarsayilanTur;

        public decimal Toplam => koltuklar.Sum(k => FiyatHesapla(k, TurGetir(k.KoltukId)));

        /// <summary>Haritadaki güncel seçime göre satırları yeniden oluşturur; önceki tür seçimleri korunur.</summary>
        public void Guncelle(IEnumerable<KoltukDurum> seciliKoltuklar)
        {
            koltuklar = seciliKoltuklar.OrderBy(k => k.SiraHarfi).ThenBy(k => k.Numara).ToList();

            var seciliIdler = koltuklar.Select(k => k.KoltukId).ToHashSet();
            foreach (int id in turler.Keys.Where(id => !seciliIdler.Contains(id)).ToList())
                turler.Remove(id);
            foreach (var k in koltuklar)
                turler.TryAdd(k.KoltukId, VarsayilanTur);

            SatirlariOlustur();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Seçili bütün koltukların türünü tek seferde değiştirir.</summary>
        public void TumunuAyarla(BiletTuru tur)
        {
            VarsayilanTur = tur;
            foreach (var k in koltuklar)
                turler[k.KoltukId] = tur;
            SatirlariOlustur();
            Degisti?.Invoke(this, EventArgs.Empty);
        }

        private void SatirlariOlustur()
        {
            SuspendLayout();
            foreach (Control eski in Controls.Cast<Control>().ToList())
            {
                Controls.Remove(eski);
                eski.Dispose();
            }

            if (koltuklar.Count == 0)
            {
                var bos = new LabelControl
                {
                    Text = "Haritadan boş koltuklara tıklayın.\nHer koltuk için bilet türünü burada seçebilirsiniz.",
                    Dock = DockStyle.Top,
                    AutoSizeMode = LabelAutoSizeMode.Vertical,
                    Padding = new Padding(4, 8, 4, 8)
                };
                bos.Appearance.ForeColor = Tema.SolukYazi;
                bos.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
                Controls.Add(bos);
                ResumeLayout(true);
                return;
            }

            // Dock = Top satırlar ters sırada eklenir ki ekranda A1, A2, ... sırasıyla görünsün
            for (int i = koltuklar.Count - 1; i >= 0; i--)
                Controls.Add(Satir(koltuklar[i]));
            ResumeLayout(true);
        }

        private Control Satir(KoltukDurum koltuk)
        {
            var satir = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(2, 4, 2, 4), BackColor = Color.Transparent };

            var lblKoltuk = new LabelControl
            {
                Text = koltuk.Tip == KoltukTipi.Normal ? koltuk.Kod : $"{koltuk.Kod} ({koltuk.Tip.Metin()})",
                Dock = DockStyle.Left,
                Width = 92,
                AutoSizeMode = LabelAutoSizeMode.None
            };
            lblKoltuk.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);
            lblKoltuk.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            var lblFiyat = new LabelControl { Dock = DockStyle.Right, Width = 82, AutoSizeMode = LabelAutoSizeMode.None };
            lblFiyat.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);
            lblFiyat.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            lblFiyat.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            var cmbTur = new ComboBoxEdit { Dock = DockStyle.Fill };
            cmbTur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            foreach (var tip in BiletTipi.Tumu)
                cmbTur.Properties.Items.Add(new Secenek<BiletTuru>(tip.Tur, tip.Ad));
            var secili = TurGetir(koltuk.KoltukId);
            cmbTur.SelectedItem = cmbTur.Properties.Items.Cast<Secenek<BiletTuru>>().First(x => x.Deger == secili);
            lblFiyat.Text = FiyatHesapla(koltuk, secili).ToString("c2");

            cmbTur.SelectedIndexChanged += (_, _) =>
            {
                if (cmbTur.SelectedItem is not Secenek<BiletTuru> s) return;
                turler[koltuk.KoltukId] = s.Deger;
                lblFiyat.Text = FiyatHesapla(koltuk, s.Deger).ToString("c2");
                Degisti?.Invoke(this, EventArgs.Empty);
            };

            satir.Controls.Add(cmbTur);
            satir.Controls.Add(lblFiyat);
            satir.Controls.Add(lblKoltuk);
            return satir;
        }
    }
}
