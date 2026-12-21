using System.Globalization;
using SinemaBiletSistemi.DataAccess.Repositories;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Servisler
{
    /// <summary>
    /// Film işlemleri ve film ile ilgili iş kuralları.
    /// </summary>
    public class FilmServisi
    {
        private static readonly CultureInfo Turkce = new("tr-TR");

        public List<Film> Listele(bool sadeceVizyondakiler = false)
        {
            using var uow = new UnitOfWork();
            var filmler = sadeceVizyondakiler
                ? uow.Filmler.Listele(f => f.VizyondaMi)
                : uow.Filmler.Listele();

            return filmler
                .OrderByDescending(f => f.VizyondaMi)
                .ThenBy(f => f.Ad, StringComparer.Create(Turkce, true))
                .ToList();
        }

        public Film? Getir(int id)
        {
            using var uow = new UnitOfWork();
            return uow.Filmler.GetirId(id);
        }

        public void Kaydet(Film film)
        {
            film.Ad = (film.Ad ?? "").Trim();
            film.Yonetmen = string.IsNullOrWhiteSpace(film.Yonetmen) ? null : film.Yonetmen.Trim();
            film.Aciklama = string.IsNullOrWhiteSpace(film.Aciklama) ? null : film.Aciklama.Trim();
            film.Oyuncular = string.IsNullOrWhiteSpace(film.Oyuncular) ? null : film.Oyuncular.Trim();

            Dogrula(film);

            using var uow = new UnitOfWork();

            string adKucuk = film.Ad.ToLower(Turkce);
            bool ayniAdVar = uow.Filmler
                .Listele(f => f.Id != film.Id)
                .Any(f => f.Ad.Trim().ToLower(Turkce) == adKucuk);
            if (ayniAdVar)
                throw new DogrulamaHatasi($"\"{film.Ad}\" adında bir film zaten kayıtlı.", nameof(Film.Ad));

            if (film.Id == 0)
                uow.Filmler.Ekle(film);
            else
                uow.Filmler.Guncelle(film);

            uow.Kaydet();
        }

        public void Sil(int id)
        {
            using var uow = new UnitOfWork();
            var film = uow.Filmler.GetirId(id)
                ?? throw new DogrulamaHatasi("Film bulunamadı; başka bir kullanıcı silmiş olabilir.");

            int seansSayisi = uow.Seanslar.Listele(s => s.FilmId == id).Count;
            if (seansSayisi > 0)
                throw new DogrulamaHatasi(
                    $"\"{film.Ad}\" filmine ait {seansSayisi} seans var, bu yüzden film silinemez.\n\n" +
                    "İpucu: Filmi silmek yerine düzenleyip \"Vizyonda\" işaretini kaldırabilirsiniz.");

            uow.Filmler.Sil(film);
            uow.Kaydet();
        }

        /// <summary>Afiş resmi en fazla 2 MB olabilir (ekran resmi küçültüp JPEG olarak kaydeder).</summary>
        public const int EnBuyukAfisBoyutu = 2 * 1024 * 1024;

        private static void Dogrula(Film film)
        {
            if (film.Oyuncular?.Length > 300)
                throw new DogrulamaHatasi("Oyuncular en fazla 300 karakter olabilir.", nameof(Film.Oyuncular));
            if (film.Afis != null && film.Afis.Length > EnBuyukAfisBoyutu)
                throw new DogrulamaHatasi("Afiş resmi çok büyük (en fazla 2 MB).", nameof(Film.Afis));
            if (string.IsNullOrWhiteSpace(film.Ad))
                throw new DogrulamaHatasi("Film adı boş bırakılamaz.", nameof(Film.Ad));
            if (film.Ad.Length > 150)
                throw new DogrulamaHatasi("Film adı en fazla 150 karakter olabilir.", nameof(Film.Ad));
            if (film.SureDakika < 30 || film.SureDakika > 300)
                throw new DogrulamaHatasi("Film süresi 30 ile 300 dakika arasında olmalıdır.", nameof(Film.SureDakika));
            if (film.Puan < 0 || film.Puan > 10)
                throw new DogrulamaHatasi("Puan 0 ile 10 arasında olmalıdır.", nameof(Film.Puan));
            if (film.Yonetmen?.Length > 100)
                throw new DogrulamaHatasi("Yönetmen adı en fazla 100 karakter olabilir.", nameof(Film.Yonetmen));
            if (film.Aciklama?.Length > 1000)
                throw new DogrulamaHatasi("Açıklama en fazla 1000 karakter olabilir.", nameof(Film.Aciklama));
            if (film.VizyonTarihi.Year < 1900 || film.VizyonTarihi > DateTime.Today.AddYears(2))
                throw new DogrulamaHatasi("Vizyon tarihi geçerli bir tarih olmalıdır.", nameof(Film.VizyonTarihi));
            if (!Enum.IsDefined(film.Tur))
                throw new DogrulamaHatasi("Lütfen bir film türü seçin.", nameof(Film.Tur));
        }
    }
}
