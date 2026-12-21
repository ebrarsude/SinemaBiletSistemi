using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Forms
{
    [DesignerCategory("")]
    public class FilmDuzenleForm : DuzenlemeFormuTemel
    {
        private readonly Film film;
        private readonly FilmServisi servis = new();

        private readonly TextEdit txtAd;
        private readonly ComboBoxEdit cmbTur;
        private readonly SpinEdit spnSure;
        private readonly ComboBoxEdit cmbYas;
        private readonly TextEdit txtYonetmen;
        private readonly TextEdit txtOyuncular;
        private readonly DateEdit dtVizyon;
        private readonly SpinEdit spnPuan;
        private readonly CheckEdit chkVizyonda;
        private readonly MemoEdit memAciklama;
        private readonly PictureEdit picAfis;
        private byte[]? afisVerisi;

        public FilmDuzenleForm(Film? duzenlenecek = null)
            : base(duzenlenecek == null ? "Yeni Film" : $"Film Düzenle – {duzenlenecek.Ad}", 560, 760)
        {
            film = duzenlenecek ?? new Film
            {
                Tur = FilmTuru.Aksiyon,
                SureDakika = 120,
                YasSiniri = YasSiniri.Yas13,
                Puan = 7,
                VizyonTarihi = DateTime.Today,
                VizyondaMi = true
            };

            txtAd = Duzen.Satir("Film adı *", MetinKutusu(film.Ad, 150, "Örn: Yıldızlararası"));

            cmbTur = Duzen.Satir("Tür *", new ComboBoxEdit());
            Secenekler.Doldur(cmbTur, Secenekler.FilmTurleri, film.Tur);

            spnSure = Duzen.Satir("Süre (dakika) *", SayiKutusu(film.SureDakika, 30, 300, 5));

            cmbYas = Duzen.Satir("Yaş sınırı *", new ComboBoxEdit());
            Secenekler.Doldur(cmbYas, Secenekler.YasSinirlari, film.YasSiniri);

            txtYonetmen = Duzen.Satir("Yönetmen", MetinKutusu(film.Yonetmen, 100));
            txtOyuncular = Duzen.Satir("Oyuncular", MetinKutusu(film.Oyuncular, 300, "Virgülle ayırın: Oyuncu 1, Oyuncu 2"));
            dtVizyon = Duzen.Satir("Vizyon tarihi", TarihKutusu(film.VizyonTarihi));
            spnPuan = Duzen.Satir("Puan (0 – 10)", SayiKutusu((decimal)film.Puan, 0, 10, 0.1m, ondalikli: true));
            spnPuan.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            spnPuan.Properties.DisplayFormat.FormatString = "0.0";

            chkVizyonda = Duzen.Satir("Durum", new CheckEdit { Checked = film.VizyondaMi });
            chkVizyonda.Properties.Caption = "Vizyonda (seans açılabilir)";

            memAciklama = Duzen.Satir("Açıklama / Özet", new MemoEdit { Text = film.Aciklama ?? "" }, 80);
            memAciklama.Properties.MaxLength = 1000;

            // ---- Afiş resmi ----
            afisVerisi = film.Afis;
            var afisSatiri = Duzen.Satir("Afiş resmi", new PanelControl { BorderStyle = BorderStyles.NoBorder }, 150);
            picAfis = new PictureEdit { Dock = DockStyle.Left, Width = 100 };
            picAfis.Properties.SizeMode = PictureSizeMode.Zoom;
            picAfis.Properties.ShowMenu = false;
            picAfis.Properties.NullText = "Afiş yok";
            picAfis.Cursor = Cursors.Hand;
            picAfis.Click += (_, _) => AfisSec();
            ResmiGoster();

            var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(12, 0, 0, 0), BackColor = Color.Transparent };
            var btnSec = new SimpleButton { Text = "Resim Seç...", Width = 150, Height = 32 };
            btnSec.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Film);
            btnSec.ImageOptions.SvgImageSize = new Size(16, 16);
            btnSec.Click += (_, _) => AfisSec();
            var btnKaldir = new SimpleButton { Text = "Afişi Kaldır", Width = 150, Height = 32 };
            btnKaldir.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Sil);
            btnKaldir.ImageOptions.SvgImageSize = new Size(16, 16);
            btnKaldir.Click += (_, _) => { afisVerisi = null; ResmiGoster(); };
            var afisNotu = new LabelControl
            {
                Text = "JPG / PNG. Resim otomatik küçültülür. Afiş yoksa türüne göre renkli bir afiş çizilir.",
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 230
            };
            afisNotu.Appearance.ForeColor = Tema.SolukYazi;
            afisNotu.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            dugmeler.Controls.AddRange(new Control[] { btnSec, btnKaldir, afisNotu });

            afisSatiri.Controls.Add(dugmeler);
            afisSatiri.Controls.Add(picAfis);

            Duzen.BilgiSatiri("* ile işaretli alanların doldurulması zorunludur.");
            Duzen.Bitir();

            AlanEsle(nameof(Film.Ad), txtAd);
            AlanEsle(nameof(Film.Tur), cmbTur);
            AlanEsle(nameof(Film.SureDakika), spnSure);
            AlanEsle(nameof(Film.Yonetmen), txtYonetmen);
            AlanEsle(nameof(Film.Oyuncular), txtOyuncular);
            AlanEsle(nameof(Film.VizyonTarihi), dtVizyon);
            AlanEsle(nameof(Film.Puan), spnPuan);
            AlanEsle(nameof(Film.Aciklama), memAciklama);
            AlanEsle(nameof(Film.Afis), picAfis);
        }

        protected override void Kaydet()
        {
            film.Ad = txtAd.Text;
            film.Tur = Secenekler.Deger(cmbTur, film.Tur);
            film.SureDakika = (int)spnSure.Value;
            film.YasSiniri = Secenekler.Deger(cmbYas, film.YasSiniri);
            film.Yonetmen = txtYonetmen.Text;
            film.Oyuncular = txtOyuncular.Text;
            film.VizyonTarihi = dtVizyon.EditValue == null ? DateTime.Today : dtVizyon.DateTime.Date;
            film.Puan = Math.Round((double)spnPuan.Value, 1);
            film.VizyondaMi = chkVizyonda.Checked;
            film.Aciklama = memAciklama.Text;
            film.Afis = afisVerisi;

            servis.Kaydet(film);
        }

        // ------------------------------------------------------------------
        // Afiş resmi seçme: resim 400x600 kutusuna sığacak şekilde küçültülüp JPEG olarak saklanır
        // ------------------------------------------------------------------
        private void AfisSec()
        {
            using var dosyaSec = new OpenFileDialog
            {
                Title = "Afiş resmi seçin",
                Filter = "Resim dosyaları (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp|Tüm dosyalar (*.*)|*.*"
            };
            if (dosyaSec.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                using var kaynak = Image.FromFile(dosyaSec.FileName);
                afisVerisi = KucultVeKodla(kaynak, 400, 600);
                ResmiGoster();
            }
            catch (Exception ex)
            {
                Mesaj.Uyari("Resim açılamadı. Lütfen JPG veya PNG biçiminde bir resim seçin.\n\n" + ex.Message);
            }
        }

        private void ResmiGoster()
        {
            picAfis.Image = Tema.ResimGetir(afisVerisi);
        }

        private static byte[] KucultVeKodla(Image kaynak, int enFazlaGenislik, int enFazlaYukseklik)
        {
            double oran = Math.Min(1.0, Math.Min((double)enFazlaGenislik / kaynak.Width, (double)enFazlaYukseklik / kaynak.Height));
            int w = Math.Max(1, (int)(kaynak.Width * oran));
            int h = Math.Max(1, (int)(kaynak.Height * oran));

            using var kucuk = new Bitmap(w, h);
            using (var g = Graphics.FromImage(kucuk))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Black);
                g.DrawImage(kaynak, 0, 0, w, h);
            }

            var jpeg = ImageCodecInfo.GetImageEncoders().First(k => k.FormatID == ImageFormat.Jpeg.Guid);
            using var parametreler = new EncoderParameters(1);
            parametreler.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
            using var akis = new MemoryStream();
            kucuk.Save(akis, jpeg, parametreler);
            return akis.ToArray();
        }
    }
}
