using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Forms;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Seans yönetimi: günlere göre seans listesi, ekleme, düzenleme, silme.
    /// </summary>
    [DesignerCategory("")]
    public class SeanslarModulu : ModulTemel
    {
        private readonly SeansServisi servis = new();
        private readonly GridControl grid;
        private readonly GridView view;
        private readonly GridColumn tarihKolonu;
        private readonly DateEdit dtGun;
        private readonly CheckEdit chkTumu;

        public SeanslarModulu()
            : base("Seanslar", "Film gösterim saatlerini yönetin. Aynı salonda çakışan seanslar sistem tarafından engellenir.")
        {
            Buton("Yeni Seans", Ikonlar.Ekle, YeniSeans);
            Buton("Düzenle", Ikonlar.Duzenle, Duzenle);
            Buton("Sil", Ikonlar.Sil, Sil, "Bilet satılmış seans silinemez.");
            Ayrac();

            dtGun = AracEkle(new DateEdit { DateTime = DateTime.Today }, 170, "Gün:");
            dtGun.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            dtGun.Properties.DisplayFormat.FormatString = "dd MMMM yyyy, ddd";
            dtGun.EditValueChanged += (_, _) => GuvenliCalistir(Yenile);

            Buton("◀", Ikonlar.Seans, () => GunDegistir(-1)).Width = 46;
            Buton("Bugün", Ikonlar.Seans, () => dtGun.DateTime = DateTime.Today);
            Buton("▶", Ikonlar.Seans, () => GunDegistir(1)).Width = 46;

            chkTumu = AracEkle(new CheckEdit(), 120);
            chkTumu.Properties.Caption = "Tüm günler";
            chkTumu.CheckedChanged += (_, _) => GuvenliCalistir(Yenile);

            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);
            Buton("Excel'e Aktar", Ikonlar.Excel, () => GridYardimcisi.DisaAktar(grid!, "Seanslar", excel: true));

            var (g, v) = GridYardimcisi.Olustur();
            grid = g;
            view = v;
            tarihKolonu = GridYardimcisi.TarihKolonu(view, nameof(SeansSatiri.Tarih), "Tarih", 110, "dd MMMM yyyy, dddd");
            GridYardimcisi.Kolon(view, nameof(SeansSatiri.Saat), "Saat", 100);
            GridYardimcisi.Kolon(view, nameof(SeansSatiri.FilmAdi), "Film", 220);
            GridYardimcisi.Kolon(view, nameof(SeansSatiri.YasSiniriAdi), "Yaş", 70);
            GridYardimcisi.Kolon(view, nameof(SeansSatiri.SalonAdi), "Salon", 120);
            GridYardimcisi.Kolon(view, nameof(SeansSatiri.SalonTipiAdi), "Tip", 70);
            GridYardimcisi.ParaKolonu(view, nameof(SeansSatiri.Fiyat), "Fiyat", 90);
            GridYardimcisi.Kolon(view, nameof(SeansSatiri.DolulukMetni), "Satılan / Kapasite", 120)
                .AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            GridYardimcisi.YuzdeKolonu(grid, view, nameof(SeansSatiri.DolulukYuzde), "Doluluk", 140);

            view.DoubleClick += (_, _) => GuvenliCalistir(Duzenle);
            view.RowStyle += (_, e) =>
            {
                if (view.GetRow(e.RowHandle) is SeansSatiri s && s.GectiMi)
                    e.Appearance.ForeColor = Color.Gray;
            };

            IcerikEkle(grid);
        }

        private void GunDegistir(int gun)
        {
            chkTumu.Checked = false;
            dtGun.DateTime = dtGun.DateTime.Date.AddDays(gun);
        }

        public override void Yenile()
        {
            int? seciliId = GridYardimcisi.SeciliSatir<SeansSatiri>(view)?.Id;
            bool tumu = chkTumu.Checked;
            dtGun.Enabled = !tumu;

            grid.DataSource = servis.Listele(tumu ? null : dtGun.DateTime.Date);

            // "Tüm günler" seçiliyse seanslar güne göre gruplanır
            tarihKolonu.GroupIndex = tumu ? 0 : -1;
            tarihKolonu.Visible = tumu;
            if (tumu) view.ExpandAllGroups();

            if (seciliId.HasValue)
                GridYardimcisi.SatiraGit<SeansSatiri>(view, s => s.Id == seciliId.Value);
        }

        private void YeniSeans()
        {
            using var form = new SeansDuzenleForm(varsayilanTarih: chkTumu.Checked ? DateTime.Today : dtGun.DateTime);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void Duzenle()
        {
            var secili = GridYardimcisi.SeciliSatir<SeansSatiri>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen düzenlemek istediğiniz seansı seçin.");
                return;
            }

            var seans = servis.Getir(secili.Id);
            if (seans == null)
            {
                Mesaj.Uyari("Seans bulunamadı; silinmiş olabilir.");
                Yenile();
                return;
            }

            using var form = new SeansDuzenleForm(seans);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void Sil()
        {
            var secili = GridYardimcisi.SeciliSatir<SeansSatiri>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen silmek istediğiniz seansı seçin.");
                return;
            }

            if (!Mesaj.Onay($"Bu seans silinsin mi?\n\n{secili.Ozet}"))
                return;

            servis.Sil(secili.Id);
            Yenile();
        }
    }
}
