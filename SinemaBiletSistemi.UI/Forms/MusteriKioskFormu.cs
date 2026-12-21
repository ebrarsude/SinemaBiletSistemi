using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Odeme;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Business.YapayZeka;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    /// <summary>
    /// Müşteri modu (bilet kiosku). Müşteri şifresiz girer ve 5 adımda bilet alır:
    /// 1) Film  2) Seans  3) Koltuk  4) Ödeme  5) Bilet.
    /// Yönetim ekranlarına erişemez; dolu koltuklarda başka müşterilerin bilgileri gösterilmez.
    /// </summary>
    [DesignerCategory("")]
    public class MusteriKioskFormu : XtraForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private static readonly string[] AdimAdlari = { "Film", "Seans", "Koltuk", "Ödeme", "Bilet" };
        private const int GosterilecekGunSayisi = 7;

        private readonly SeansServisi seansServisi = new();
        private readonly BiletServisi biletServisi = new();
        private readonly RaporServisi raporServisi = new();
        private readonly OnlineSatisServisi satisServisi = new();
        private readonly KampanyaServisi kampanyaServisi = new();

        private readonly KioskBasligi baslik;
        private readonly SinemaArkaPlani icerik;

        // Yapay zekâ asistanı (sağdan açılan panel)
        private readonly PanelControl asistanKutusu;
        private readonly FlowLayoutPanel oneriDugmeleri;

        // Seçimler
        private VizyonFilmi? seciliFilm;
        private SeansSatiri? seciliSeans;
        private List<KoltukDurum> seciliKoltuklar = new();
        private Dictionary<int, BiletTuru> seciliTurler = new();
        private DateTime seciliGun = DateTime.Today;

        /// <summary>"Giriş ekranına dön" seçildiyse true; Program giriş ekranını yeniden açar.</summary>
        public bool GiriseDon { get; private set; }

        private static readonly string[] MusteriSorulari =
        {
            "Bu akşam ne izlesem?",
            "Çocuğumla izleyebileceğim bir film",
            "Aksiyon filmi öner",
            "2 saatten kısa bir komedi",
            "En yüksek puanlı film hangisi?",
            "Bilim kurgu seviyorum"
        };

        public MusteriKioskFormu(IOneriServisi oneriServisi)
        {
            Text = $"{Marka.Ad} – Online Bilet";
            IconOptions.SvgImage = Ikonlar.Getir(Ikonlar.Bilet);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 800);
            MinimumSize = new Size(1080, 700);
            WindowState = FormWindowState.Maximized;
            Appearance.BackColor = Tema.SayfaZemini;
            Appearance.Options.UseBackColor = true;

            baslik = new KioskBasligi { Dock = DockStyle.Top, Height = 84 };
            baslik.CikisTiklandi += (_, _) =>
            {
                GiriseDon = true;
                Close();
            };
            baslik.AsistanTiklandi += (_, _) => AsistaniAcKapat();

            // ---------------- Yapay zekâ asistanı paneli ----------------
            asistanKutusu = new PanelControl { Dock = DockStyle.Right, Width = 440, Visible = false, Padding = new Padding(14, 10, 14, 12) };
            var asistanBasligi = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.Transparent };
            var lblAsistan = new LabelControl { Text = "Film Asistanı", Location = new Point(0, 6), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(300, 30) };
            lblAsistan.Appearance.Font = new Font("Segoe UI Semibold", 15f);
            lblAsistan.Appearance.ForeColor = Tema.Yazi;
            var btnKapat = new SimpleButton { Text = "✕", Size = new Size(36, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
            asistanBasligi.Resize += (_, _) => btnKapat.Location = new Point(asistanBasligi.Width - btnKapat.Width, 4);
            btnKapat.Click += (_, _) => AsistaniAcKapat();
            asistanBasligi.Controls.Add(lblAsistan);
            asistanBasligi.Controls.Add(btnKapat);

            var sohbetPaneli = new AsistanPaneli(
                oneriServisi,
                "Merhaba! Ne izlemek istediğinizi yazın; vizyondaki filmler ve yaklaşan seanslar arasından size uygun olanları önereyim. " +
                "Önerdiğim filmlerin biletini aşağıdaki düğmelerle hemen alabilirsiniz.",
                MusteriSorulari,
                "Örn: Ailece izleyebileceğimiz bir animasyon...",
                hazirSorularAltAlta: true)
            { Dock = DockStyle.Fill };

            var oneriBasligi = new LabelControl { Text = "Önerilen filmler için bilet al", Dock = DockStyle.Bottom, Height = 26, AutoSizeMode = LabelAutoSizeMode.None, Visible = false };
            oneriBasligi.Appearance.Font = new Font("Segoe UI Semibold", 10f);
            oneriBasligi.Appearance.ForeColor = Tema.SolukYazi;
            oneriDugmeleri = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 0) };
            sohbetPaneli.CevapGeldi += (_, cevap) => Guvenli(() =>
            {
                OnerilenFilmleriGoster(cevap);
                oneriBasligi.Visible = oneriDugmeleri.Controls.Count > 0;
            });

            asistanKutusu.Controls.Add(sohbetPaneli);
            asistanKutusu.Controls.Add(oneriBasligi);
            asistanKutusu.Controls.Add(oneriDugmeleri);
            asistanKutusu.Controls.Add(asistanBasligi);
            oneriBasligi.SendToBack();
            oneriDugmeleri.SendToBack();
            asistanBasligi.SendToBack();
            sohbetPaneli.BringToFront();

            // Sinema salonu havasındaki arka plan (ışık halkaları, projektör huzmesi, film şeridi)
            icerik = new SinemaArkaPlani { Dock = DockStyle.Fill, Padding = new Padding(28, 18, 28, 18) };

            Controls.Add(icerik);
            Controls.Add(asistanKutusu);
            Controls.Add(baslik);

            Shown += (_, _) => Guvenli(FilmAdimi);
        }

        // ==================================================================
        // 1) FİLM SEÇİMİ
        // ==================================================================
        private void FilmAdimi()
        {
            AdimaGec(0);
            seciliFilm = null;
            seciliSeans = null;
            seciliKoltuklar = new();

            // Önümüzdeki 7 günde satışa açık, boş koltuğu olan seansı bulunan filmler
            var acikFilmIdleri = SatisaAcikSeanslar(null).Select(s => s.FilmId).ToHashSet();
            var filmler = raporServisi.VizyondakiFilmler(100).Where(f => acikFilmIdleri.Contains(f.FilmId)).ToList();

            var bugunkuKampanyalar = kampanyaServisi.GunGecerliKampanyalar(DateTime.Today);
            string kampanyaMetni = bugunkuKampanyalar.Count == 0
                ? ""
                : "   Kampanyalar: " + string.Join("  ·  ", bugunkuKampanyalar.Select(k => k.KosulMetni));
            var sayfa = Sayfa("Hangi filmi izlemek istersiniz?",
                $"Önümüzdeki {GosterilecekGunSayisi} gün içinde vizyonda {filmler.Count} film var. Bir afişe tıklayın.{kampanyaMetni}");

            var afisler = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
            };
            KaydirmadaYenile(afisler);
            foreach (var film in filmler)
            {
                var kart = new FilmAfisiKarti { Film = film, Margin = new Padding(8, 6, 14, 10) };
                kart.Click += (_, _) => Guvenli(() => SeansAdimi(film));
                afisler.Controls.Add(kart);
            }
            if (filmler.Count == 0)
                afisler.Controls.Add(BilgiEtiketi("Şu anda satışa açık seans bulunmuyor. Lütfen daha sonra tekrar deneyin."));

            sayfa.Controls.Add(afisler);
            afisler.BringToFront();

            // Üstte öne çıkan filmlerin döndüğü büyük vitrin (konusu ve oyuncuları olanlar önce)
            if (filmler.Count > 0)
            {
                var vitrin = new FilmVitrini
                {
                    Dock = DockStyle.Top,
                    Height = 300,
                    Filmler = filmler
                        .OrderByDescending(f => f.Afis != null)
                        .ThenByDescending(f => f.SiradakiSeans.HasValue)
                        .ThenByDescending(f => f.Puan)
                        .Take(5)
                        .ToList()
                };
                vitrin.BiletAlTiklandi += film => Guvenli(() => SeansAdimi(film));
                var ustBaslik = sayfa.Controls.Cast<Control>().First(c => c != afisler);
                var araBosluk = new Panel { Dock = DockStyle.Top, Height = 14, BackColor = Color.Transparent };
                sayfa.Controls.Add(araBosluk);
                sayfa.Controls.Add(vitrin);
                // Dock sırası (arkadaki önce yerleşir): başlık → vitrin → boşluk → afişler
                araBosluk.SendToBack();
                vitrin.SendToBack();
                ustBaslik.SendToBack();
                afisler.BringToFront();

                // Küçük ekranda vitrin kısalır ki afişlere yer kalsın
                sayfa.Resize += (_, _) => vitrin.Height = sayfa.Height < 720 ? 240 : 300;
            }
            SayfayiGoster(sayfa);
        }

        // ==================================================================
        // 2) SEANS SEÇİMİ
        // ==================================================================
        private void SeansAdimi(VizyonFilmi film)
        {
            AdimaGec(1);
            seciliFilm = film;
            seciliSeans = null;
            seciliKoltuklar = new();

            var seanslar = SatisaAcikSeanslar(film.FilmId);
            var gunler = seanslar.Select(s => s.Tarih).Distinct().OrderBy(d => d).ToList();
            if (gunler.Count == 0)
            {
                Mesaj.Bilgi("Bu film için satışa açık seans kalmadı.");
                FilmAdimi();
                return;
            }
            if (!gunler.Contains(seciliGun))
                seciliGun = gunler[0];

            var sayfa = Sayfa(film.Ad, $"{film.TurAdi}  ·  {film.SureMetni}  ·  {YasAciklamasi(film.YasSiniri)}  ·  ★ {film.Puan:0.0}",
                geri: ("← Filmler", FilmAdimi));

            // Solda büyük afiş
            var afis = new AfisCizimi { Film = film, Dock = DockStyle.Left, Width = 250 };

            // Sağda gün ve seans seçimi
            var sag = new PanelControl { Dock = DockStyle.Fill, BorderStyle = BorderStyles.NoBorder, Padding = new Padding(30, 0, 0, 0) };
            sag.Appearance.BackColor = Color.Transparent;
            sag.Appearance.Options.UseBackColor = true;

            // Film hakkında: yönetmen, oyuncular ve konu
            var filmBilgisi = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                AllowHtmlString = true,
                Padding = new Padding(0, 0, 0, 6)
            };
            filmBilgisi.Appearance.Font = new Font("Segoe UI", 10.5f);
            filmBilgisi.Appearance.ForeColor = Tema.Yazi;
            filmBilgisi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            var bilgiSatirlari = new List<string>();
            if (!string.IsNullOrWhiteSpace(film.Yonetmen))
                bilgiSatirlari.Add($"<b>Yönetmen:</b>  {film.Yonetmen}");
            if (!string.IsNullOrWhiteSpace(film.Oyuncular))
                bilgiSatirlari.Add($"<b>Oyuncular:</b>  {film.Oyuncular}");
            if (!string.IsNullOrWhiteSpace(film.Aciklama))
                bilgiSatirlari.Add($"<br><b>Konusu</b><br>{film.Aciklama}");
            filmBilgisi.Text = string.Join("<br>", bilgiSatirlari);
            filmBilgisi.Visible = bilgiSatirlari.Count > 0;

            var gunBasligi = AraBaslik("Gün seçin");
            var gunSeridi = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 76, BackColor = Color.Transparent, WrapContents = false, AutoScroll = true };
            var seansBasligi = AraBaslik("Seans seçin");
            var seansAlani = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.Transparent, AutoScroll = true };
            KaydirmadaYenile(gunSeridi);
            KaydirmadaYenile(seansAlani);

            void SeanslariGoster()
            {
                seansAlani.SuspendLayout();
                foreach (Control c in seansAlani.Controls.Cast<Control>().ToList())
                {
                    seansAlani.Controls.Remove(c);
                    c.Dispose();
                }
                foreach (var seans in seanslar.Where(s => s.Tarih == seciliGun).OrderBy(s => s.Baslangic))
                {
                    var buton = new SimpleButton
                    {
                        Size = new Size(200, 104),
                        Margin = new Padding(0, 6, 14, 8),
                        AllowHtmlDraw = DefaultBoolean.True,
                        Cursor = Cursors.Hand,
                        Text = $"<size=+9><b>{seans.Baslangic:HH:mm}</b></size><br>" +
                               $"{seans.SalonAdi}  ·  {seans.SalonTipiAdi}<br>" +
                               $"<color=#3CC074><b>{seans.Fiyat:c0}</b></color>  ·  <color=gray>{seans.Bos} boş koltuk</color>"
                    };
                    buton.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
                    buton.Appearance.TextOptions.WordWrap = WordWrap.Wrap;   // <br> ile alt satıra geçebilsin
                    buton.Appearance.Font = new Font("Segoe UI", 10f);
                    buton.Click += (_, _) => Guvenli(() => KoltukAdimi(seans));
                    seansAlani.Controls.Add(buton);
                }
                seansAlani.ResumeLayout();
            }

            foreach (var gun in gunler)
            {
                string ust = gun == DateTime.Today ? "Bugün" : gun == DateTime.Today.AddDays(1) ? "Yarın" : gun.ToString("dddd", Tr);
                var gunButonu = new CheckButton
                {
                    Size = new Size(118, 62),
                    Margin = new Padding(0, 4, 10, 4),
                    GroupIndex = 1,
                    Checked = gun == seciliGun,
                    AllowHtmlDraw = DefaultBoolean.True,
                    Cursor = Cursors.Hand,
                    Text = $"<b>{ust}</b><br><size=+3>{gun.ToString("d MMM", Tr)}</size>"
                };
                gunButonu.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
                gunButonu.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
                var buGun = gun;
                gunButonu.CheckedChanged += (_, _) =>
                {
                    if (!gunButonu.Checked) return;
                    seciliGun = buGun;
                    SeanslariGoster();
                };
                gunSeridi.Controls.Add(gunButonu);
            }
            SeanslariGoster();

            sag.Controls.Add(seansAlani);
            sag.Controls.Add(seansBasligi);
            sag.Controls.Add(gunSeridi);
            sag.Controls.Add(gunBasligi);
            sag.Controls.Add(filmBilgisi);

            sayfa.Controls.Add(sag);
            sayfa.Controls.Add(afis);
            sag.BringToFront();
            SayfayiGoster(sayfa);
        }

        // ==================================================================
        // 3) KOLTUK SEÇİMİ
        // ==================================================================
        private void KoltukAdimi(SeansSatiri seans)
        {
            AdimaGec(2);
            seciliSeans = seans;
            var film = seciliFilm!;

            var sayfa = Sayfa("Koltuğunuzu seçin",
                $"{seans.FilmAdi}  ·  {seans.SalonAdi} ({seans.SalonTipiAdi})  ·  {seans.Baslangic.ToString("d MMMM dddd, HH:mm", Tr)}",
                geri: ("← Seanslar", () => SeansAdimi(film)));

            decimal Fiyat(KoltukDurum k, BiletTuru tur) => BiletServisi.KoltukFiyati(seans.Fiyat, seans.SalonTipi, k.Tip, tur);

            // ---- Sağ panel: her koltuk için bilet türü + toplam ----
            var turSecici = new BiletTuruSecici { Dock = DockStyle.Fill, FiyatHesapla = Fiyat };

            var harita = new KoltukHaritasiControl
            {
                Dock = DockStyle.Fill,
                SecimYapilabilir = true,
                BosMetin = "Bu salonun koltuk planı bulunamadı.",
                // Müşteri ekranında dolu koltukların sahibi gösterilmez
                IpucuMetni = k => k.Dolu
                    ? $"Koltuk {k.Kod}  •  dolu"
                    : $"Koltuk {k.Kod}  •  {k.Tip.Metin()}\n{Fiyat(k, turSecici.TurGetir(k.KoltukId)):c2}"
            };
            harita.Yukle(biletServisi.KoltukDurumlari(seans.Id));

            seciliKoltuklar = new();
            seciliTurler = new Dictionary<int, BiletTuru>();

            var sagPanel = new GroupControl { Text = "Seçiminiz", Dock = DockStyle.Right, Width = 360, Padding = new Padding(10) };

            var fiyatBilgisi = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                AllowHtmlString = true,
                Padding = new Padding(2, 4, 2, 8),
                Text = "<b>Bilet fiyatları</b> (normal koltuk): " +
                       string.Join("  ·  ", BiletTipi.Tumu.Select(t =>
                           $"{t.Ad} {BiletServisi.KoltukFiyati(seans.Fiyat, seans.SalonTipi, KoltukTipi.Normal, t.Tur):c0}")) +
                       "<br><color=gray>Her koltuk için bilet türünü ayrı seçebilirsiniz (ör. 2 tam + 1 öğrenci). " +
                       "Öğrenci ve engelli biletlerinde girişte belge istenir.</color>"
            };
            fiyatBilgisi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var alt = new Panel { Dock = DockStyle.Bottom, Height = 168, BackColor = Color.Transparent };
            var lblKampanya = new LabelControl { Dock = DockStyle.Top, Height = 28, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
            lblKampanya.Appearance.Font = new Font("Segoe UI", 9.5f);
            lblKampanya.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            // İki satır: üstte bilet türleri (küçük), altta toplam tutar (büyük) — uzun tür listesi taşmasın
            var toplam = new LabelControl { Dock = DockStyle.Top, Height = 74, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
            toplam.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            toplam.Appearance.Font = new Font("Segoe UI Semibold", 17f);
            toplam.Appearance.ForeColor = Color.FromArgb(60, 192, 116);
            toplam.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            var devam = AnaButon("Ödemeye Geç  →");
            devam.Dock = DockStyle.Bottom;
            devam.Height = 50;
            alt.Controls.Add(toplam);
            alt.Controls.Add(lblKampanya);
            alt.Controls.Add(devam);

            sagPanel.Controls.Add(turSecici);
            sagPanel.Controls.Add(alt);
            sagPanel.Controls.Add(fiyatBilgisi);
            turSecici.BringToFront();

            void Guncelle()
            {
                int adet = harita.SeciliKoltuklar.Count;
                var hesap = satisServisi.Hesapla(seans, harita.SeciliKoltuklar, turSecici.Turler);
                lblKampanya.Text = hesap.KampanyaVar
                    ? $"<color=#3CC074>{hesap.KampanyaAdi}: −{hesap.Indirim:c2}</color>  <color=gray><s>{hesap.AraToplam:c2}</s></color>"
                    : "";
                toplam.Text = adet == 0
                    ? "Toplam: ₺0,00"
                    : $"<size=10><color=gray>{BiletServisi.TurOzeti(turSecici.Turler.Values)}</color></size><br>Toplam: {hesap.Toplam:c2}";
                devam.Enabled = adet > 0;
                harita.Invalidate();
            }

            harita.SecimDegisti += (_, _) => turSecici.Guncelle(harita.SeciliKoltuklar);
            turSecici.Degisti += (_, _) => Guncelle();
            devam.Click += (_, _) =>
            {
                if (turSecici.Turler.Values.Contains(BiletTuru.Cocuk) && (int)film.YasSiniri >= 13)
                {
                    Mesaj.Uyari($"\"{film.Ad}\" filmi {YasAciklamasi(film.YasSiniri)} olduğu için çocuk bileti alınamaz. " +
                                "Lütfen o koltuk için başka bir bilet türü seçin.");
                    return;
                }
                seciliKoltuklar = harita.SeciliKoltuklar.OrderBy(k => k.SiraHarfi).ThenBy(k => k.Numara).ToList();
                seciliTurler = new Dictionary<int, BiletTuru>(turSecici.Turler);
                Guvenli(OdemeAdimi);
            };
            turSecici.Guncelle(Array.Empty<KoltukDurum>());

            var haritaKutusu = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(8) };
            haritaKutusu.Controls.Add(harita);

            sayfa.Controls.Add(haritaKutusu);
            sayfa.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Color.Transparent });
            sayfa.Controls.Add(sagPanel);
            haritaKutusu.BringToFront();
            SayfayiGoster(sayfa);
        }

        // ==================================================================
        // 4) ÖDEME
        // ==================================================================
        private void OdemeAdimi()
        {
            AdimaGec(3);
            var seans = seciliSeans!;
            var film = seciliFilm!;
            var koltuklar = seciliKoltuklar;
            var hesap = satisServisi.Hesapla(seans, koltuklar, seciliTurler);
            decimal tutar = hesap.Toplam;
            BiletTuru TurGetir(KoltukDurum k) => seciliTurler.TryGetValue(k.KoltukId, out var t) ? t : BiletTuru.Tam;

            var sayfa = Sayfa("Ödeme", "İletişim ve kart bilgilerinizi girin. Biletleriniz ödeme onaylanınca hemen oluşturulur.",
                geri: ("← Koltuklar", () => KoltukAdimi(seans)));

            // ---- Solda sipariş özeti ----
            var ozetGrubu = new GroupControl { Text = "Sipariş Özeti", Dock = DockStyle.Left, Width = 380 };
            var ozet = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                AllowHtmlString = true,
                Padding = new Padding(18, 14, 18, 14)
            };
            ozet.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            ozet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            ozet.Appearance.Font = new Font("Segoe UI", 10.5f);
            string satirlar = string.Join("<br>", koltuklar.Select(k =>
                $"Koltuk {k.Kod}{(k.Tip == KoltukTipi.Normal ? "" : $" ({k.Tip.Metin()})")}  —  " +
                $"{BiletTipi.Getir(TurGetir(k)).Ad}  —  {BiletServisi.KoltukFiyati(seans.Fiyat, seans.SalonTipi, k.Tip, TurGetir(k)):c2}"));
            ozet.Text =
                $"<size=+5><b>{film.Ad}</b></size><br>" +
                $"<color=gray>{film.TurAdi}  ·  {film.SureMetni}  ·  {YasAciklamasi(film.YasSiniri)}</color><br><br>" +
                $"<b>Tarih:</b>  {seans.Baslangic.ToString("d MMMM yyyy, dddd", Tr)}<br>" +
                $"<b>Saat:</b>  {seans.Baslangic:HH:mm} – {seans.Bitis:HH:mm}<br>" +
                $"<b>Salon:</b>  {seans.SalonAdi} ({seans.SalonTipiAdi})<br>" +
                $"<b>Biletler:</b>  {BiletServisi.TurOzeti(koltuklar.Select(TurGetir))}<br><br>" +
                $"{satirlar}<br><br>" +
                (hesap.KampanyaVar
                    ? $"Ara toplam: {hesap.AraToplam:c2}<br>" +
                      $"<color=#3CC074><b>{hesap.KampanyaAdi}</b> ({hesap.KampanyaKosulu}): −{hesap.Indirim:c2}</color><br>"
                    : "") +
                $"<size=+8><b><color=#3CC074>Toplam: {tutar:c2}</color></b></size>";
            ozetGrubu.Controls.Add(ozet);

            // ---- Sağda form ----
            var formGrubu = new GroupControl { Text = "Bilgileriniz", Dock = DockStyle.Fill };
            var duzen = new FormDuzeni(etiketGenisligi: 150) { Padding = new Padding(22, 12, 22, 12) };

            var hatalar = new DXErrorProvider();
            var txtAdSoyad = duzen.Satir("Ad soyad *", new TextEdit());
            var txtTelefon = duzen.Satir("Telefon *", new TextEdit());
            txtTelefon.Properties.NullValuePrompt = "05XX XXX XX XX";
            txtTelefon.Properties.NullValuePromptShowForEmptyValue = true;
            var txtEposta = duzen.Satir("E-posta", new TextEdit());

            var onizleme = duzen.GenisSatir(new KartOnizleme(), 190);
            var txtKartSahibi = duzen.Satir("Kart üzerindeki ad *", new TextEdit());
            var txtKartNo = duzen.Satir("Kart numarası *", new TextEdit());
            txtKartNo.Properties.MaxLength = 19;
            txtKartNo.Properties.NullValuePrompt = "0000 0000 0000 0000";
            txtKartNo.Properties.NullValuePromptShowForEmptyValue = true;

            var sktCvv = duzen.Satir("Son kullanma / CVV *", new TableLayoutPanel { ColumnCount = 2, BackColor = Color.Transparent });
            sktCvv.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            sktCvv.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var txtSkt = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
            txtSkt.Properties.MaxLength = 5;
            txtSkt.Properties.NullValuePrompt = "AA/YY";
            txtSkt.Properties.NullValuePromptShowForEmptyValue = true;
            var txtCvv = new TextEdit { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
            txtCvv.Properties.MaxLength = 4;
            txtCvv.Properties.UseSystemPasswordChar = true;
            txtCvv.Properties.NullValuePrompt = "CVV";
            txtCvv.Properties.NullValuePromptShowForEmptyValue = true;
            sktCvv.Controls.Add(txtSkt, 0, 0);
            sktCvv.Controls.Add(txtCvv, 1, 0);

            var chkKosullar = duzen.GenisSatir(new CheckEdit { Text = "Satış ve iptal koşullarını okudum, kabul ediyorum." }, 24);

            var demoNotu = duzen.BilgiSatiri(
                $"Bu bir ders projesi için hazırlanmış örnek (simülasyon) ödeme ekranıdır: gerçek ödeme alınmaz, kart bilgileri " +
                $"hiçbir yere kaydedilmez. Denemek için {SimuleOdemeServisi.TestKarti} kartını, ileri bir son kullanma tarihini " +
                "ve herhangi 3 haneli CVV'yi kullanabilirsiniz. 4000 0000 0000 0002 kartı \"yetersiz bakiye\" ile reddedilir.", 66);
            demoNotu.Appearance.ForeColor = Tema.SolukYazi;

            var odeButonu = duzen.GenisSatir(AnaButon($"{tutar:c2}  Öde"), 50);
            var bekleme = duzen.GenisSatir(new MarqueeProgressBarControl { Visible = false }, 14);
            duzen.Bitir();
            formGrubu.Controls.Add(duzen);

            // Kart numarasını 4'lü gruplar halinde, son kullanma tarihini AA/YY biçiminde yaz
            bool bicimleniyor = false;
            txtKartNo.EditValueChanged += (_, _) =>
            {
                if (bicimleniyor) return;
                bicimleniyor = true;
                string r = SimuleOdemeServisi.SadeceRakam(txtKartNo.Text);
                if (r.Length > 16) r = r[..16];
                string bicimli = string.Join(" ", Enumerable.Range(0, (r.Length + 3) / 4)
                    .Select(i => r.Substring(i * 4, Math.Min(4, r.Length - i * 4))));
                if (txtKartNo.Text != bicimli)
                {
                    txtKartNo.Text = bicimli;
                    txtKartNo.SelectionStart = bicimli.Length;
                }
                onizleme.Numara = r;
                onizleme.Invalidate();
                bicimleniyor = false;
            };
            txtSkt.EditValueChanged += (_, _) =>
            {
                if (bicimleniyor) return;
                bicimleniyor = true;
                string r = SimuleOdemeServisi.SadeceRakam(txtSkt.Text);
                if (r.Length > 4) r = r[..4];
                string bicimli = r.Length > 2 ? $"{r[..2]}/{r[2..]}" : r;
                if (txtSkt.Text != bicimli)
                {
                    txtSkt.Text = bicimli;
                    txtSkt.SelectionStart = bicimli.Length;
                }
                onizleme.SonKullanma = bicimli;
                onizleme.Invalidate();
                bicimleniyor = false;
            };
            txtKartSahibi.EditValueChanged += (_, _) =>
            {
                onizleme.Sahip = txtKartSahibi.Text;
                onizleme.Invalidate();
            };
            // İletişimdeki adı kart sahibine öneri olarak taşı
            txtAdSoyad.Leave += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(txtKartSahibi.Text))
                    txtKartSahibi.Text = txtAdSoyad.Text;
            };

            var alanlar = new Dictionary<string, Control>
            {
                [nameof(IletisimBilgisi.AdSoyad)] = txtAdSoyad,
                [nameof(IletisimBilgisi.Telefon)] = txtTelefon,
                [nameof(IletisimBilgisi.Eposta)] = txtEposta,
                [nameof(KartBilgisi.KartSahibi)] = txtKartSahibi,
                [nameof(KartBilgisi.KartNumarasi)] = txtKartNo,
                [nameof(KartBilgisi.SonKullanma)] = txtSkt,
                [nameof(KartBilgisi.Cvv)] = txtCvv
            };

            void KartAlanlariniTemizle()
            {
                txtKartNo.Text = "";
                txtSkt.Text = "";
                txtCvv.Text = "";
                onizleme.Numara = "";
                onizleme.SonKullanma = "";
                onizleme.Invalidate();
                txtKartNo.Focus();
            }

            // Bir sorunu ekranda gösterir: ilgili kutuyu kırmızı işaretler ve kısa bir uyarı verir.
            // Koltuk ya da seans sorunuysa müşteriyi koltuk seçimine geri götürür.
            void SorunuGoster(KontrolSonucu sorun)
            {
                if (sorun.Alan != null && alanlar.TryGetValue(sorun.Alan, out var kutu) && kutu is BaseEdit edit)
                {
                    hatalar.SetError(edit, sorun.Mesaj);
                    edit.Focus();
                }
                Mesaj.Uyari(sorun.Mesaj!, "Lütfen kontrol edin");

                if (sorun.Alan == "Koltuk")
                    KoltukAdimi(seans);
                else if (sorun.Alan == "Seans")
                    SeansAdimi(film);
            }

            odeButonu.Click += async (_, _) =>
            {
                hatalar.ClearErrors();
                if (!chkKosullar.Checked)
                {
                    Mesaj.Uyari("Devam etmek için satış koşullarını kabul edin.");
                    return;
                }

                var iletisim = new IletisimBilgisi { AdSoyad = txtAdSoyad.Text, Telefon = txtTelefon.Text, Eposta = txtEposta.Text };
                var kart = new KartBilgisi { KartSahibi = txtKartSahibi.Text, KartNumarasi = txtKartNo.Text, SonKullanma = txtSkt.Text, Cvv = txtCvv.Text };

                // 1) Önce her şeyi kontrol et (hata fırlatmaz)
                var kontrol = satisServisi.OnKontrol(seans, koltuklar, iletisim, kart);
                if (!kontrol.Gecerli)
                {
                    SorunuGoster(kontrol);
                    return;
                }

                // 2) Ödeme
                odeButonu.Enabled = false;
                odeButonu.Text = "Ödeme işleniyor...";
                bekleme.Visible = true;
                Cursor = Cursors.WaitCursor;
                OnlineSatisSonucu? sonuc = null;
                string? beklenmeyenHata = null;
                try
                {
                    await Task.Delay(1300); // banka onayı bekleniyormuş gibi
                    sonuc = satisServisi.SatinAl(seans, koltuklar, seciliTurler, iletisim, kart);
                }
                catch (Exception ex)
                {
                    // Yalnızca gerçekten beklenmeyen durumlar (ör. veritabanı erişilemedi) buraya düşer
                    beklenmeyenHata = ex.Message;
                }
                finally
                {
                    Cursor = Cursors.Default;
                    if (!odeButonu.IsDisposed)
                    {
                        odeButonu.Enabled = true;
                        odeButonu.Text = $"{tutar:c2}  Öde";
                        bekleme.Visible = false;
                    }
                }

                // 3) Sonuca göre devam
                if (beklenmeyenHata != null)
                {
                    Mesaj.Uyari(beklenmeyenHata, "Ödeme tamamlanamadı");
                    KoltukAdimi(seans);
                    return;
                }

                if (sonuc!.Basarili)
                {
                    BiletAdimi(sonuc);
                    return;
                }

                // Banka reddetti (ör. yetersiz bakiye): ekrandan çıkmadan seçenek sun
                using var pencere = new OdemeReddiFormu(
                    sonuc.Odeme.RetNedeni ?? "Ödeme onaylanmadı",
                    sonuc.Odeme.RetAciklamasi ?? "Bankanız işlemi onaylamadı. Kartınızdan herhangi bir tutar çekilmedi.",
                    tutar);
                pencere.ShowDialog(this);
                switch (pencere.Secim)
                {
                    case OdemeReddiFormu.Secenek.KoltuklariDegistir:
                        KoltukAdimi(seans);
                        break;
                    case OdemeReddiFormu.Secenek.Vazgec:
                        FilmAdimi();
                        break;
                    default:
                        KartAlanlariniTemizle();
                        break;
                }
            };

            sayfa.Controls.Add(formGrubu);
            sayfa.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 16, BackColor = Color.Transparent });
            sayfa.Controls.Add(ozetGrubu);
            formGrubu.BringToFront();
            SayfayiGoster(sayfa);
            txtAdSoyad.Focus();
        }

        // ==================================================================
        // 5) BİLET
        // ==================================================================
        private void BiletAdimi(OnlineSatisSonucu sonuc)
        {
            AdimaGec(4);
            var satis = sonuc.Satis;
            var odeme = sonuc.Odeme;

            var sayfa = Sayfa("✔  Ödemeniz alındı, iyi seyirler!",
                $"İşlem no: {odeme.IslemNo}  ·  {odeme.KartMarkasi} {odeme.MaskeliKart}  ·  Toplam {satis.Toplam:c2}  ·  " +
                $"{satis.Biletler.Count} bilet" +
                (satis.KampanyaAdi != null ? $"  ·  {satis.KampanyaAdi}: −{satis.Indirim:c2}" : ""));

            var biletler = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
            foreach (var bilet in satis.Biletler)
                biletler.Controls.Add(new BiletGorseli { Bilet = bilet });

            var altSerit = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = Color.Transparent,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 8, 0, 0)
            };
            var yeniBilet = AnaButon("Yeni Bilet Al");
            yeniBilet.Size = new Size(220, 48);
            yeniBilet.Click += (_, _) => Guvenli(FilmAdimi);
            var cikis = new SimpleButton { Text = "Çıkış", Size = new Size(140, 48), Margin = new Padding(12, 3, 3, 3) };
            cikis.Appearance.Font = new Font("Segoe UI Semibold", 11f);
            cikis.Click += (_, _) =>
            {
                GiriseDon = true;
                Close();
            };
            altSerit.Controls.Add(yeniBilet);
            altSerit.Controls.Add(cikis);

            var not = BilgiEtiketi(
                $"Biletleriniz {satis.MusteriAdi} adına kaydedildi. Salona girişte bilet kodunu ya da telefon numaranızı söylemeniz yeterli. " +
                $"Seans saatinden önce gişeden iptal edebilirsiniz.");
            not.Dock = DockStyle.Bottom;
            not.Height = 34;

            sayfa.Controls.Add(biletler);
            sayfa.Controls.Add(not);
            sayfa.Controls.Add(altSerit);
            biletler.BringToFront();
            SayfayiGoster(sayfa);
        }

        // ==================================================================
        // Yapay zekâ asistanı
        // ==================================================================
        private void AsistaniAcKapat()
        {
            asistanKutusu.Visible = !asistanKutusu.Visible;
            baslik.AsistanAcik = asistanKutusu.Visible;
            baslik.Invalidate();
        }

        /// <summary>
        /// Asistanın cevabında adı geçen ve satışa açık seansı olan filmler için "bilet al" düğmeleri oluşturur.
        /// Düğmeye basınca doğrudan o filmin seans seçimine gidilir.
        /// </summary>
        private void OnerilenFilmleriGoster(string cevap)
        {
            foreach (Control eski in oneriDugmeleri.Controls.Cast<Control>().ToList())
            {
                oneriDugmeleri.Controls.Remove(eski);
                eski.Dispose();
            }

            var acikFilmIdleri = SatisaAcikSeanslar(null).Select(s => s.FilmId).ToHashSet();
            var bulunanlar = raporServisi.VizyondakiFilmler(100)
                .Where(f => acikFilmIdleri.Contains(f.FilmId) && CevaptaGeciyor(cevap, f.Ad))
                .Take(4)
                .ToList();

            foreach (var film in bulunanlar)
            {
                var dugme = AnaButon($"{film.Ad}  –  bilet al  →");
                dugme.Appearance.Font = new Font("Segoe UI Semibold", 10f);
                dugme.Size = new Size(400, 38);
                dugme.Margin = new Padding(0, 0, 0, 6);
                dugme.Click += (_, _) => Guvenli(() => SeansAdimi(film));
                oneriDugmeleri.Controls.Add(dugme);
            }
        }

        /// <summary>Film adı (ya da "Dune: ..." gibi adlarda iki noktadan önceki kısım) cevapta geçiyor mu?</summary>
        private static bool CevaptaGeciyor(string cevap, string filmAdi)
        {
            if (cevap.Contains(filmAdi, StringComparison.CurrentCultureIgnoreCase))
                return true;
            int iki = filmAdi.IndexOf(':');
            return iki >= 4 && cevap.Contains(filmAdi[..iki], StringComparison.CurrentCultureIgnoreCase);
        }

        // ==================================================================
        // Yardımcılar
        // ==================================================================

        /// <summary>Önümüzdeki 7 günün, satışa açık ve boş koltuğu olan seansları (isteğe bağlı film filtresiyle).</summary>
        private List<SeansSatiri> SatisaAcikSeanslar(int? filmId)
        {
            var liste = new List<SeansSatiri>();
            for (int i = 0; i < GosterilecekGunSayisi; i++)
                liste.AddRange(seansServisi.Listele(DateTime.Today.AddDays(i), filmId).Where(s => s.SatisAcik && s.Bos > 0));
            return liste;
        }

        private void AdimaGec(int adim)
        {
            baslik.Adim = adim;
            baslik.Invalidate();
        }

        /// <summary>Başlık + açıklama (+ isteğe bağlı geri düğmesi) içeren boş bir adım sayfası.</summary>
        private Panel Sayfa(string baslikMetni, string aciklama, (string Metin, Action Islem)? geri = null)
        {
            var sayfa = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            var ust = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.Transparent };
            var lblBaslik = new LabelControl { Text = baslikMetni, AutoSizeMode = LabelAutoSizeMode.None, Location = new Point(0, 2), Size = new Size(1400, 42) };
            lblBaslik.Appearance.Font = new Font("Segoe UI Semibold", 20f);
            lblBaslik.Appearance.ForeColor = Tema.Yazi;
            var lblAciklama = new LabelControl { Text = aciklama, AutoSizeMode = LabelAutoSizeMode.None, Location = new Point(2, 46), Size = new Size(1400, 24) };
            lblAciklama.Appearance.Font = new Font("Segoe UI", 10.5f);
            lblAciklama.Appearance.ForeColor = Tema.SolukYazi;
            ust.Controls.Add(lblBaslik);
            ust.Controls.Add(lblAciklama);

            if (geri is { } g)
            {
                var geriButonu = new SimpleButton { Text = g.Metin, Size = new Size(140, 36), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
                geriButonu.Appearance.Font = new Font("Segoe UI Semibold", 10f);
                ust.Resize += (_, _) => geriButonu.Location = new Point(ust.Width - geriButonu.Width, 8);
                geriButonu.Click += (_, _) => Guvenli(g.Islem);
                ust.Controls.Add(geriButonu);
                geriButonu.BringToFront();
            }

            sayfa.Controls.Add(ust);
            return sayfa;
        }

        /// <summary>
        /// Saydam ve kaydırılabilir alanlar sinematik arka planın üzerinde kayarken iz bırakmasın diye
        /// her kaydırmada yeniden çizilir.
        /// </summary>
        private static void KaydirmadaYenile(ScrollableControl alan)
        {
            alan.Scroll += (_, _) => alan.Invalidate(true);
            alan.MouseWheel += (_, _) => alan.Invalidate(true);
        }

        private void SayfayiGoster(Panel sayfa)
        {
            icerik.SuspendLayout();
            foreach (Control eski in icerik.Controls.Cast<Control>().ToList())
            {
                icerik.Controls.Remove(eski);
                eski.Dispose();
            }
            icerik.Controls.Add(sayfa);
            icerik.ResumeLayout();
        }

        private static LabelControl AraBaslik(string metin)
        {
            var etiket = new LabelControl { Text = metin, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 34 };
            etiket.Appearance.Font = new Font("Segoe UI Semibold", 12.5f);
            etiket.Appearance.ForeColor = Tema.Yazi;
            etiket.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
            return etiket;
        }

        private static LabelControl BilgiEtiketi(string metin)
        {
            var etiket = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 900 };
            etiket.Appearance.Font = new Font("Segoe UI", 10f);
            etiket.Appearance.ForeColor = Tema.SolukYazi;
            etiket.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            return etiket;
        }

        /// <summary>Kırmızı, büyük "ana işlem" düğmesi.</summary>
        private static SimpleButton AnaButon(string metin)
        {
            var buton = new SimpleButton { Text = metin, Cursor = Cursors.Hand };
            buton.Appearance.Font = new Font("Segoe UI Semibold", 12f);
            buton.Appearance.BackColor = Tema.Vurgu;
            buton.Appearance.ForeColor = Color.White;
            buton.Appearance.Options.UseBackColor = true;
            buton.Appearance.Options.UseForeColor = true;
            buton.Appearance.Options.UseFont = true;
            buton.AppearanceHovered.BackColor = Tema.VurguKoyu;
            buton.AppearanceHovered.ForeColor = Color.White;
            buton.AppearanceHovered.Options.UseBackColor = true;
            buton.AppearanceHovered.Options.UseForeColor = true;
            return buton;
        }

        private static string YasAciklamasi(YasSiniri yas) =>
            yas == YasSiniri.GenelIzleyici ? "Genel izleyici" : $"{(int)yas} yaş ve üzeri";

        /// <summary>Kullanıcı hatalarını mesajla gösterir; uygulama kapanmaz.</summary>
        private static void Guvenli(Action islem)
        {
            try
            {
                islem();
            }
            catch (DogrulamaHatasi ex)
            {
                Mesaj.Uyari(ex.Message);
            }
            catch (Exception ex)
            {
                Mesaj.Hata("Beklenmeyen bir hata oluştu:\n\n" + ex.Message);
            }
        }

        // ==================================================================
        // Küçük çizim kontrolleri
        // ==================================================================

        /// <summary>Üst bant: logo, adım göstergesi (1–5) ve çıkış düğmesi.</summary>
        [DesignerCategory("")]
        private sealed class KioskBasligi : Control
        {
            private RectangleF cikisAlani;
            private RectangleF asistanAlani;
            private bool cikisUzerinde;
            private bool asistanUzerinde;

            public int Adim { get; set; }
            public bool AsistanAcik { get; set; }
            public event EventHandler? CikisTiklandi;
            public event EventHandler? AsistanTiklandi;

            public KioskBasligi()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                         | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                bool cikis = cikisAlani.Contains(e.Location);
                bool asistan = asistanAlani.Contains(e.Location);
                if (cikis == cikisUzerinde && asistan == asistanUzerinde) return;
                cikisUzerinde = cikis;
                asistanUzerinde = asistan;
                Cursor = cikis || asistan ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (cikisAlani.Contains(e.Location))
                    CikisTiklandi?.Invoke(this, EventArgs.Empty);
                else if (asistanAlani.Contains(e.Location))
                    AsistanTiklandi?.Invoke(this, EventArgs.Empty);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                var r = ClientRectangle;
                if (r.Width <= 0) return;

                using (var zemin = new LinearGradientBrush(r, Tema.Gece, Tema.VurguKoyu, 0f))
                {
                    zemin.InterpolationColors = new ColorBlend
                    {
                        Colors = new[] { Tema.Gece, Tema.Mor, Tema.VurguKoyu },
                        Positions = new[] { 0f, 0.6f, 1f }
                    };
                    g.FillRectangle(zemin, r);
                }

                // Logo + ad
                var daire = new RectangleF(28, (r.Height - 44) / 2f, 44, 44);
                using (var logo = new LinearGradientBrush(daire, Color.FromArgb(240, 70, 90), Color.FromArgb(160, 30, 60), 45f))
                    g.FillEllipse(logo, daire);
                using var beyaz = new SolidBrush(Color.White);
                using var soluk = new SolidBrush(Color.FromArgb(190, 255, 255, 255));
                using (var ikonFont = new Font("Segoe UI", 15f, FontStyle.Bold))
                    g.DrawString("▶", ikonFont, beyaz, daire, new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                using (var ad = new Font("Segoe UI Semibold", 15f))
                    g.DrawString(Marka.Ad, ad, beyaz, 84, r.Height / 2f - 22);
                using (var alt = new Font("Segoe UI", 9.5f))
                    g.DrawString("Online bilet  ·  Müşteri ekranı", alt, soluk, 86, r.Height / 2f + 4);

                var orta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                // ---- Sağdaki düğmelerin yerleri (adım göstergesi bunların solundaki boşluğa sığdırılır) ----
                using var dugmeFont = new Font("Segoe UI Semibold", 10f);
                string cikisMetni = r.Width < 1300 ? "Çıkış" : "Giriş ekranına dön";
                string asistanMetni = AsistanAcik ? "Asistanı kapat" : "Asistana Sor";
                var cikisBoyut = g.MeasureString(cikisMetni, dugmeFont);
                var asistanBoyut = g.MeasureString(asistanMetni, dugmeFont);
                cikisAlani = new RectangleF(r.Right - cikisBoyut.Width - 50, (r.Height - 36) / 2f, cikisBoyut.Width + 30, 36);
                asistanAlani = new RectangleF(cikisAlani.Left - asistanBoyut.Width - 42, cikisAlani.Top, asistanBoyut.Width + 30, 36);

                // ---- Adım göstergesi: logo ile düğmeler arasındaki alanın ortasında ----
                const float solSinir = 380;
                float sagSinir = asistanAlani.Left - 40;
                float adimAraligi = Math.Clamp((sagSinir - solSinir - 80) / (AdimAdlari.Length - 1), 64, 118);
                float toplam = (AdimAdlari.Length - 1) * adimAraligi;
                float x0 = Math.Max(solSinir + 40, (solSinir + sagSinir) / 2f - toplam / 2f);
                float cy = r.Height / 2f - 8;
                using var adimFont = new Font("Segoe UI", 9f, FontStyle.Bold);
                using var etiketFont = new Font("Segoe UI", 9f);

                for (int i = 0; i < AdimAdlari.Length; i++)
                {
                    float cx = x0 + i * adimAraligi;
                    if (i < AdimAdlari.Length - 1)
                    {
                        using var cizgi = new Pen(Color.FromArgb(i < Adim ? 230 : 70, 255, 255, 255), 2f);
                        g.DrawLine(cizgi, cx + 16, cy, cx + adimAraligi - 16, cy);
                    }

                    var d = new RectangleF(cx - 14, cy - 14, 28, 28);
                    bool tamam = i < Adim, simdiki = i == Adim;
                    using (var dolgu = new SolidBrush(simdiki ? Color.White : tamam ? Color.FromArgb(46, 170, 100) : Color.FromArgb(50, 255, 255, 255)))
                        g.FillEllipse(dolgu, d);
                    using (var yazi = new SolidBrush(simdiki ? Tema.VurguKoyu : Color.White))
                        g.DrawString(tamam ? "✓" : (i + 1).ToString(), adimFont, yazi, d, orta);
                    g.DrawString(AdimAdlari[i], etiketFont, simdiki ? beyaz : soluk, new RectangleF(cx - 50, cy + 16, 100, 18), orta);
                }

                // ---- Yapay zekâ asistanı düğmesi ----
                using (var yol = Tema.Yuvarlak(asistanAlani, 18))
                using (var dugme = new SolidBrush(asistanUzerinde || AsistanAcik ? Color.White : Color.FromArgb(225, 255, 255, 255)))
                    g.FillPath(dugme, yol);
                using (var mor = new SolidBrush(Tema.Mor))
                    g.DrawString(asistanMetni, dugmeFont, mor, asistanAlani, orta);

                // ---- Çıkış düğmesi ----
                using (var yol = Tema.Yuvarlak(cikisAlani, 18))
                using (var dugme = new SolidBrush(Color.FromArgb(cikisUzerinde ? 80 : 40, 255, 255, 255)))
                using (var kenar = new Pen(Color.FromArgb(120, 255, 255, 255)))
                {
                    g.FillPath(dugme, yol);
                    g.DrawPath(kenar, yol);
                }
                g.DrawString(cikisMetni, dugmeFont, beyaz, cikisAlani, orta);
            }
        }

        /// <summary>Seans adımında soldaki büyük film afişi.</summary>
        [DesignerCategory("")]
        private sealed class AfisCizimi : Control
        {
            public VizyonFilmi? Film { get; set; }

            public AfisCizimi()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                         | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                         | ControlStyles.SupportsTransparentBackColor, true);
                BackColor = Color.Transparent;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (Film == null) return;
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                float w = Width - 10;
                var r = new RectangleF(2, 4, w, Math.Min(Height - 12, w * 1.45f));
                using (var golgeYolu = Tema.Yuvarlak(new RectangleF(r.X + 3, r.Y + 6, r.Width, r.Height), 14))
                using (var golge = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                    g.FillPath(golge, golgeYolu);
                Tema.AfisCiz(g, r, Film.Ad, Film.Tur, Film.Puan, Film.YasSiniri, 1.35f, 14f, Film.Afis);
            }
        }
    }
}
