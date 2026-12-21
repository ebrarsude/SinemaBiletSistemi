using System.ComponentModel;
using System.Text;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Controls;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Bilet satış ekranı.
    /// Solda günün seansları, ortada seçilen seansın koltuk haritası, sağda sepet bulunur.
    /// Boş koltuğa tıklayınca seçilir; dolu koltuğa tıklayınca bilet bilgisi gösterilir ve iptal edilebilir.
    /// </summary>
    [DesignerCategory("")]
    public class BiletSatisModulu : ModulTemel
    {
        private readonly SeansServisi seansServisi = new();
        private readonly BiletServisi biletServisi = new();
        private readonly MusteriServisi musteriServisi = new();

        private readonly DateEdit dtGun;
        private readonly GridControl seansGrid;
        private readonly GridView seansView;
        private readonly KoltukHaritasiControl harita;
        private readonly LabelControl lblFilm;
        private readonly LabelControl lblSeansBilgi;

        private readonly BiletTuruSecici turSecici;
        private readonly LabelControl lblKampanya;
        private readonly KampanyaServisi kampanyaServisi = new();
        private readonly ComboBoxEdit cmbBiletTuru;
        private readonly LookUpEdit lkMusteri;
        private readonly LabelControl lblToplam;
        private readonly SimpleButton btnSat;

        private readonly ComboBoxEdit cmbFilm;
        private int? seciliFilmId;
        private bool filmListesiDolduruluyor;

        private SeansSatiri? seciliSeans;

        public BiletSatisModulu()
            : base("Bilet Satışı", "1) Üstten günü ve filmi seçin  2) Soldan seansı seçin  3) Haritadan boş koltuklara tıklayın  4) Satışı tamamlayın. Dolu koltuğa tıklayarak bileti iptal edebilirsiniz.")
        {
            dtGun = AracEkle(new DateEdit { DateTime = DateTime.Today }, 170, "Gün:");
            dtGun.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            dtGun.Properties.DisplayFormat.FormatString = "dd MMMM yyyy, ddd";
            dtGun.EditValueChanged += (_, _) => GuvenliCalistir(Yenile);
            Buton("◀", Ikonlar.Seans, () => dtGun.DateTime = dtGun.DateTime.Date.AddDays(-1)).Width = 46;
            Buton("Bugün", Ikonlar.Seans, () => dtGun.DateTime = DateTime.Today);
            Buton("▶", Ikonlar.Seans, () => dtGun.DateTime = dtGun.DateTime.Date.AddDays(1)).Width = 46;
            Ayrac();

            // Film seçimi: önce film, sonra o filmin seansı, sonra koltuk
            cmbFilm = AracEkle(new ComboBoxEdit(), 230, "Film:");
            cmbFilm.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            cmbFilm.Properties.DropDownRows = 14;
            cmbFilm.SelectedIndexChanged += (_, _) =>
            {
                if (filmListesiDolduruluyor)
                    return;
                seciliFilmId = (cmbFilm.SelectedItem as Secenek<int?>)?.Deger;
                GuvenliCalistir(Yenile);
            };
            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);

            // ---------------- Sol: seans listesi ----------------
            var (g, v) = GridYardimcisi.Olustur(aramaPaneli: false);
            seansGrid = g;
            seansView = v;
            GridYardimcisi.Kolon(seansView, nameof(SeansSatiri.Saat), "Saat", 95);
            GridYardimcisi.Kolon(seansView, nameof(SeansSatiri.FilmAdi), "Film", 170);
            GridYardimcisi.Kolon(seansView, nameof(SeansSatiri.SalonAdi), "Salon", 110);
            GridYardimcisi.YuzdeKolonu(seansGrid, seansView, nameof(SeansSatiri.DolulukYuzde), "Doluluk", 90);
            seansView.RowStyle += (_, e) =>
            {
                if (seansView.GetRow(e.RowHandle) is SeansSatiri s && !s.SatisAcik)
                    e.Appearance.ForeColor = Color.Gray;
            };
            seansView.FocusedRowChanged += (_, _) => GuvenliCalistir(SeansSecildi);

            // ---------------- Orta: koltuk haritası ----------------
            lblFilm = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Top, Height = 32 };
            lblFilm.Appearance.Font = new Font("Segoe UI Semibold", 14f);
            lblSeansBilgi = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Top, Height = 26 };
            lblSeansBilgi.Appearance.ForeColor = Color.Gray;

            harita = new KoltukHaritasiControl
            {
                Dock = DockStyle.Fill,
                SecimYapilabilir = true,
                BosMetin = "Koltuk haritasını görmek için soldan bir seans seçin.",
                IpucuMetni = KoltukIpucu
            };
            harita.SecimDegisti += (_, _) => turSecici.Guncelle(harita.SeciliKoltuklar);
            harita.DoluKoltukTiklandi += (_, koltuk) => GuvenliCalistir(() => DoluKoltukIslemi(koltuk));

            var orta = new PanelControl { BorderStyle = BorderStyles.NoBorder, Padding = new Padding(10, 0, 10, 0) };
            orta.Controls.Add(harita);
            orta.Controls.Add(lblSeansBilgi);
            orta.Controls.Add(lblFilm);

            // ---------------- Sağ: sepet ----------------
            var sepetGrubu = new GroupControl { Text = "Sepet", Dock = DockStyle.Right, Width = 330 };
            var sepetDuzeni = new FormDuzeni(etiketGenisligi: 0);
            sepetDuzeni.Padding = new Padding(12, 10, 12, 10);

            // Her koltuk için ayrı bilet türü (ör. 2 tam + 1 öğrenci)
            turSecici = sepetDuzeni.Satir("", new BiletTuruSecici(), 170);
            turSecici.FiyatHesapla = (koltuk, tur) => seciliSeans == null
                ? 0
                : BiletServisi.KoltukFiyati(seciliSeans.Fiyat, seciliSeans.SalonTipi, koltuk.Tip, tur);
            turSecici.Degisti += (_, _) => { SepetiGuncelle(); harita.Invalidate(); };

            // Kısayol: seçili bütün koltukları tek seferde aynı türe çevir
            cmbBiletTuru = sepetDuzeni.Satir("", new ComboBoxEdit());
            cmbBiletTuru.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            cmbBiletTuru.Properties.NullText = "Tümünü şu türe çevir...";
            foreach (var tip in BiletTipi.Tumu)
                cmbBiletTuru.Properties.Items.Add(tip);
            cmbBiletTuru.SelectedIndexChanged += (_, _) =>
            {
                if (cmbBiletTuru.SelectedItem is BiletTipi tip)
                    turSecici.TumunuAyarla(tip.Tur);
            };

            lkMusteri = sepetDuzeni.Satir("", new LookUpEdit());
            lkMusteri.Properties.DisplayMember = nameof(MusteriSatiri.Gorunum);
            lkMusteri.Properties.ValueMember = nameof(MusteriSatiri.Id);
            lkMusteri.Properties.NullText = "Misafir (kayıtsız müşteri)";
            lkMusteri.Properties.ShowHeader = false;
            lkMusteri.Properties.ShowFooter = false;
            lkMusteri.Properties.Columns.Add(new LookUpColumnInfo(nameof(MusteriSatiri.Gorunum), "Müşteri"));
            lkMusteri.Properties.SearchMode = SearchMode.AutoFilter;
            lkMusteri.Properties.AllowNullInput = DefaultBoolean.True;

            var musteriButonlari = sepetDuzeni.Satir("", new TableLayoutPanel { ColumnCount = 2, BackColor = Color.Transparent }, 28);
            musteriButonlari.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            musteriButonlari.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var yeniMusteriButonu = new SimpleButton { Text = "Yeni müşteri", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 4, 0) };
            yeniMusteriButonu.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
            yeniMusteriButonu.ImageOptions.SvgImageSize = new Size(14, 14);
            yeniMusteriButonu.Click += (_, _) => GuvenliCalistir(YeniMusteri);
            var misafirButonu = new SimpleButton { Text = "Misafir", Dock = DockStyle.Fill, Margin = new Padding(4, 0, 0, 0) };
            misafirButonu.Click += (_, _) => lkMusteri.EditValue = null;
            musteriButonlari.Controls.Add(yeniMusteriButonu, 0, 0);
            musteriButonlari.Controls.Add(misafirButonu, 1, 0);

            lblKampanya = sepetDuzeni.Satir("", new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true }, 34);
            lblKampanya.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            lblKampanya.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            lblToplam = sepetDuzeni.Satir("", new LabelControl { AutoSizeMode = LabelAutoSizeMode.None }, 44);
            lblToplam.Appearance.Font = new Font("Segoe UI Semibold", 16f);
            lblToplam.Appearance.ForeColor = Color.FromArgb(46, 140, 80);
            lblToplam.Appearance.TextOptions.HAlignment = HorzAlignment.Far;

            btnSat = sepetDuzeni.Satir("", new SimpleButton { Text = "Satışı Tamamla" }, 44);
            btnSat.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Onay);
            btnSat.Appearance.Font = new Font("Segoe UI Semibold", 11f);
            btnSat.Click += (_, _) => GuvenliCalistir(SatisYap);

            var temizle = sepetDuzeni.Satir("", new SimpleButton { Text = "Seçimi Temizle" });
            temizle.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Iptal);
            temizle.Click += (_, _) => harita.SecimiTemizle();

            var ipucuEtiketi = sepetDuzeni.BilgiSatiri(
                "VIP salonu dışındaki VIP koltuklarda %25 fark uygulanır. " +
                "Dolu (kırmızı) koltuğa tıklayarak bilet bilgisini görebilir ve iptal edebilirsiniz.", 70);
            ipucuEtiketi.Appearance.ForeColor = Color.Gray;
            sepetDuzeni.Bitir();
            sepetGrubu.Controls.Add(sepetDuzeni);

            // ---------------- Yerleşim ----------------
            var sagTaraf = new PanelControl { BorderStyle = BorderStyles.NoBorder };
            sagTaraf.Controls.Add(orta);
            sagTaraf.Controls.Add(sepetGrubu);
            orta.Dock = DockStyle.Fill;

            var bolme = new SplitContainerControl { Horizontal = true, SplitterPosition = 420 };
            bolme.Panel1.Controls.Add(seansGrid);
            bolme.Panel2.Controls.Add(sagTaraf);
            sagTaraf.Dock = DockStyle.Fill;

            IcerikEkle(bolme);
            turSecici.Guncelle(Array.Empty<KoltukDurum>()); // boş sepet mesajı + SepetiGuncelle
        }

        public override void Yenile()
        {
            int? seciliId = seciliSeans?.Id;

            lkMusteri.Properties.DataSource = musteriServisi.Listele();

            var gununSeanslari = seansServisi.Listele(dtGun.DateTime.Date);
            FilmListesiniDoldur(gununSeanslari);

            var seanslar = seciliFilmId.HasValue
                ? gununSeanslari.Where(s => s.FilmId == seciliFilmId.Value).ToList()
                : gununSeanslari;
            seansGrid.DataSource = seanslar;

            if (seciliId.HasValue && seanslar.Any(s => s.Id == seciliId.Value))
                GridYardimcisi.SatiraGit<SeansSatiri>(seansView, s => s.Id == seciliId.Value);
            else if (seanslar.FirstOrDefault(s => s.SatisAcik) is SeansSatiri ilkAcik)
                GridYardimcisi.SatiraGit<SeansSatiri>(seansView, s => s.Id == ilkAcik.Id);

            SeansSecildi();
        }

        /// <summary>
        /// Ana sayfadaki afişe tıklanınca çağrılır: filmi seçer ve o filmin satışa açık
        /// seansı olan ilk günü (bugünden başlayarak 2 hafta içinde) gösterir.
        /// </summary>
        public void FilmSec(int filmId) => GuvenliCalistir(() =>
        {
            seciliFilmId = filmId;
            DateTime gun = DateTime.Today;
            for (int i = 0; i < 14; i++)
            {
                var aday = DateTime.Today.AddDays(i);
                if (seansServisi.Listele(aday, filmId).Any(s => s.SatisAcik))
                {
                    gun = aday;
                    break;
                }
            }

            if (dtGun.DateTime.Date != gun)
                dtGun.DateTime = gun;   // EditValueChanged → Yenile
            else if (IsHandleCreated)
                Yenile();
        });

        /// <summary>Film kutusunu seçilen gündeki filmlerle doldurur ("Tüm filmler" + her film ve seans sayısı).</summary>
        private void FilmListesiniDoldur(List<SeansSatiri> gununSeanslari)
        {
            filmListesiDolduruluyor = true;
            try
            {
                var secenekler = new List<Secenek<int?>> { new(null, $"Tüm filmler ({gununSeanslari.Count} seans)") };
                secenekler.AddRange(gununSeanslari
                    .GroupBy(s => new { s.FilmId, s.FilmAdi })
                    .OrderBy(g => g.Key.FilmAdi)
                    .Select(g => new Secenek<int?>(g.Key.FilmId, $"{g.Key.FilmAdi} ({g.Count()} seans)")));

                // Seçili film o gün oynamıyorsa yine de listede görünsün (0 seans)
                if (seciliFilmId.HasValue && secenekler.All(x => x.Deger != seciliFilmId))
                {
                    string ad = seansServisi.Listele(null, seciliFilmId).FirstOrDefault()?.FilmAdi ?? "Seçili film";
                    secenekler.Add(new Secenek<int?>(seciliFilmId, $"{ad} (bu gün seans yok)"));
                }

                cmbFilm.Properties.Items.BeginUpdate();
                cmbFilm.Properties.Items.Clear();
                foreach (var secenek in secenekler)
                    cmbFilm.Properties.Items.Add(secenek);
                cmbFilm.Properties.Items.EndUpdate();
                cmbFilm.SelectedItem = secenekler.First(x => x.Deger == seciliFilmId);
            }
            finally
            {
                filmListesiDolduruluyor = false;
            }
        }

        private void SeansSecildi()
        {
            seciliSeans = GridYardimcisi.SeciliSatir<SeansSatiri>(seansView);

            if (seciliSeans == null)
            {
                lblFilm.Text = "Seans seçilmedi";
                lblSeansBilgi.Text = seciliFilmId.HasValue
                    ? "Seçilen film bu gün oynamıyor. Üstten başka bir gün ya da \"Tüm filmler\" seçin."
                    : "Bu gün için seans yok ya da seçim yapılmadı.";
                harita.Yukle(Array.Empty<KoltukDurum>());
                return;
            }

            var koltuklar = biletServisi.KoltukDurumlari(seciliSeans.Id);
            int bos = koltuklar.Count(k => !k.Dolu);

            lblFilm.Text = $"{seciliSeans.FilmAdi}   ({seciliSeans.YasSiniriAdi}, {seciliSeans.SureDakika} dk)";
            lblSeansBilgi.Text =
                $"{seciliSeans.SalonAdi} ({seciliSeans.SalonTipiAdi})  •  {seciliSeans.Baslangic:dd MMMM dddd, HH:mm}  •  " +
                $"Tam bilet {seciliSeans.Fiyat:c2}  •  {bos} boş koltuk" +
                (seciliSeans.SatisAcik ? "" : "   —   SATIŞ KAPANDI");

            harita.SecimYapilabilir = seciliSeans.SatisAcik;
            harita.Yukle(koltuklar);
        }


        private decimal KoltukFiyati(KoltukDurum koltuk) =>
            seciliSeans == null
                ? 0
                : BiletServisi.KoltukFiyati(seciliSeans.Fiyat, seciliSeans.SalonTipi, koltuk.Tip, turSecici.TurGetir(koltuk.KoltukId));

        private string KoltukIpucu(KoltukDurum k)
        {
            if (k.Dolu)
                return $"Koltuk {k.Kod}  •  DOLU\n{k.MusteriAdi} – {k.BiletTuruAdi} – {k.OdenenTutar:c2}\nİptal için tıklayın";

            return $"Koltuk {k.Kod}  •  {k.Tip.Metin()}\n{KoltukFiyati(k):c2}  ({turSecici.TurGetir(k.KoltukId).Metin()})";
        }

        private void SepetiGuncelle()
        {
            var secili = harita.SeciliKoltuklar
                .OrderBy(k => k.SiraHarfi).ThenBy(k => k.Numara)
                .ToList();

            decimal toplam = secili.Sum(k => KoltukFiyati(k));
            lblKampanya.Text = "";
            if (seciliSeans != null && secili.Count > 0)
            {
                var hesap = kampanyaServisi.Hesapla(seciliSeans, secili, id => turSecici.TurGetir(id));
                toplam = hesap.Toplam;
                if (hesap.KampanyaVar)
                    lblKampanya.Text = $"<color=#3CC074>{hesap.KampanyaAdi}: −{hesap.Indirim:c2}</color>  <color=gray><s>{hesap.AraToplam:c2}</s></color>";
            }
            lblToplam.Text = $"Toplam: {toplam:c2}";
            btnSat.Enabled = secili.Count > 0 && seciliSeans?.SatisAcik == true;
            btnSat.Text = secili.Count > 0 ? $"Satışı Tamamla ({secili.Count} bilet)" : "Satışı Tamamla";
        }

        private void SatisYap()
        {
            if (seciliSeans == null) return;

            int? musteriId = lkMusteri.EditValue is int id ? id : null;
            var koltukTurleri = harita.SeciliKoltukIdleri.ToDictionary(id => id, id => turSecici.TurGetir(id));
            var sonuc = biletServisi.SatisYap(seciliSeans.Id, koltukTurleri, musteriId);

            var fis = new StringBuilder();
            fis.AppendLine($"Film:      {sonuc.FilmAdi}");
            fis.AppendLine($"Salon:     {sonuc.SalonAdi}");
            fis.AppendLine($"Seans:     {sonuc.SeansZamani:dd MMMM yyyy dddd, HH:mm}");
            fis.AppendLine($"Müşteri:   {sonuc.MusteriAdi}");
            fis.AppendLine($"Bilet:     {sonuc.BiletTuruAdi}");
            fis.AppendLine();
            foreach (var b in sonuc.Biletler)
                fis.AppendLine($"  {b.KoltukKodu,-5} {b.TurAdi,-9} {b.OdenenTutar,12:c2}     {b.BiletKodu}");
            fis.AppendLine();
            if (sonuc.KampanyaAdi != null)
                fis.AppendLine($"Kampanya:  {sonuc.KampanyaAdi}  (−{sonuc.Indirim:c2})");
            fis.AppendLine($"TOPLAM:    {sonuc.Toplam:c2}");

            Mesaj.Bilgi(fis.ToString(), $"✔ Satış tamamlandı – {sonuc.Biletler.Count} bilet");

            lkMusteri.EditValue = null;
            Yenile();
        }

        private void YeniMusteri()
        {
            using var form = new Forms.MusteriDuzenleForm();
            if (form.ShowDialog(FindForm()) != DialogResult.OK) return;

            lkMusteri.Properties.DataSource = musteriServisi.Listele();
            lkMusteri.EditValue = form.KaydedilenId;
        }

        private void DoluKoltukIslemi(KoltukDurum koltuk)
        {
            if (koltuk.BiletId == null || seciliSeans == null) return;

            string bilgi =
                $"Koltuk:      {koltuk.Kod} ({koltuk.Tip.Metin()})\n" +
                $"Bilet kodu:  {koltuk.BiletKodu}\n" +
                $"Müşteri:     {koltuk.MusteriAdi}\n" +
                $"Bilet türü:  {koltuk.BiletTuruAdi}\n" +
                $"Ödenen:      {koltuk.OdenenTutar:c2}";

            if (!seciliSeans.SatisAcik || seciliSeans.GectiMi)
            {
                Mesaj.Bilgi(bilgi + "\n\nSeans başladığı için bu bilet iptal edilemez.", "Bilet Bilgisi");
                return;
            }

            if (!Mesaj.Onay(bilgi + "\n\nBu bilet iptal edilsin mi?", "Bilet Bilgisi"))
                return;

            decimal iade = biletServisi.IptalEt(koltuk.BiletId.Value);
            Mesaj.Bilgi($"{koltuk.Kod} koltuğunun bileti iptal edildi.\nİade edilecek tutar: {iade:c2}", "İptal edildi");
            Yenile();
        }
    }
}
