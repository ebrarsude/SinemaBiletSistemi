using System.IO;
using System.ComponentModel;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Ayarlar;
using SinemaBiletSistemi.Business.YapayZeka;
using SinemaBiletSistemi.UI.Helpers;
using SinemaBiletSistemi.UI.Modules;

namespace SinemaBiletSistemi.UI
{
    /// <summary>
    /// Uygulamanın ana penceresi.
    /// Üstte DevExpress Ribbon (şerit menü), solda AccordionControl (gezinme menüsü),
    /// ortada seçilen modülün gösterildiği içerik alanı, altta durum çubuğu bulunur.
    /// </summary>
    [DesignerCategory("")] // Bu form kodla oluşturulduğu için Visual Studio tasarımcıda açmaya çalışmasın
    public class MainForm : RibbonForm
    {
        /// <summary>Menüdeki her modülü tanımlayan küçük kayıt (record) tipi.</summary>
        private sealed record Modul(string Baslik, string Ikon, string Grup);

        private static readonly Modul AnaSayfa = new("Ana Sayfa", Ikonlar.AnaSayfa, "Genel");

        private static readonly Modul[] Moduller =
        {
            new("Filmler",               Ikonlar.Film,    "Yönetim"),
            new("Salonlar ve Koltuklar", Ikonlar.Salon,   "Yönetim"),
            new("Seanslar",              Ikonlar.Seans,   "Yönetim"),
            new("Müşteriler",            Ikonlar.Musteri, "Yönetim"),
            new("Bilet Satışı",          Ikonlar.Bilet,   "Satış"),
            new("Raporlar",              Ikonlar.Rapor,   "Analiz"),
            new("Yapay Zekâ Asistanı",   Ikonlar.Asistan, "Analiz"),
        };

        private readonly IOneriServisi oneriServisi;
        private readonly RibbonControl ribbon;
        private readonly RibbonStatusBar durumCubugu;
        private readonly BarStaticItem durumYazisi;
        private readonly AccordionControl gezinmeMenusu;
        private readonly PanelControl icerikPaneli;
        private readonly Dictionary<Modul, AccordionControlElement> menuElemanlari = new();

        public MainForm(UygulamaAyarlari ayarlar)
        {
            oneriServisi = OneriServisiFabrikasi.Olustur(ayarlar.YapayZeka);

            SuspendLayout();

            Text = "Sinema Bilet Sistemi";
            Size = new Size(1360, 840);
            MinimumSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            IconOptions.SvgImage = Ikonlar.Getir(Ikonlar.Film);

            ribbon = RibbonOlustur();
            var (cubuk, durum) = DurumCubuguOlustur(ribbon);
            durumCubugu = cubuk;
            durumYazisi = durum;
            gezinmeMenusu = GezinmeMenusuOlustur();
            icerikPaneli = new PanelControl
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyles.NoBorder
            };

            // Dock sırası önemli: son eklenen kontrol kenara ilk yerleşir.
            Controls.Add(icerikPaneli);   // ortadaki alanı doldurur
            Controls.Add(gezinmeMenusu);  // sola yaslanır
            Controls.Add(ribbon);         // üste yaslanır
            Controls.Add(durumCubugu);    // alta yaslanır

            Ribbon = ribbon;
            StatusBar = durumCubugu;

            ResumeLayout(false);
            PerformLayout();

            ModulAc(AnaSayfa);

            if (ayarlar.OkumaHatasi != null)
                Shown += (_, _) => Mesaj.Uyari(ayarlar.OkumaHatasi + "\n\nUygulama varsayılan ayarlarla çalışacak.", "Ayar dosyası");
        }

        // ------------------------------------------------------------------
        // Ribbon (üst şerit menü)
        // ------------------------------------------------------------------
        private RibbonControl RibbonOlustur()
        {
            var r = new RibbonControl
            {
                RibbonStyle = RibbonControlStyle.Office2019,
                ShowApplicationButton = DefaultBoolean.False,
                ShowToolbarCustomizeItem = false,
                ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden,
                ShowPageHeadersMode = ShowPageHeadersMode.Show
            };

            // 1. sayfa: modüller
            var anaSayfa = new RibbonPage("Ana Menü");
            r.Pages.Add(anaSayfa);

            var tumModuller = new[] { AnaSayfa }.Concat(Moduller);
            foreach (var grup in tumModuller.GroupBy(m => m.Grup))
            {
                var ribbonGrubu = new RibbonPageGroup(grup.Key) { ShowCaptionButton = false };
                anaSayfa.Groups.Add(ribbonGrubu);

                foreach (var modul in grup)
                {
                    var buton = new BarButtonItem
                    {
                        Caption = modul.Baslik,
                        RibbonStyle = RibbonItemStyles.Large
                    };
                    buton.ImageOptions.SvgImage = Ikonlar.Getir(modul.Ikon);
                    buton.ItemClick += (_, _) => ModulAc(modul);

                    r.Items.Add(buton);
                    ribbonGrubu.ItemLinks.Add(buton);
                }
            }

            // 2. sayfa: görünüm ve yardım
            var gorunumSayfasi = new RibbonPage("Görünüm");
            r.Pages.Add(gorunumSayfasi);

            var temaGrubu = new RibbonPageGroup("Tema") { ShowCaptionButton = false };
            var temaSecici = new SkinDropDownButtonItem();
            var paletSecici = new SkinPaletteDropDownButtonItem();
            r.Items.Add(temaSecici);
            r.Items.Add(paletSecici);
            temaGrubu.ItemLinks.Add(temaSecici);
            temaGrubu.ItemLinks.Add(paletSecici);
            gorunumSayfasi.Groups.Add(temaGrubu);

            var yardimGrubu = new RibbonPageGroup("Yardım") { ShowCaptionButton = false };
            var hakkinda = new BarButtonItem { Caption = "Hakkında", RibbonStyle = RibbonItemStyles.Large };
            hakkinda.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Bilgi);
            hakkinda.ItemClick += (_, _) => HakkindaGoster();
            r.Items.Add(hakkinda);
            yardimGrubu.ItemLinks.Add(hakkinda);
            gorunumSayfasi.Groups.Add(yardimGrubu);

