using System.ComponentModel;
using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Helpers;
using ChartControl = DevExpress.XtraCharts.ChartControl;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Raporlar: günlük satış, film gelirleri, salon doluluğu ve bilet türü dağılımı.
    /// Her rapor bir grafik ve bir tablodan oluşur; tablo Excel / PDF olarak dışa aktarılabilir ve yazdırılabilir.
    /// </summary>
    [DesignerCategory("")]
    public class RaporlarModulu : ModulTemel
    {
        private readonly RaporServisi servis = new();
        private readonly DateEdit dtBaslangic;
        private readonly DateEdit dtBitis;
        private readonly XtraTabControl sekmeler;
        private readonly LabelControl lblOzet;

        private readonly List<(XtraTabPage Sayfa, GridControl Grid, string DosyaAdi)> raporlar = new();

        private readonly (GridControl Grid, GridView View, ChartControl Grafik) gunluk;
        private readonly (GridControl Grid, GridView View, ChartControl Grafik) film;
        private readonly (GridControl Grid, GridView View, ChartControl Grafik) salon;
        private readonly (GridControl Grid, GridView View, ChartControl Grafik) tur;

        public RaporlarModulu()
            : base("Raporlar", "Tarih aralığı seçip raporları görüntüleyin. Açık olan raporu Excel'e, PDF'e aktarabilir ya da yazdırabilirsiniz.")
        {
            dtBaslangic = AracEkle(TarihKutusu(DateTime.Today.AddDays(-6)), 130, "Başlangıç:");
            dtBitis = AracEkle(TarihKutusu(DateTime.Today), 130, "Bitiş:");
            Buton("Son 7 Gün", Ikonlar.Seans, () => AraligiAyarla(DateTime.Today.AddDays(-6), DateTime.Today));
            Buton("Bu Ay", Ikonlar.Seans, () => AraligiAyarla(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today));
            Buton("Raporla", Ikonlar.Rapor, Yenile);
            Ayrac();
            Buton("Excel'e Aktar", Ikonlar.Excel, () => DisaAktar(excel: true));
            Buton("PDF'e Aktar", Ikonlar.Pdf, () => DisaAktar(excel: false));
            Buton("Yazdır / Önizle", Ikonlar.Yazdir, () => AktifRapor().Grid.ShowRibbonPrintPreview());

            sekmeler = new XtraTabControl { Dock = DockStyle.Fill };

            // 1) Günlük satış
            gunluk = RaporSayfasi("Günlük Satış", "GunlukSatis",
                GrafikYardimcisi.SutunGrafigi("Günlere Göre Ciro", nameof(GunlukSatis.Gun), nameof(GunlukSatis.Ciro), "Ciro", "{V:c0}"));
            GridYardimcisi.TarihKolonu(gunluk.View, nameof(GunlukSatis.Tarih), "Tarih", 140, "dd MMMM yyyy, dddd");
            var gBilet = GridYardimcisi.SayiKolonu(gunluk.View, nameof(GunlukSatis.BiletSayisi), "Satılan Bilet", 110);
            var gCiro = GridYardimcisi.ParaKolonu(gunluk.View, nameof(GunlukSatis.Ciro), "Ciro", 130);
            GridYardimcisi.AltToplam(gunluk.View, gBilet, SummaryItemType.Sum, "{0:n0}");
            GridYardimcisi.AltToplam(gunluk.View, gCiro, SummaryItemType.Sum, "{0:c2}");

            // 2) Film gelirleri
            film = RaporSayfasi("Film Gelirleri", "FilmGelirleri",
                GrafikYardimcisi.HalkaGrafigi("Filmlere Göre Ciro Payı", nameof(FilmGeliri.FilmAdi), nameof(FilmGeliri.Ciro), "Ciro"));
            GridYardimcisi.Kolon(film.View, nameof(FilmGeliri.FilmAdi), "Film", 220);
            GridYardimcisi.Kolon(film.View, nameof(FilmGeliri.TurAdi), "Tür", 100);
            GridYardimcisi.SayiKolonu(film.View, nameof(FilmGeliri.SeansSayisi), "Seans", 70);
            var fBilet = GridYardimcisi.SayiKolonu(film.View, nameof(FilmGeliri.BiletSayisi), "Bilet", 70);
            var fCiro = GridYardimcisi.ParaKolonu(film.View, nameof(FilmGeliri.Ciro), "Ciro", 120);
            GridYardimcisi.YuzdeKolonu(film.Grid, film.View, nameof(FilmGeliri.OrtalamaDolulukYuzde), "Ort. Doluluk", 130);
            GridYardimcisi.AltToplam(film.View, fBilet, SummaryItemType.Sum, "{0:n0}");
            GridYardimcisi.AltToplam(film.View, fCiro, SummaryItemType.Sum, "{0:c2}");

            // 3) Salon doluluğu
            salon = RaporSayfasi("Salon Doluluğu", "SalonDolulugu",
                GrafikYardimcisi.SutunGrafigi("Salonlara Göre Doluluk (%)", nameof(SalonDolulugu.SalonAdi), nameof(SalonDolulugu.DolulukYuzde), "Doluluk", "%{V}"));
            GridYardimcisi.Kolon(salon.View, nameof(SalonDolulugu.SalonAdi), "Salon", 150);
            GridYardimcisi.Kolon(salon.View, nameof(SalonDolulugu.TipAdi), "Tip", 70);
            GridYardimcisi.SayiKolonu(salon.View, nameof(SalonDolulugu.SeansSayisi), "Seans", 70);
            GridYardimcisi.SayiKolonu(salon.View, nameof(SalonDolulugu.ToplamKapasite), "Toplam Koltuk", 100);
            var sBilet = GridYardimcisi.SayiKolonu(salon.View, nameof(SalonDolulugu.SatilanBilet), "Satılan", 80);
            var sCiro = GridYardimcisi.ParaKolonu(salon.View, nameof(SalonDolulugu.Ciro), "Ciro", 120);
            GridYardimcisi.YuzdeKolonu(salon.Grid, salon.View, nameof(SalonDolulugu.DolulukYuzde), "Doluluk", 140);
            GridYardimcisi.AltToplam(salon.View, sBilet, SummaryItemType.Sum, "{0:n0}");
            GridYardimcisi.AltToplam(salon.View, sCiro, SummaryItemType.Sum, "{0:c2}");

            // 4) Bilet türleri
            tur = RaporSayfasi("Bilet Türleri", "BiletTurleri",
                GrafikYardimcisi.HalkaGrafigi("Bilet Türü Dağılımı", nameof(BiletTuruDagilimi.TurAdi), nameof(BiletTuruDagilimi.BiletSayisi), "Bilet"));
            GridYardimcisi.Kolon(tur.View, nameof(BiletTuruDagilimi.TurAdi), "Bilet Türü", 150);
            var tBilet = GridYardimcisi.SayiKolonu(tur.View, nameof(BiletTuruDagilimi.BiletSayisi), "Bilet Sayısı", 100);
            var tCiro = GridYardimcisi.ParaKolonu(tur.View, nameof(BiletTuruDagilimi.Ciro), "Ciro", 120);
            GridYardimcisi.AltToplam(tur.View, tBilet, SummaryItemType.Sum, "{0:n0}");
            GridYardimcisi.AltToplam(tur.View, tCiro, SummaryItemType.Sum, "{0:c2}");

            lblOzet = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.None,
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(4, 0, 0, 6)
            };
            lblOzet.Appearance.Font = new Font("Segoe UI Semibold", 10.5f);
            lblOzet.Appearance.ForeColor = Color.FromArgb(46, 125, 230);

            var kapsayici = new PanelControl { BorderStyle = BorderStyles.NoBorder };
            kapsayici.Controls.Add(sekmeler);
            kapsayici.Controls.Add(lblOzet);
            IcerikEkle(kapsayici);
        }

        private static DateEdit TarihKutusu(DateTime deger)
        {
            var kutu = new DateEdit { DateTime = deger };
            kutu.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            kutu.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            return kutu;
        }

        /// <summary>Üstte grafik, altta tablo bulunan bir rapor sekmesi oluşturur.</summary>
        private (GridControl, GridView, ChartControl) RaporSayfasi(string baslik, string dosyaAdi, ChartControl grafik)
        {
            var (grid, view) = GridYardimcisi.Olustur(aramaPaneli: false);

            var bolme = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 290 };
            bolme.Panel1.Controls.Add(grafik);
            bolme.Panel2.Controls.Add(grid);

            var sayfa = new XtraTabPage { Text = baslik };
            sayfa.Controls.Add(bolme);
            sekmeler.TabPages.Add(sayfa);

            raporlar.Add((sayfa, grid, dosyaAdi));
            return (grid, view, grafik);
        }

        private void AraligiAyarla(DateTime baslangic, DateTime bitis)
        {
            dtBaslangic.DateTime = baslangic;
            dtBitis.DateTime = bitis;
            Yenile();
        }

        public override void Yenile()
        {
            var bas = dtBaslangic.DateTime.Date;
            var bit = dtBitis.DateTime.Date;

            var gunlukVeri = servis.GunlukSatislar(bas, bit);
            var filmVeri = servis.FilmGelirleri(bas, bit);
            var salonVeri = servis.SalonDoluluklari(bas, bit);
            var turVeri = servis.BiletTuruDagilimlari(bas, bit);

            gunluk.Grid.DataSource = gunlukVeri;
            GrafikYardimcisi.VeriBagla(gunluk.Grafik, gunlukVeri);
            film.Grid.DataSource = filmVeri;
            GrafikYardimcisi.VeriBagla(film.Grafik, filmVeri.Where(f => f.Ciro > 0).ToList());
            salon.Grid.DataSource = salonVeri;
            GrafikYardimcisi.VeriBagla(salon.Grafik, salonVeri);
            tur.Grid.DataSource = turVeri;
            GrafikYardimcisi.VeriBagla(tur.Grafik, turVeri);

            int toplamBilet = gunlukVeri.Sum(g => g.BiletSayisi);
            decimal toplamCiro = gunlukVeri.Sum(g => g.Ciro);
            var enIyiFilm = filmVeri.FirstOrDefault();
            lblOzet.Text =
                $"{bas:dd.MM.yyyy} – {bit:dd.MM.yyyy}   •   Satılan bilet: {toplamBilet:n0}   •   Ciro: {toplamCiro:c2}" +
                (enIyiFilm != null ? $"   •   En çok kazandıran film: {enIyiFilm.FilmAdi}" : "");
        }

        private (XtraTabPage Sayfa, GridControl Grid, string DosyaAdi) AktifRapor()
        {
            foreach (var rapor in raporlar)
            {
                if (rapor.Sayfa == sekmeler.SelectedTabPage)
                    return rapor;
            }
            return raporlar[0];
        }

        private void DisaAktar(bool excel)
        {
            var rapor = AktifRapor();
            GridYardimcisi.DisaAktar(rapor.Grid, $"Rapor_{rapor.DosyaAdi}", excel);
        }
    }
}
