using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Forms;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Film yönetimi: filmleri listeleme, ekleme, düzenleme, silme ve dışa aktarma.
    /// </summary>
    [DesignerCategory("")]
    public class FilmlerModulu : ModulTemel
    {
        private readonly FilmServisi servis = new();
        private readonly GridControl grid;
        private readonly GridView view;
        private readonly LabelControl ozetEtiketi;

        public FilmlerModulu()
            : base("Filmler", "Vizyondaki ve arşivdeki filmleri yönetin. Düzenlemek için bir satıra çift tıklayın.")
        {
            Buton("Yeni Film", Ikonlar.Ekle, YeniFilm, "Yeni bir film kaydı oluşturur.");
            Buton("Düzenle", Ikonlar.Duzenle, Duzenle, "Seçili filmin bilgilerini değiştirir.");
            Buton("Sil", Ikonlar.Sil, Sil, "Seçili filmi siler. Seansı olan film silinemez.");
            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);
            Buton("Excel'e Aktar", Ikonlar.Excel, () => GridYardimcisi.DisaAktar(grid!, "Filmler", excel: true));
            Buton("PDF'e Aktar", Ikonlar.Pdf, () => GridYardimcisi.DisaAktar(grid!, "Filmler", excel: false));

            var (g, v) = GridYardimcisi.Olustur();
            grid = g;
            view = v;
            // Küçük afiş resmi (ilk sütun)
            var afisEditoru = new RepositoryItemPictureEdit { SizeMode = PictureSizeMode.Zoom, NullText = " ", ShowMenu = false };
            grid.RepositoryItems.Add(afisEditoru);
            var afisKolonu = view.Columns.AddVisible(nameof(Film.Afis), "Afiş");
            afisKolonu.ColumnEdit = afisEditoru;
            afisKolonu.Width = 56;
            afisKolonu.MinWidth = 50;
            afisKolonu.OptionsColumn.FixedWidth = true;
            afisKolonu.OptionsFilter.AllowFilter = false;
            afisKolonu.OptionsColumn.AllowSort = DefaultBoolean.False;
            view.RowHeight = 72;

            GridYardimcisi.Kolon(view, nameof(Film.Ad), "Film Adı", 230);
            GridYardimcisi.Kolon(view, nameof(Film.TurAdi), "Tür", 100);
            GridYardimcisi.Kolon(view, nameof(Film.SureMetni), "Süre", 90);
            GridYardimcisi.Kolon(view, nameof(Film.YasSiniriAdi), "Yaş Sınırı", 100);
            GridYardimcisi.Kolon(view, nameof(Film.Yonetmen), "Yönetmen", 150);
            GridYardimcisi.TarihKolonu(view, nameof(Film.VizyonTarihi), "Vizyon Tarihi", 110);
            GridYardimcisi.SayiKolonu(view, nameof(Film.Puan), "Puan", 70, "0.0");
            GridYardimcisi.Kolon(view, nameof(Film.VizyondaMi), "Vizyonda", 80);

            view.DoubleClick += (_, _) => GuvenliCalistir(Duzenle);
            view.RowStyle += SatirRengi;
            view.FocusedRowChanged += (_, _) => OzetiGuncelle();

            // Seçili filmin özeti tablonun altında gösterilir
            var ozetPaneli = new PanelControl { Dock = DockStyle.Bottom, Height = 78, BorderStyle = BorderStyles.NoBorder };
            ozetEtiketi = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 8, 10, 8)
            };
            ozetEtiketi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            ozetEtiketi.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            ozetPaneli.Controls.Add(ozetEtiketi);

            var kapsayici = new PanelControl { BorderStyle = BorderStyles.NoBorder };
            kapsayici.Controls.Add(grid);
            kapsayici.Controls.Add(ozetPaneli);
            IcerikEkle(kapsayici);
        }

        public override void Yenile()
        {
            int? seciliId = GridYardimcisi.SeciliSatir<Film>(view)?.Id;
            var filmler = servis.Listele();
            grid.DataSource = filmler;

            if (seciliId.HasValue)
                GridYardimcisi.SatiraGit<Film>(view, f => f.Id == seciliId.Value);
            OzetiGuncelle();
        }

        private void OzetiGuncelle()
        {
            var film = GridYardimcisi.SeciliSatir<Film>(view);
            ozetEtiketi.Text = film == null
                ? "Bir film seçin."
                : $"{film.Ad}  ({film.TurAdi}, {film.SureMetni}, {film.YasSiniriAdi})\n{film.Aciklama ?? "Özet girilmemiş."}";
        }

        private void SatirRengi(object sender, RowStyleEventArgs e)
        {
            if (view.GetRow(e.RowHandle) is not Film film) return;

            if (!film.VizyondaMi)
            {
                e.Appearance.ForeColor = Color.Gray;
            }
            else if (film.VizyonTarihi.Date > DateTime.Today)
            {
                e.Appearance.ForeColor = Color.FromArgb(30, 110, 200); // yakında vizyona girecek
            }
        }

        private void YeniFilm()
        {
            using var form = new FilmDuzenleForm();
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void Duzenle()
        {
            var secili = GridYardimcisi.SeciliSatir<Film>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen düzenlemek istediğiniz filmi seçin.");
                return;
            }

            var film = servis.Getir(secili.Id);
            if (film == null)
            {
                Mesaj.Uyari("Film bulunamadı; silinmiş olabilir.");
                Yenile();
                return;
            }

            using var form = new FilmDuzenleForm(film);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void Sil()
        {
            var secili = GridYardimcisi.SeciliSatir<Film>(view);
            if (secili == null)
            {
                Mesaj.Bilgi("Lütfen silmek istediğiniz filmi seçin.");
                return;
            }

            if (!Mesaj.Onay($"\"{secili.Ad}\" filmi silinsin mi?\nBu işlem geri alınamaz."))
                return;

            servis.Sil(secili.Id);
            Yenile();
        }
    }
}