            return r;
        }

        // ------------------------------------------------------------------
        // Durum çubuğu (alt kısım)
        // ------------------------------------------------------------------
        private (RibbonStatusBar, BarStaticItem) DurumCubuguOlustur(RibbonControl r)
        {
            var cubuk = new RibbonStatusBar { Ribbon = r };

            var durum = new BarStaticItem { Caption = "Hazır" };
            var motor = new BarStaticItem
            {
                Caption = $"Yapay zekâ: {oneriServisi.Ad}",
                Alignment = BarItemLinkAlignment.Right
            };
            var veritabani = new BarStaticItem
            {
                Caption = $"Veritabanı: {Path.GetFileName(VeritabaniBaslatici.VeritabaniYolu)} (SQLite)",
                Alignment = BarItemLinkAlignment.Right
            };
            var tarih = new BarStaticItem
            {
                Caption = DateTime.Now.ToString("d MMMM yyyy, dddd", new CultureInfo("tr-TR")),
                Alignment = BarItemLinkAlignment.Right
            };

            foreach (var oge in new BarItem[] { durum, motor, veritabani, tarih })
            {
                r.Items.Add(oge);
                cubuk.ItemLinks.Add(oge);
            }

            return (cubuk, durum);
        }

        // ------------------------------------------------------------------
        // Sol gezinme menüsü (AccordionControl)
        // ------------------------------------------------------------------
        private AccordionControl GezinmeMenusuOlustur()
        {
            var menu = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 240,
                AllowItemSelection = true
            };

            menu.Elements.Add(MenuElemaniOlustur(AnaSayfa));

            foreach (var grup in Moduller.GroupBy(m => m.Grup))
            {
                var grupElemani = new AccordionControlElement(ElementStyle.Group)
                {
                    Text = grup.Key,
                    Expanded = true
                };

                foreach (var modul in grup)
                    grupElemani.Elements.Add(MenuElemaniOlustur(modul));

                menu.Elements.Add(grupElemani);
            }

            return menu;
        }

        private AccordionControlElement MenuElemaniOlustur(Modul modul)
        {
            var eleman = new AccordionControlElement(ElementStyle.Item) { Text = modul.Baslik };
            eleman.ImageOptions.SvgImage = Ikonlar.Getir(modul.Ikon);
            eleman.Click += (_, _) => ModulAc(modul);
            menuElemanlari[modul] = eleman;
            return eleman;
        }

        // ------------------------------------------------------------------
        // Modül açma: seçilen modülün ekranını ortadaki panele yerleştirir
        // ------------------------------------------------------------------
        private Control EkranOlustur(Modul modul) => modul.Baslik switch
        {
            "Filmler" => new FilmlerModulu(),
            "Salonlar ve Koltuklar" => new SalonlarModulu(),
            "Seanslar" => new SeanslarModulu(),
            "Bilet Satışı" => new BiletSatisModulu(),
            "Müşteriler" => new MusterilerModulu(),
            "Raporlar" => new RaporlarModulu(),
            "Yapay Zekâ Asistanı" => new AsistanModulu(oneriServisi),
            _ => new AnaSayfaModulu(ModulAc)
        };

        /// <summary>Başlığı verilen modülü açar (ana sayfadaki kısayol butonları kullanır).</summary>
        private void ModulAc(string baslik)
        {
            var modul = baslik == AnaSayfa.Baslik ? AnaSayfa : Moduller.FirstOrDefault(m => m.Baslik == baslik);

            // Kısayol butonu açık ekranın içinde olduğundan, ekran değişimini olay bittikten sonra yap
            if (modul != null)
                BeginInvoke(new Action(() => ModulAc(modul)));
        }

        private void ModulAc(Modul modul)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                Control yeniEkran = EkranOlustur(modul);

                icerikPaneli.SuspendLayout();
                foreach (Control eski in icerikPaneli.Controls.Cast<Control>().ToList())
                {
                    icerikPaneli.Controls.Remove(eski);
                    eski.Dispose();
                }
                icerikPaneli.Controls.Add(yeniEkran);
                icerikPaneli.ResumeLayout();

                if (menuElemanlari.TryGetValue(modul, out var eleman))
                    gezinmeMenusu.SelectedElement = eleman;

                Text = modul == AnaSayfa
                    ? "Sinema Bilet Sistemi"
                    : $"Sinema Bilet Sistemi — {modul.Baslik}";
                durumYazisi.Caption = $"Açık modül: {modul.Baslik}";
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    $"\"{modul.Baslik}\" modülü açılırken bir hata oluştu:\n\n{ex.Message}",
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void HakkindaGoster()
        {
            Mesaj.Bilgi(
                "Sinema Bilet Satış ve Koltuk Takip Sistemi\n\n" +
                "Nesne Tabanlı Programlama – Dönem Projesi\n" +
                "Geliştiren: Ebrar Sude Yıldırım (250541104)\n\n" +
                "Teknolojiler:\n" +
                "  • C#, .NET 10, Windows Forms\n" +
                "  • DevExpress WinForms (Ribbon, Accordion, Grid, Charts, Printing)\n" +
                "  • Entity Framework Core + SQLite\n" +
                $"  • Yapay zekâ: {oneriServisi.Ad}\n\n" +
                "Katmanlar: Entities → DataAccess → Business → UI",
                "Hakkında");
        }
    }
}
