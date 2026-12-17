using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.UI.Forms
{
    [DesignerCategory("")]
    public class SeansDuzenleForm : DuzenlemeFormuTemel
    {
        private readonly Seans seans;
        private readonly SeansServisi servis = new();
        private readonly List<Film> filmler;
        private readonly List<Salon> salonlar;

        private readonly LookUpEdit lkFilm;
        private readonly LookUpEdit lkSalon;
        private readonly DateEdit dtTarih;
        private readonly ComboBoxEdit cmbSaat;
        private readonly SpinEdit spnFiyat;
        private readonly LabelControl lblBilgi;

        public SeansDuzenleForm(Seans? duzenlenecek = null, DateTime? varsayilanTarih = null)
            : base(duzenlenecek == null ? "Yeni Seans" : "Seans Düzenle", 600, 470)
        {
            var simdi = DateTime.Now;
            var ilkTarih = varsayilanTarih?.Date ?? DateTime.Today;
            if (ilkTarih < DateTime.Today) ilkTarih = DateTime.Today;

            seans = duzenlenecek ?? new Seans
            {
                BaslangicZamani = ilkTarih.Date.AddHours(ilkTarih == DateTime.Today ? Math.Min(23, simdi.Hour + 1) : 14)
            };

            // Açılır listeler: vizyondaki filmler (düzenlenen seansın filmi vizyondan kalkmışsa o da eklenir)
            var filmServisi = new FilmServisi();
            filmler = filmServisi.Listele(sadeceVizyondakiler: true);
            if (seans.FilmId > 0 && filmler.All(f => f.Id != seans.FilmId) && filmServisi.Getir(seans.FilmId) is Film eski)
                filmler.Add(eski);
            salonlar = new SalonServisi().SalonlariGetir();

            lkFilm = Duzen.Satir("Film *", new LookUpEdit());
            LookUpHazirla(lkFilm, filmler, "Film seçin...",
                (nameof(Film.Ad), "Film"), (nameof(Film.TurAdi), "Tür"), (nameof(Film.SureMetni), "Süre"), (nameof(Film.YasSiniriAdi), "Yaş"));

            lkSalon = Duzen.Satir("Salon *", new LookUpEdit());
            LookUpHazirla(lkSalon, salonlar, "Salon seçin...",
                (nameof(Salon.Ad), "Salon"), (nameof(Salon.TipAdi), "Tip"), (nameof(Salon.Kapasite), "Kapasite"));

            dtTarih = Duzen.Satir("Tarih *", TarihKutusu(seans.BaslangicZamani.Date));
            dtTarih.Properties.MinValue = DateTime.Today.AddYears(-1);

            cmbSaat = Duzen.Satir("Başlangıç saati *", new ComboBoxEdit());
            cmbSaat.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            var saatler = new List<string>();
            for (var saat = new TimeSpan(9, 0, 0); saat <= new TimeSpan(23, 45, 0); saat = saat.Add(TimeSpan.FromMinutes(15)))
                saatler.Add(saat.ToString(@"hh\:mm"));
            string mevcutSaat = seans.BaslangicZamani.ToString("HH:mm");
            if (!saatler.Contains(mevcutSaat))
            {
                saatler.Add(mevcutSaat);
                saatler.Sort(StringComparer.Ordinal);
            }
            foreach (var saatMetni in saatler)
                cmbSaat.Properties.Items.Add(saatMetni);
            cmbSaat.SelectedItem = mevcutSaat;

            spnFiyat = Duzen.Satir("Tam bilet fiyatı (₺) *", SayiKutusu(seans.Fiyat > 0 ? seans.Fiyat : 180, 1, 5000, 10, ondalikli: true));
            spnFiyat.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            spnFiyat.Properties.DisplayFormat.FormatString = "c2";

            lblBilgi = Duzen.BilgiSatiri("", 64);
            Duzen.Bitir();

            if (seans.FilmId > 0) lkFilm.EditValue = seans.FilmId;
            if (seans.SalonId > 0) lkSalon.EditValue = seans.SalonId;

            lkFilm.EditValueChanged += (_, _) => BilgiyiGuncelle();
            lkSalon.EditValueChanged += (_, _) =>
            {
                // Yeni seansta salon seçilince salon tipine uygun fiyat önerilir
                if (seans.Id == 0 && SeciliSalon() is Salon s)
                    spnFiyat.Value = SeansServisi.OnerilenFiyat(s.Tip);
                BilgiyiGuncelle();
            };
            dtTarih.EditValueChanged += (_, _) => BilgiyiGuncelle();
            cmbSaat.SelectedIndexChanged += (_, _) => BilgiyiGuncelle();

            AlanEsle(nameof(Seans.FilmId), lkFilm);
            AlanEsle(nameof(Seans.SalonId), lkSalon);
            AlanEsle(nameof(Seans.BaslangicZamani), cmbSaat);
            AlanEsle(nameof(Seans.Fiyat), spnFiyat);

            BilgiyiGuncelle();
        }

        private static void LookUpHazirla<T>(LookUpEdit kutu, List<T> kaynak, string bosYazi, params (string Alan, string Baslik)[] kolonlar)
        {
            kutu.Properties.DataSource = kaynak;
            kutu.Properties.DisplayMember = "Ad";
            kutu.Properties.ValueMember = "Id";
            kutu.Properties.NullText = bosYazi;
            kutu.Properties.ShowFooter = false;
            kutu.Properties.DropDownRows = Math.Min(12, Math.Max(3, kaynak.Count));
            kutu.Properties.BestFitMode = BestFitMode.BestFitResizePopup;
            kutu.Properties.Columns.Clear();
            foreach (var (alan, baslik) in kolonlar)
                kutu.Properties.Columns.Add(new LookUpColumnInfo(alan, baslik));
        }

        private Film? SeciliFilm() => lkFilm.EditValue is int id ? filmler.FirstOrDefault(f => f.Id == id) : null;
        private Salon? SeciliSalon() => lkSalon.EditValue is int id ? salonlar.FirstOrDefault(s => s.Id == id) : null;

        private DateTime BaslangicZamani()
        {
            var tarih = dtTarih.EditValue == null ? DateTime.Today : dtTarih.DateTime.Date;
            var saat = cmbSaat.SelectedItem is string s && TimeSpan.TryParse(s, out var t) ? t : TimeSpan.FromHours(14);
            return tarih.Add(saat);
        }

        private void BilgiyiGuncelle()
        {
            var film = SeciliFilm();
            var salon = SeciliSalon();
            var baslangic = BaslangicZamani();

            var satirlar = new List<string>();
            if (film != null)
            {
                var bitis = SeansServisi.BitisHesapla(baslangic, film.SureDakika);
                var salonBosalma = bitis.AddMinutes(SeansServisi.TemizlikSuresiDakika);
                satirlar.Add($"Film bitişi: {bitis:HH:mm}   •   Salon {salonBosalma:HH:mm}'de boşalır " +
                             $"({film.SureDakika} dk + {SeansServisi.TemizlikSuresiDakika} dk temizlik)");
            }
            if (salon != null)
                satirlar.Add($"{salon.Ad}: {salon.TipAdi}, {salon.Kapasite} koltuk  •  önerilen fiyat {SeansServisi.OnerilenFiyat(salon.Tip):c0}");
            if (baslangic < DateTime.Now && seans.Id == 0)
                satirlar.Add("⚠ Seçilen zaman geçmişte kalıyor.");

            lblBilgi.Text = satirlar.Count == 0 ? "Film ve salon seçince bitiş saati burada hesaplanır." : string.Join("\n", satirlar);
        }

        protected override void Kaydet()
        {
            servis.Kaydet(new Seans
            {
                Id = seans.Id,
                FilmId = SeciliFilm()?.Id ?? 0,
                SalonId = SeciliSalon()?.Id ?? 0,
                BaslangicZamani = BaslangicZamani(),
                Fiyat = Math.Round(spnFiyat.Value, 2)
            });
        }
    }
}
