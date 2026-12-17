using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Forms;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Salon yönetimi: solda salon listesi, sağda seçili salonun koltuk planı.
    /// </summary>
    [DesignerCategory("")]
    public class SalonlarModulu : ModulTemel
    {
        private readonly SalonServisi servis = new();
        private readonly GridControl grid;
        private readonly GridView view;
        private readonly KoltukHaritasiControl harita;
        private readonly LabelControl haritaBasligi;

        public SalonlarModulu()
            : base("Salonlar ve Koltuklar", "Salonları ve koltuk planlarını yönetin. Koltuklar sıra ve koltuk sayısına göre otomatik oluşturulur.")
        {
            Buton("Yeni Salon", Ikonlar.Ekle, YeniSalon);
            Buton("Düzenle", Ikonlar.Duzenle, Duzenle);
            Buton("Sil", Ikonlar.Sil, Sil, "Seansı olan salon silinemez.");
            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);

            var (g, v) = GridYardimcisi.Olustur(aramaPaneli: false);
            grid = g;
            view = v;
            GridYardimcisi.Kolon(view, nameof(SalonSatiri.Ad), "Salon", 150);
            GridYardimcisi.Kolon(view, nameof(SalonSatiri.TipAdi), "Tip", 80);
            GridYardimcisi.SayiKolonu(view, nameof(SalonSatiri.SiraSayisi), "Sıra", 55);
            GridYardimcisi.SayiKolonu(view, nameof(SalonSatiri.SiraBasinaKoltuk), "Koltuk/Sıra", 80);
            GridYardimcisi.SayiKolonu(view, nameof(SalonSatiri.Kapasite), "Kapasite", 70);
            GridYardimcisi.SayiKolonu(view, nameof(SalonSatiri.VipKoltuk), "VIP", 50);
            GridYardimcisi.SayiKolonu(view, nameof(SalonSatiri.EngelliKoltuk), "Engelli", 60);
            GridYardimcisi.SayiKolonu(view, nameof(SalonSatiri.GelecekSeansSayisi), "Gelecek Seans", 95);
            GridYardimcisi.AltToplam(view, view.Columns[nameof(SalonSatiri.Kapasite)],
                DevExpress.Data.SummaryItemType.Sum, "Toplam: {0:n0}");

            view.DoubleClick += (_, _) => GuvenliCalistir(Duzenle);
            view.FocusedRowChanged += (_, _) => GuvenliCalistir(HaritayiGuncelle);

            haritaBasligi = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(8, 0, 0, 0)
            };
            haritaBasligi.Appearance.Font = new Font("Segoe UI Semibold", 11f);

            harita = new KoltukHaritasiControl
            {
                Dock = DockStyle.Fill,
                SecimYapilabilir = false,
                BosMetin = "Koltuk planını görmek için soldan bir salon seçin."
            };

            var bolme = new SplitContainerControl
            {
                Horizontal = true,
                SplitterPosition = 620
            };
            bolme.Panel1.Controls.Add(grid);
            bolme.Panel2.Controls.Add(harita);
            bolme.Panel2.Controls.Add(haritaBasligi);

            IcerikEkle(bolme);
        }

        public override void Yenile()
        {
            int? seciliId = GridYardimcisi.SeciliSatir<SalonSatiri>(view)?.Id;
            grid.DataSource = servis.Listele();
            if (seciliId.HasValue)
                GridYardimcisi.SatiraGit<SalonSatiri>(view, s => s.Id == seciliId.Value);
            HaritayiGuncelle();
        }

        private void HaritayiGuncelle()
        {
            var salon = GridYardimcisi.SeciliSatir<SalonSatiri>(view);
            if (salon == null)
            {
                haritaBasligi.Text = "";
                harita.Yukle(Array.Empty<KoltukDurum>());
                return;
            }

            haritaBasligi.Text = $"{salon.Ad}  •  {salon.TipAdi}  •  {salon.Kapasite} koltuk";
            harita.Yukle(servis.KoltukPlani(salon.Id));
        }

        private void YeniSalon()
        {
            using var form = new SalonDuzenleForm();
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void Duzenle()
        {
            var secili = GridYardimcisi.SeciliSatir<SalonSatiri>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen düzenlemek istediğiniz salonu seçin.");
                return;
            }

            var salon = servis.Getir(secili.Id);
            if (salon == null)
            {
                Mesaj.Uyari("Salon bulunamadı; silinmiş olabilir.");
                Yenile();
                return;
            }

            using var form = new SalonDuzenleForm(salon);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void Sil()
        {
            var secili = GridYardimcisi.SeciliSatir<SalonSatiri>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen silmek istediğiniz salonu seçin.");
                return;
            }

            if (!Mesaj.Onay($"\"{secili.Ad}\" salonu ve {secili.Kapasite} koltuğu silinsin mi?\nBu işlem geri alınamaz."))
                return;

            servis.Sil(secili.Id);
            Yenile();
        }
    }
}
