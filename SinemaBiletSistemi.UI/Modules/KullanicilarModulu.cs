using System.ComponentModel;
using DevExpress.Data;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SinemaBiletSistemi.Business;
using SinemaBiletSistemi.Business.Servisler;
using SinemaBiletSistemi.UI.Forms;
using SinemaBiletSistemi.UI.Helpers;

namespace SinemaBiletSistemi.UI.Modules
{
    /// <summary>
    /// Kullanıcı yönetimi (yalnızca yönetici görür): personel hesapları, rolleri ve durumları.
    /// Hesaplar silinmez, pasif yapılır; böylece geçmiş kayıtlar korunur.
    /// </summary>
    [DesignerCategory("")]
    public class KullanicilarModulu : ModulTemel
    {
        private readonly KullaniciServisi servis = new();
        private readonly GridControl grid;
        private readonly GridView view;

        public KullanicilarModulu()
            : base("Kullanıcılar", "Sisteme giriş yapabilen personel hesaplarını yönetin. Hesaplar silinmez; gerekirse pasif yapılır.")
        {
            Buton("Yeni Kullanıcı", Ikonlar.Ekle, YeniKullanici);
            Buton("Düzenle", Ikonlar.Duzenle, Duzenle);
            Buton("Aktif / Pasif Yap", Ikonlar.Kullanicilar, AktiflikDegistir, "Pasif hesaplar giriş yapamaz.");
            Buton("Kilidi Aç", Ikonlar.Kilit, KilidiAc, "5 kez hatalı şifre girildiği için kilitlenen hesabı hemen açar.");
            Ayrac();
            Buton("Yenile", Ikonlar.Yenile, Yenile);

            var (g, v) = GridYardimcisi.Olustur();
            grid = g;
            view = v;
            GridYardimcisi.Kolon(view, nameof(KullaniciSatiri.Gosterim), "Ad Soyad", 200);
            GridYardimcisi.Kolon(view, nameof(KullaniciSatiri.KullaniciAdi), "Kullanıcı Adı", 130);
            GridYardimcisi.Kolon(view, nameof(KullaniciSatiri.RolAdi), "Rol", 120);
            GridYardimcisi.Kolon(view, nameof(KullaniciSatiri.Durum), "Durum", 80);
            GridYardimcisi.TarihKolonu(view, nameof(KullaniciSatiri.SonGirisTarihi), "Son Giriş", 140, "dd.MM.yyyy HH:mm");
            GridYardimcisi.TarihKolonu(view, nameof(KullaniciSatiri.KayitTarihi), "Kayıt Tarihi", 110);
            GridYardimcisi.AltToplam(view, view.Columns[nameof(KullaniciSatiri.Gosterim)], SummaryItemType.Count, "{0} kullanıcı");

            // Durum sütunu renkli; pasif hesaplar soluk, giriş yapan kullanıcı kalın
            view.RowCellStyle += (_, e) =>
            {
                if (view.GetRow(e.RowHandle) is not KullaniciSatiri k)
                    return;
                if (e.Column.FieldName == nameof(KullaniciSatiri.Durum))
                {
                    e.Appearance.ForeColor = !k.Aktif ? Color.Gray
                                          : k.Kilitli ? Color.FromArgb(214, 120, 20)
                                          : Color.FromArgb(46, 150, 80);
                    e.Appearance.FontStyleDelta = FontStyle.Bold;
                }
                else if (!k.Aktif)
                {
                    e.Appearance.ForeColor = Color.Gray;
                }
                if (k.BenMiyim && e.Column.FieldName == nameof(KullaniciSatiri.Gosterim))
                    e.Appearance.FontStyleDelta = FontStyle.Bold;
            };

            view.DoubleClick += (_, _) => GuvenliCalistir(Duzenle);
            IcerikEkle(grid);
        }

        public override void Yenile()
        {
            int? seciliId = GridYardimcisi.SeciliSatir<KullaniciSatiri>(view)?.Id;
            grid.DataSource = servis.Listele();
            if (seciliId.HasValue)
                GridYardimcisi.SatiraGit<KullaniciSatiri>(view, k => k.Id == seciliId.Value);
        }

        private KullaniciSatiri? Secili(string islem)
        {
            var secili = GridYardimcisi.SeciliSatir<KullaniciSatiri>(view);
            if (secili == null)
                Mesaj.Bilgi($"Lütfen {islem} kullanıcıyı seçin.");
            return secili;
        }

        private void YeniKullanici()
        {
            using var form = new KullaniciDuzenleForm();
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
            {
                Yenile();
                GridYardimcisi.SatiraGit<KullaniciSatiri>(view, k => k.Id == form.KaydedilenId);
            }
        }

        private void Duzenle()
        {
            var secili = Secili("düzenlemek istediğiniz");
            if (secili == null)
                return;

            var kullanici = servis.Getir(secili.Id);
            if (kullanici == null)
            {
                Mesaj.Uyari("Kullanıcı bulunamadı.");
                Yenile();
                return;
            }

            using var form = new KullaniciDuzenleForm(kullanici);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                Yenile();
        }

        private void AktiflikDegistir()
        {
            var secili = Secili("durumunu değiştirmek istediğiniz");
            if (secili == null)
                return;

            string soru = secili.Aktif
                ? $"{secili.AdSoyad} hesabı pasif yapılsın mı?\nBu kullanıcı artık giriş yapamaz."
                : $"{secili.AdSoyad} hesabı yeniden aktif yapılsın mı?";
            if (!Mesaj.Onay(soru))
                return;

            servis.AktiflikDegistir(secili.Id);
            Yenile();
        }

        private void KilidiAc()
        {
            var secili = Secili("kilidini açmak istediğiniz");
            if (secili == null)
                return;
            if (!secili.Kilitli)
            {
                Mesaj.Bilgi($"{secili.AdSoyad} hesabı kilitli değil.");
                return;
            }

            servis.KilidiAc(secili.Id);
            Mesaj.Bilgi($"{secili.AdSoyad} hesabının kilidi açıldı.");
            Yenile();
        }
    }
}
