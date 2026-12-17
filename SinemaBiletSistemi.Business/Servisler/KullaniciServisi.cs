using System.Text.RegularExpressions;
using SinemaBiletSistemi.Business.Guvenlik;
using SinemaBiletSistemi.DataAccess;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Kullanıcı girişi, şifre işlemleri ve kullanıcı yönetimi.
    /// Kurallar:
    ///  • 5 hatalı denemeden sonra hesap 5 dakika kilitlenir.
    ///  • Şifre en az 6 karakter olmalı, harf ve rakam içermeli.
    ///  • Sistemde her zaman en az bir aktif yönetici kalmalı.
    /// </summary>
    public class KullaniciServisi
    {
        public const int EnFazlaHataliDeneme = 5;
        public static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(5);

        private static readonly Regex KullaniciAdiDeseni = new(@"^[a-z0-9._]{3,30}$", RegexOptions.Compiled);

        // ------------------------------------------------------------------
        // Giriş
        // ------------------------------------------------------------------

        /// <summary>
        /// Kullanıcı adı ve şifreyi kontrol eder; doğruysa oturumu açar.
        /// Hatalıysa DogrulamaHatasi fırlatır (mesaj ekranda gösterilir).
        /// </summary>
        public OturumBilgisi GirisYap(string kullaniciAdi, string sifre)
        {
            string ad = Normallestir(kullaniciAdi);
            if (ad.Length == 0)
                throw new DogrulamaHatasi("Kullanıcı adını girin.", nameof(Kullanici.KullaniciAdi));
            if (string.IsNullOrEmpty(sifre))
                throw new DogrulamaHatasi("Şifreyi girin.", "Sifre");

            using var uow = new UnitOfWork();
            var kullanici = uow.Kullanicilar.Sorgu().FirstOrDefault(k => k.KullaniciAdi == ad);

            // Kullanıcı adının var olup olmadığı belli edilmez (güvenlik)
            const string genelHata = "Kullanıcı adı veya şifre hatalı.";
            if (kullanici == null)
                throw new DogrulamaHatasi(genelHata, "Sifre");

            if (kullanici.KilitliMi)
            {
                int dakika = (int)Math.Ceiling((kullanici.KilitBitisZamani!.Value - DateTime.Now).TotalMinutes);
                throw new DogrulamaHatasi(
                    $"Çok fazla hatalı deneme yapıldığı için hesap kilitlendi.\n{dakika} dakika sonra tekrar deneyin.", "Sifre");
            }

            if (!SifreOzetleyici.Dogrula(sifre, kullanici.SifreOzeti, kullanici.SifreTuzu))
            {
                kullanici.HataliDenemeSayisi++;
                string mesaj = genelHata;

                if (kullanici.HataliDenemeSayisi >= EnFazlaHataliDeneme)
                {
                    kullanici.KilitBitisZamani = DateTime.Now.Add(KilitSuresi);
                    kullanici.HataliDenemeSayisi = 0;
                    mesaj = $"Şifre {EnFazlaHataliDeneme} kez hatalı girildi. Hesap {KilitSuresi.TotalMinutes:0} dakika kilitlendi.";
                }
                else
                {
                    int kalan = EnFazlaHataliDeneme - kullanici.HataliDenemeSayisi;
                    if (kalan <= 2)
                        mesaj += $"\nHesap kilitlenmeden önce {kalan} deneme hakkınız kaldı.";
                }

                uow.Kaydet();
                throw new DogrulamaHatasi(mesaj, "Sifre");
            }

            if (!kullanici.Aktif)
                throw new DogrulamaHatasi("Bu hesap pasif durumda. Lütfen yöneticinize başvurun.", nameof(Kullanici.KullaniciAdi));

            var oncekiGiris = kullanici.SonGirisTarihi;
            kullanici.HataliDenemeSayisi = 0;
            kullanici.KilitBitisZamani = null;
            kullanici.SonGirisTarihi = DateTime.Now;
            uow.Kaydet();

            var bilgi = new OturumBilgisi
            {
                KullaniciId = kullanici.Id,
                KullaniciAdi = kullanici.KullaniciAdi,
                AdSoyad = kullanici.AdSoyad,
                Rol = kullanici.Rol,
                OncekiGiris = oncekiGiris
            };
            Oturum.Ac(bilgi);
            return bilgi;
        }

        /// <summary>Oturumu açık olan kullanıcının kendi şifresini değiştirmesi.</summary>
        public void SifreDegistir(string eskiSifre, string yeniSifre, string yeniSifreTekrar)
        {
            var oturum = Oturum.Aktif ?? throw new DogrulamaHatasi("Açık bir oturum yok.");

            using var uow = new UnitOfWork();
            var kullanici = uow.Kullanicilar.GetirId(oturum.KullaniciId)
                            ?? throw new DogrulamaHatasi("Kullanıcı bulunamadı.");

            if (!SifreOzetleyici.Dogrula(eskiSifre ?? "", kullanici.SifreOzeti, kullanici.SifreTuzu))
                throw new DogrulamaHatasi("Mevcut şifre hatalı.", "EskiSifre");

            SifreKurallariniKontrolEt(yeniSifre, "YeniSifre");
            if (yeniSifre != yeniSifreTekrar)
                throw new DogrulamaHatasi("Yeni şifre ile tekrarı aynı değil.", "YeniSifreTekrar");
            if (yeniSifre == eskiSifre)
                throw new DogrulamaHatasi("Yeni şifre eskisiyle aynı olamaz.", "YeniSifre");

            SifreAta(kullanici, yeniSifre);
            uow.Kaydet();
        }

        // ------------------------------------------------------------------
        // Kullanıcı yönetimi (yalnızca yönetici)
        // ------------------------------------------------------------------

        public List<KullaniciSatiri> Listele()
        {
            using var uow = new UnitOfWork();
            return uow.Kullanicilar.Listele()
                .OrderBy(k => k.Rol)
                .ThenBy(k => k.AdSoyad)
                .Select(k => new KullaniciSatiri
                {
                    Id = k.Id,
                    KullaniciAdi = k.KullaniciAdi,
                    AdSoyad = k.AdSoyad,
                    Rol = k.Rol,
                    Aktif = k.Aktif,
                    Kilitli = k.KilitliMi,
                    SonGirisTarihi = k.SonGirisTarihi,
                    KayitTarihi = k.OlusturmaTarihi,
                    BenMiyim = k.Id == Oturum.Aktif?.KullaniciId
                })
                .ToList();
        }

        public Kullanici? Getir(int id)
        {
            using var uow = new UnitOfWork();
            return uow.Kullanicilar.GetirId(id);
        }

        /// <summary>
        /// Yeni kullanıcı ekler ya da var olanı günceller.
        /// Yeni kullanıcıda şifre zorunludur; düzenlemede şifre boş bırakılırsa değişmez.
        /// </summary>
        public int Kaydet(Kullanici kullanici, string? sifre, string? sifreTekrar)
        {
            YoneticiMi();

            kullanici.KullaniciAdi = Normallestir(kullanici.KullaniciAdi);
            kullanici.AdSoyad = (kullanici.AdSoyad ?? "").Trim();
            bool yeni = kullanici.Id == 0;

            if (!KullaniciAdiDeseni.IsMatch(kullanici.KullaniciAdi))
                throw new DogrulamaHatasi(
                    "Kullanıcı adı 3–30 karakter olmalı; yalnızca küçük harf (Türkçe karakter hariç), rakam, nokta ve alt çizgi içerebilir.",
                    nameof(Kullanici.KullaniciAdi));
            if (kullanici.AdSoyad.Length < 3)
                throw new DogrulamaHatasi("Ad soyad en az 3 karakter olmalı.", nameof(Kullanici.AdSoyad));
            if (kullanici.AdSoyad.Length > 100)
                throw new DogrulamaHatasi("Ad soyad en fazla 100 karakter olabilir.", nameof(Kullanici.AdSoyad));
            if (!Enum.IsDefined(kullanici.Rol))
                throw new DogrulamaHatasi("Geçerli bir rol seçin.", nameof(Kullanici.Rol));

            bool sifreGirildi = !string.IsNullOrEmpty(sifre);
            if (yeni && !sifreGirildi)
                throw new DogrulamaHatasi("Yeni kullanıcı için şifre belirleyin.", "Sifre");
            if (sifreGirildi)
            {
                SifreKurallariniKontrolEt(sifre!, "Sifre");
                if (sifre != sifreTekrar)
                    throw new DogrulamaHatasi("Şifre ile tekrarı aynı değil.", "SifreTekrar");
            }

            using var uow = new UnitOfWork();

            if (uow.Kullanicilar.VarMi(k => k.KullaniciAdi == kullanici.KullaniciAdi && k.Id != kullanici.Id))
                throw new DogrulamaHatasi($"\"{kullanici.KullaniciAdi}\" kullanıcı adı zaten kullanılıyor.", nameof(Kullanici.KullaniciAdi));

            if (yeni)
            {
                SifreAta(kullanici, sifre!);
                uow.Kullanicilar.Ekle(kullanici);
            }
            else
            {
                var mevcut = uow.Kullanicilar.GetirId(kullanici.Id)
                             ?? throw new DogrulamaHatasi("Kullanıcı bulunamadı; silinmiş olabilir.");

                bool yetkiDusuyor = mevcut.Rol == KullaniciRolu.Yonetici &&
                                    (kullanici.Rol != KullaniciRolu.Yonetici || !kullanici.Aktif);
                if (yetkiDusuyor)
                {
                    if (mevcut.Id == Oturum.Aktif?.KullaniciId)
                        throw new DogrulamaHatasi("Kendi yönetici yetkinizi kaldıramaz veya hesabınızı pasif yapamazsınız.", nameof(Kullanici.Rol));
                    SonYoneticiKontrolu(uow, mevcut.Id);
                }

                mevcut.KullaniciAdi = kullanici.KullaniciAdi;
                mevcut.AdSoyad = kullanici.AdSoyad;
                mevcut.Rol = kullanici.Rol;
                mevcut.Aktif = kullanici.Aktif;
                if (sifreGirildi)
                {
                    SifreAta(mevcut, sifre!);
                    mevcut.KilitBitisZamani = null;
                    mevcut.HataliDenemeSayisi = 0;
                }
                kullanici = mevcut;
            }

            uow.Kaydet();
            return kullanici.Id;
        }

        /// <summary>Hesabı aktif/pasif yapar (kayıt silinmez).</summary>
        public void AktiflikDegistir(int id)
        {
            YoneticiMi();
            using var uow = new UnitOfWork();
            var kullanici = uow.Kullanicilar.GetirId(id) ?? throw new DogrulamaHatasi("Kullanıcı bulunamadı.");

            if (kullanici.Aktif)
            {
                if (kullanici.Id == Oturum.Aktif?.KullaniciId)
                    throw new DogrulamaHatasi("Kendi hesabınızı pasif yapamazsınız.");
                if (kullanici.Rol == KullaniciRolu.Yonetici)
                    SonYoneticiKontrolu(uow, kullanici.Id);
            }

            kullanici.Aktif = !kullanici.Aktif;
            uow.Kaydet();
        }

        /// <summary>Kilitli hesabın kilidini açar.</summary>
        public void KilidiAc(int id)
        {
            YoneticiMi();
            using var uow = new UnitOfWork();
            var kullanici = uow.Kullanicilar.GetirId(id) ?? throw new DogrulamaHatasi("Kullanıcı bulunamadı.");
            kullanici.KilitBitisZamani = null;
            kullanici.HataliDenemeSayisi = 0;
            uow.Kaydet();
        }

        // ------------------------------------------------------------------
        // İlk kurulum
        // ------------------------------------------------------------------

        /// <summary>Hiç kullanıcı yoksa varsayılan iki hesabı oluşturur.</summary>
        internal static void VarsayilanKullanicilariOlustur(SinemaDbContext db)
        {
            if (db.Kullanicilar.Any())
                return;

            db.Kullanicilar.Add(YeniHesap("admin", "Ebrar Sude Yıldırım", KullaniciRolu.Yonetici, "admin123"));
            db.Kullanicilar.Add(YeniHesap("gise", "Gişe Görevlisi", KullaniciRolu.GiseGorevlisi, "gise123"));
            db.SaveChanges();
        }

        private static Kullanici YeniHesap(string ad, string adSoyad, KullaniciRolu rol, string sifre)
        {
            var k = new Kullanici { KullaniciAdi = ad, AdSoyad = adSoyad, Rol = rol };
            SifreAta(k, sifre);
            return k;
        }

        // ------------------------------------------------------------------
        // Yardımcılar
        // ------------------------------------------------------------------

        private static string Normallestir(string? kullaniciAdi) =>
            (kullaniciAdi ?? "").Trim().ToLowerInvariant();

        private static void SifreAta(Kullanici kullanici, string sifre)
        {
            var (ozet, tuz) = SifreOzetleyici.Ozetle(sifre);
            kullanici.SifreOzeti = ozet;
            kullanici.SifreTuzu = tuz;
        }

        private static void SifreKurallariniKontrolEt(string? sifre, string alan)
        {
            if (string.IsNullOrEmpty(sifre) || sifre.Length < 6)
                throw new DogrulamaHatasi("Şifre en az 6 karakter olmalı.", alan);
            if (sifre.Length > 64)
                throw new DogrulamaHatasi("Şifre en fazla 64 karakter olabilir.", alan);
            if (!sifre.Any(char.IsLetter) || !sifre.Any(char.IsDigit))
                throw new DogrulamaHatasi("Şifre en az bir harf ve bir rakam içermeli.", alan);
            if (sifre.Any(char.IsWhiteSpace))
                throw new DogrulamaHatasi("Şifre boşluk içeremez.", alan);
        }

        private static void YoneticiMi()
        {
            if (Oturum.Aktif?.Rol != KullaniciRolu.Yonetici)
                throw new DogrulamaHatasi("Bu işlem için yönetici yetkisi gerekiyor.");
        }

        private static void SonYoneticiKontrolu(UnitOfWork uow, int haricId)
        {
            bool baskaYoneticiVar = uow.Kullanicilar.VarMi(k =>
                k.Id != haricId && k.Rol == KullaniciRolu.Yonetici && k.Aktif);
            if (!baskaYoneticiVar)
                throw new DogrulamaHatasi("Sistemde en az bir aktif yönetici kalmalı.", nameof(Kullanici.Rol));
        }
    }
}
