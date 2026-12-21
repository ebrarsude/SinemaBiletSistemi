using System.ComponentModel;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Guvenlik;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;
using ChartControl = DevExpress.XtraCharts.ChartControl;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Ana sayfa (gösterge paneli): günün özet kartları, son 7 günün satış grafiği,
    /// bilet türü dağılımı ve bugünün seansları.
    /// </summary>
    [DesignerCategory("")]
    public class AnaSayfaModulu : ModulTemel
    {
        private readonly RaporServisi raporServisi = new();
        private readonly SeansServisi seansServisi = new();
        private readonly Action<string>? modulAc;
        private readonly Action<int>? filmIcinBiletSat;

        private readonly KpiKarti kartSeans, kartBilet, kartCiro, kartDoluluk, kartFilm, kartMusteri;
        private readonly ChartControl satisGrafigi;
        private readonly ChartControl turGrafigi;
        private readonly GridControl seansGrid;
        private readonly GridView seansView;

        // Ekran boyutuna göre yeniden düzenlenen alanlar
        private readonly XtraScrollableControl kaydirmaAlani;
        private readonly Panel sayfa;
        private readonly TableLayoutPanel kartlar;
        private readonly GroupControl seansGrubu;
        private readonly KpiKarti[] tumKartlar;
        private int kartSutunSayisi;

        private readonly HosGeldinBandi bant;
        private readonly FlowLayoutPanel afisSeridi;
        private readonly GroupControl filmGrubu;

        private const int KartYuksekligi = 112;
        private const int EnAzGrafikYuksekligi = 270;
        private const int SeansAlaniYuksekligi = 290;
        private const int BantYuksekligi = 158;
        private const int FilmAlaniYuksekligi = FilmAfisiKarti.KartYuksekligi + 56;

        public AnaSayfaModulu(Action<string>? modulAc = null, Action<int>? filmIcinBiletSat = null)
            : base("Ana Sayfa", "Günün özeti, vizyondaki filmler ve bugünün seansları.")
        {
            this.modulAc = modulAc;
            this.filmIcinBiletSat = filmIcinBiletSat;
            BaslikBandiniGizle(); // Ana sayfanın kendi büyük karşılama bandı var

            Buton("Bilet Sat", Ikonlar.Bilet, () => this.modulAc?.Invoke("Bilet Satışı"), "Bilet satış ekranını açar.");
            // Kısayollar yalnızca kullanıcının yetkisi olan ekranlar için gösterilir
            if (Oturum.Erisebilir(Ekran.Seanslar))
                Buton("Yeni Seans", Ikonlar.Seans, () => this.modulAc?.Invoke("Seanslar"));
            if (Oturum.Erisebilir(Ekran.Raporlar))
                Buton("Raporlar", Ikonlar.Rapor, () => this.modulAc?.Invoke("Raporlar"));
            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);

            // ---------------- Karşılama bandı ----------------
            bant = new HosGeldinBandi { Dock = DockStyle.Top, Height = BantYuksekligi };
            bant.BiletSatTiklandi += (_, _) => this.modulAc?.Invoke("Bilet Satışı");

            // ---------------- Vizyondaki filmler (afiş kartları) ----------------
            afisSeridi = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(4, 6, 4, 0)
            };
            filmGrubu = new GroupControl
            {
                Text = "Vizyondaki Filmler  (bilet satmak için bir filme tıklayın)",
                Dock = DockStyle.Top,
                Height = FilmAlaniYuksekligi
            };
            filmGrubu.Controls.Add(afisSeridi);

            // ---------------- Özet kartları ----------------
            // Geniş ekranda 6 kart yan yana, dar ekranda 3x2 veya 2x3 düzene geçilir (KartlariDuzenle)
            kartlar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = KartYuksekligi,
                ColumnCount = 6,
                RowCount = 1,
                BackColor = Color.Transparent
            };

            kartSeans = Kart(kartlar, 0, "Bugünkü Seanslar", Color.FromArgb(46, 125, 230));
            kartBilet = Kart(kartlar, 1, "Bugün Satılan Bilet", Color.FromArgb(46, 160, 90));
            kartCiro = Kart(kartlar, 2, "Bugünkü Ciro", Color.FromArgb(230, 150, 30));
            kartDoluluk = Kart(kartlar, 3, "Bugünkü Doluluk", Color.FromArgb(200, 70, 90));
            kartFilm = Kart(kartlar, 4, "Vizyondaki Film", Color.FromArgb(130, 90, 210));
            kartMusteri = Kart(kartlar, 5, "Kayıtlı Müşteri", Color.FromArgb(30, 160, 170));
            tumKartlar = new[] { kartSeans, kartBilet, kartCiro, kartDoluluk, kartFilm, kartMusteri };

            // ---------------- Grafikler ----------------
            satisGrafigi = GrafikYardimcisi.SutunGrafigi("Son 7 Gün – Günlük Ciro",
                nameof(GunlukSatis.Gun), nameof(GunlukSatis.Ciro), "Ciro", "{V:c0}");
            turGrafigi = GrafikYardimcisi.HalkaGrafigi("Son 7 Gün – Bilet Türleri",
                nameof(BiletTuruDagilimi.TurAdi), nameof(BiletTuruDagilimi.BiletSayisi), "Bilet");

            var grafikler = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
            grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            satisGrafigi.Margin = new Padding(6);
            turGrafigi.Margin = new Padding(6);
            grafikler.Controls.Add(satisGrafigi, 0, 0);
            grafikler.Controls.Add(turGrafigi, 1, 0);

            // ---------------- Bugünün seansları ----------------
            var (g, v) = GridYardimcisi.Olustur(aramaPaneli: false);
            seansGrid = g;
            seansView = v;
            GridYardimcisi.Kolon(seansView, nameof(SeansSatiri.Saat), "Saat", 125).MinWidth = 115;
            GridYardimcisi.Kolon(seansView, nameof(SeansSatiri.FilmAdi), "Film", 220).MinWidth = 150;
            GridYardimcisi.Kolon(seansView, nameof(SeansSatiri.SalonAdi), "Salon", 150).MinWidth = 110;
            GridYardimcisi.Kolon(seansView, nameof(SeansSatiri.DolulukMetni), "Satılan / Kapasite", 135).MinWidth = 125;
            GridYardimcisi.YuzdeKolonu(seansGrid, seansView, nameof(SeansSatiri.DolulukYuzde), "Doluluk", 150).MinWidth = 110;
            seansView.RowStyle += (_, e) =>
            {
                if (seansView.GetRow(e.RowHandle) is SeansSatiri s && !s.SatisAcik)
                    e.Appearance.ForeColor = Color.Gray;
            };
            seansView.DoubleClick += (_, _) => this.modulAc?.Invoke("Bilet Satışı");

            seansGrubu = new GroupControl
            {
                Text = "Bugünün Seansları  (bilet satmak için çift tıklayın)",
                Dock = DockStyle.Bottom,
                Height = SeansAlaniYuksekligi,
                Margin = new Padding(6)
            };
            seansGrubu.Controls.Add(seansGrid);

            // ---------------- Yerleşim ----------------
            // Sayfa, kaydırılabilir bir alanın içindedir: pencere küçükse grafikler ezilmez,
            // sayfa aşağı kaydırılarak görülür. Pencere büyükse sayfa ekranı tam doldurur.
            sayfa = new Panel { Dock = DockStyle.Top, BackColor = Color.Transparent };
            grafikler.Dock = DockStyle.Fill;
            sayfa.Controls.Add(grafikler);
            sayfa.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = Color.Transparent });
            sayfa.Controls.Add(seansGrubu);
            sayfa.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
            sayfa.Controls.Add(filmGrubu);
            sayfa.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.Transparent });
            sayfa.Controls.Add(kartlar);
            sayfa.Controls.Add(bant);
            sayfa.Controls.SetChildIndex(grafikler, 0);

            kaydirmaAlani = new XtraScrollableControl { AutoScroll = true };
            kaydirmaAlani.Controls.Add(sayfa);
            kaydirmaAlani.Resize += (_, _) => SayfayiDuzenle();
            IcerikEkle(kaydirmaAlani);
            SayfayiDuzenle();
        }

        /// <summary>Pencere genişliğine göre kart düzenini, yüksekliğine göre sayfa boyunu ayarlar.</summary>
        private void SayfayiDuzenle()
        {
            int genislik = kaydirmaAlani.ClientSize.Width;
            int sutun = genislik >= 1150 ? 6 : genislik >= 560 ? 3 : 2;
            if (sutun != kartSutunSayisi)
                KartlariDuzenle(sutun);

            int enAzBoy = BantYuksekligi + kartlar.Height + 6 + FilmAlaniYuksekligi + 8
                          + EnAzGrafikYuksekligi + SeansAlaniYuksekligi + 8;
            int boy = Math.Max(kaydirmaAlani.ClientSize.Height, enAzBoy);
            if (sayfa.Height != boy)
                sayfa.Height = boy;
        }

        private void KartlariDuzenle(int sutun)
        {
            kartSutunSayisi = sutun;
            int satir = (tumKartlar.Length + sutun - 1) / sutun;

            kartlar.SuspendLayout();
            kartlar.ColumnStyles.Clear();
            kartlar.RowStyles.Clear();
            kartlar.ColumnCount = sutun;
            kartlar.RowCount = satir;
            for (int i = 0; i < sutun; i++)
                kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / sutun));
            for (int i = 0; i < satir; i++)
                kartlar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / satir));
            for (int i = 0; i < tumKartlar.Length; i++)
                kartlar.SetCellPosition(tumKartlar[i], new TableLayoutPanelCellPosition(i % sutun, i / sutun));
            kartlar.Height = satir * KartYuksekligi;
            kartlar.ResumeLayout(true);
        }

        /// <summary>Vizyondaki filmlerin afiş kartlarını oluşturur.</summary>
        private void AfisleriYukle()
        {
            var filmler = raporServisi.VizyondakiFilmler();

            afisSeridi.SuspendLayout();
            foreach (Control eski in afisSeridi.Controls.Cast<Control>().ToList())
            {
                afisSeridi.Controls.Remove(eski);
                eski.Dispose();
            }

            foreach (var film in filmler)
            {
                var kart = new FilmAfisiKarti { Film = film };
                int filmId = film.FilmId;
                kart.Click += (_, _) =>
                {
                    if (filmIcinBiletSat != null)
                        filmIcinBiletSat(filmId);
                    else
                        this.modulAc?.Invoke("Bilet Satışı");
                };
                afisIpucu.SetToolTip(kart, $"{film.Ad}\n{film.TurAdi} · {film.SureMetni} · {film.YasMetni}" +
                    (string.IsNullOrWhiteSpace(film.Oyuncular) ? "" : $"\nOyuncular: {film.Oyuncular}") +
                    $"\n{film.SeansMetni}");
                afisSeridi.Controls.Add(kart);
            }

            if (filmler.Count == 0)
                afisSeridi.Controls.Add(new Label
                {
                    Text = "Vizyonda film yok. Filmler ekranından film ekleyebilirsiniz.",
                    AutoSize = true,
                    ForeColor = Color.Gray,
                    Margin = new Padding(12)
                });

            afisSeridi.ResumeLayout();
        }

        private readonly ToolTip afisIpucu = new() { InitialDelay = 300 };

        private static KpiKarti Kart(TableLayoutPanel tablo, int sutun, string baslik, Color renk)
        {
            var kart = new KpiKarti { Baslik = baslik, Vurgu = renk, Dock = DockStyle.Fill, Deger = "–" };
            tablo.Controls.Add(kart, sutun, 0);
            return kart;
        }

        public override void Yenile()
        {
            var ozet = raporServisi.Ozet();

            kartSeans.Deger = ozet.BugunkuSeans.ToString("n0");
            kartSeans.Aciklama = "seans programda";
            kartBilet.Deger = ozet.BugunSatilanBilet.ToString("n0");
            kartBilet.Aciklama = "bugün yapılan satış";
            kartCiro.Deger = ozet.BugunkuCiro.ToString("c0");
            kartCiro.Aciklama = $"son 7 gün: {ozet.Son7GunCiro:c0}";
            kartDoluluk.Deger = $"%{ozet.BugunkuDolulukYuzde}";
            kartDoluluk.Aciklama = "bugünkü seanslar";
            kartFilm.Deger = ozet.VizyondakiFilm.ToString("n0");
            kartFilm.Aciklama = "film vizyonda";
            kartMusteri.Deger = ozet.MusteriSayisi.ToString("n0");
            kartMusteri.Aciklama = "müşteri kayıtlı";

            var bas = DateTime.Today.AddDays(-6);
            var bit = DateTime.Today;
            GrafikYardimcisi.VeriBagla(satisGrafigi, raporServisi.GunlukSatislar(bas, bit));
            GrafikYardimcisi.VeriBagla(turGrafigi, raporServisi.BiletTuruDagilimlari(bas, bit));

            var bugunkuSeanslar = seansServisi.Listele(DateTime.Today);
            seansGrid.DataSource = bugunkuSeanslar;
            seansView.BestFitColumns();

            // Karşılama bandı
            var oturum = Oturum.Aktif;
            string ilkAd = (oturum?.AdSoyad ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
            bant.Selam = string.IsNullOrEmpty(ilkAd) ? $"{Tema.Selamlama()}!" : $"{Tema.Selamlama()}, {ilkAd}!";
            bant.AltYazi = $"{DateTime.Today.ToString("d MMMM yyyy, dddd", new CultureInfo("tr-TR"))}  ·  " +
                           $"Bugün {ozet.BugunkuSeans} seans, {ozet.BugunSatilanBilet} bilet satıldı, doluluk %{ozet.BugunkuDolulukYuzde}.";
            bant.SiradakiSeans = bugunkuSeanslar
                .Where(x => x.SatisAcik && x.Bos > 0)
                .OrderBy(x => x.Baslangic)
                .FirstOrDefault();
            bant.Invalidate();

            AfisleriYukle();
        }
    }
}
