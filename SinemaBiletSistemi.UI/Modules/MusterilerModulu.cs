using System.ComponentModel;
using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Forms;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Müşteri yönetimi: üstte müşteri listesi, altta seçili müşterinin bilet geçmişi.
    /// </summary>
    [DesignerCategory("")]
    public class MusterilerModulu : ModulTemel
    {
        private readonly MusteriServisi servis = new();
        private readonly BiletServisi biletServisi = new();

        private readonly GridControl grid;
        private readonly GridView view;
        private readonly GridControl gecmisGrid;
        private readonly GridView gecmisView;
        private readonly GroupControl gecmisGrubu;

        public MusterilerModulu()
            : base("Müşteriler", "Kayıtlı müşterileri ve bilet geçmişlerini görüntüleyin. Arama kutusuyla ad, telefon ya da e-postaya göre arayın.")
        {
            Buton("Yeni Müşteri", Ikonlar.Ekle, YeniMusteri);
            Buton("Düzenle", Ikonlar.Duzenle, Duzenle);
            Buton("Sil", Ikonlar.Sil, Sil, "Müşteri silinir; satılmış biletleri 'Misafir' satış olarak kalır.");
            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);
            Buton("Excel'e Aktar", Ikonlar.Excel, () => GridYardimcisi.DisaAktar(grid!, "Musteriler", excel: true));

            var (g, v) = GridYardimcisi.Olustur();
            grid = g;
            view = v;
            GridYardimcisi.Kolon(view, nameof(MusteriSatiri.AdSoyad), "Ad Soyad", 170);
            GridYardimcisi.Kolon(view, nameof(MusteriSatiri.Telefon), "Telefon", 120);
            GridYardimcisi.Kolon(view, nameof(MusteriSatiri.Eposta), "E-posta", 190);
            GridYardimcisi.SayiKolonu(view, nameof(MusteriSatiri.Yas), "Yaş", 50);
            GridYardimcisi.SayiKolonu(view, nameof(MusteriSatiri.BiletSayisi), "Bilet", 60);
            var harcama = GridYardimcisi.ParaKolonu(view, nameof(MusteriSatiri.ToplamHarcama), "Toplam Harcama", 120);
            GridYardimcisi.TarihKolonu(view, nameof(MusteriSatiri.SonBiletTarihi), "Son Bilet", 110);
            GridYardimcisi.TarihKolonu(view, nameof(MusteriSatiri.KayitTarihi), "Kayıt Tarihi", 100);
            GridYardimcisi.AltToplam(view, harcama, SummaryItemType.Sum, "Toplam: {0:c2}");
            GridYardimcisi.AltToplam(view, view.Columns[nameof(MusteriSatiri.AdSoyad)], SummaryItemType.Count, "{0} müşteri");

            view.DoubleClick += (_, _) => GuvenliCalistir(Duzenle);
            view.FocusedRowChanged += (_, _) => GuvenliCalistir(GecmisiGuncelle);

            var (gg, gv) = GridYardimcisi.Olustur(aramaPaneli: false);
            gecmisGrid = gg;
            gecmisView = gv;
            GridYardimcisi.TarihKolonu(gecmisView, nameof(BiletSatiri.SeansZamani), "Seans", 140, "dd.MM.yyyy HH:mm");
            GridYardimcisi.Kolon(gecmisView, nameof(BiletSatiri.FilmAdi), "Film", 200);
            GridYardimcisi.Kolon(gecmisView, nameof(BiletSatiri.SalonAdi), "Salon", 120);
            GridYardimcisi.Kolon(gecmisView, nameof(BiletSatiri.KoltukKodu), "Koltuk", 60);
            GridYardimcisi.Kolon(gecmisView, nameof(BiletSatiri.TurAdi), "Bilet Türü", 90);
            var tutar = GridYardimcisi.ParaKolonu(gecmisView, nameof(BiletSatiri.OdenenTutar), "Tutar", 90);
            GridYardimcisi.Kolon(gecmisView, nameof(BiletSatiri.BiletKodu), "Bilet Kodu", 170);
            GridYardimcisi.AltToplam(gecmisView, tutar, SummaryItemType.Sum, "{0:c2}");

            gecmisGrubu = new GroupControl { Text = "Bilet Geçmişi" };
            gecmisGrubu.Controls.Add(gecmisGrid);

            var bolme = new SplitContainerControl { Horizontal = false, SplitterPosition = 330 };
            bolme.Panel1.Controls.Add(grid);
            bolme.Panel2.Controls.Add(gecmisGrubu);
            gecmisGrubu.Dock = DockStyle.Fill;

            IcerikEkle(bolme);
        }

        public override void Yenile()
        {
            int? seciliId = GridYardimcisi.SeciliSatir<MusteriSatiri>(view)?.Id;
            grid.DataSource = servis.Listele();
            if (seciliId.HasValue)
                GridYardimcisi.SatiraGit<MusteriSatiri>(view, m => m.Id == seciliId.Value);
            GecmisiGuncelle();
        }

        private void GecmisiGuncelle()
        {
            var musteri = GridYardimcisi.SeciliSatir<MusteriSatiri>(view);
            if (musteri == null)
            {
                gecmisGrubu.Text = "Bilet Geçmişi";
                gecmisGrid.DataSource = null;
                return;
            }

            gecmisGrubu.Text = $"Bilet Geçmişi – {musteri.AdSoyad}";
            gecmisGrid.DataSource = biletServisi.MusteriBiletleri(musteri.Id);
        }

        private void YeniMusteri()
        {
            using var form = new MusteriDuzenleForm();
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
            {
                Yenile();
                GridYardimcisi.SatiraGit<MusteriSatiri>(view, m => m.Id == form.KaydedilenId);
            }
        }

        private void Duzenle()
        {
            var secili = GridYardimcisi.SeciliSatir<MusteriSatiri>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen düzenlemek istediğiniz müşteriyi seçin.");
                return;
            }

            var musteri = servis.Getir(secili.Id);
            if (musteri == null)
            {
                Mesaj.Uyari("Müşteri bulunamadı; silinmiş olabilir.");
                Yenile();
                return;
            }

            using var form = new MusteriDuzenleForm(musteri);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void Sil()
        {
            var secili = GridYardimcisi.SeciliSatir<MusteriSatiri>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen silmek istediğiniz müşteriyi seçin.");
                return;
            }

            string ek = secili.BiletSayisi > 0
                ? $"\n\nMüşterinin {secili.BiletSayisi} bileti silinmez, 'Misafir' satış olarak raporlarda kalır."
                : "";
            if (!Mesaj.Onay($"{secili.AdSoyad} silinsin mi?{ek}"))
                return;

            servis.Sil(secili.Id);
            Yenile();
        }
    }
}
