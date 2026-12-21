using System.ComponentModel;
using DevExpress.Data;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Forms;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Kampanya yönetimi (yalnızca yönetici): gün indirimi, matine indirimi, X al Y öde.
    /// Satışta en avantajlı geçerli kampanya otomatik uygulanır.
    /// </summary>
    [DesignerCategory("")]
    public class KampanyalarModulu : ModulTemel
    {
        private readonly KampanyaServisi servis = new();
        private readonly GridControl grid;
        private readonly GridView view;

        public KampanyalarModulu()
            : base("Kampanyalar", "İndirim kampanyalarını yönetin. Satışta müşteri için en avantajlı kampanya otomatik uygulanır; kampanyalar birleşmez.")
        {
            Buton("Yeni Kampanya", Ikonlar.Ekle, YeniKampanya);
            Buton("Düzenle", Ikonlar.Duzenle, Duzenle);
            Buton("Aktif / Pasif Yap", Ikonlar.Kampanya, AktiflikDegistir);
            Buton("Sil", Ikonlar.Sil, Sil);
            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);

            var (g, v) = GridYardimcisi.Olustur();
            grid = g;
            view = v;
            GridYardimcisi.Kolon(view, nameof(Kampanya.Ad), "Kampanya", 170);
            GridYardimcisi.Kolon(view, nameof(Kampanya.TurAdi), "Tür", 170);
            GridYardimcisi.Kolon(view, nameof(Kampanya.KosulMetni), "Kural", 260);
            GridYardimcisi.Kolon(view, nameof(Kampanya.TarihAraligi), "Geçerlilik", 170);
            GridYardimcisi.Kolon(view, nameof(Kampanya.DurumMetni), "Durum", 100);
            GridYardimcisi.AltToplam(view, view.Columns[nameof(Kampanya.Ad)], SummaryItemType.Count, "{0} kampanya");

            view.RowCellStyle += (_, e) =>
            {
                if (view.GetRow(e.RowHandle) is not Kampanya k || e.Column.FieldName != nameof(Kampanya.DurumMetni))
                    return;
                e.Appearance.ForeColor = k.DurumMetni == "Geçerli" ? Color.FromArgb(60, 192, 116)
                                       : k.DurumMetni == "Pasif" ? Color.Gray
                                       : Color.FromArgb(230, 150, 40);
                e.Appearance.FontStyleDelta = FontStyle.Bold;
            };
            view.DoubleClick += (_, _) => GuvenliCalistir(Duzenle);
            IcerikEkle(grid);
        }

        public override void Yenile()
        {
            int? seciliId = GridYardimcisi.SeciliSatir<Kampanya>(view)?.Id;
            grid.DataSource = servis.Listele();
            if (seciliId.HasValue)
                GridYardimcisi.SatiraGit<Kampanya>(view, k => k.Id == seciliId.Value);
        }

        private Kampanya? Secili(string islem)
        {
            var secili = GridYardimcisi.SeciliSatir<Kampanya>(view);
            if (secili == null)
                Mesaj.Bilgi($"Lütfen {islem} kampanyayı seçin.");
            return secili;
        }

        private void YeniKampanya()
        {
            using var form = new KampanyaDuzenleForm();
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
            {
                Yenile();
                GridYardimcisi.SatiraGit<Kampanya>(view, k => k.Id == form.KaydedilenId);
            }
        }

        private void Duzenle()
        {
            var secili = Secili("düzenlemek istediğiniz");
            if (secili == null) return;
            var kampanya = servis.Getir(secili.Id);
            if (kampanya == null)
            {
                Mesaj.Uyari("Kampanya bulunamadı.");
                Yenile();
                return;
            }
            using var form = new KampanyaDuzenleForm(kampanya);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void AktiflikDegistir()
        {
            var secili = Secili("durumunu değiştirmek istediğiniz");
            if (secili == null) return;
            servis.AktiflikDegistir(secili.Id);
            Yenile();
        }

        private void Sil()
        {
            var secili = Secili("silmek istediğiniz");
            if (secili == null) return;
            if (!Mesaj.Onay($"\"{secili.Ad}\" kampanyası silinsin mi?\nDaha önce satılmış biletlerin fiyatları değişmez."))
                return;
            servis.Sil(secili.Id);
            Yenile();
        }
    }
}
