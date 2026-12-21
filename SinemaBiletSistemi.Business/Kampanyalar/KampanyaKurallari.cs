using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.Business.Kampanyalar
{
    /// <summary>Sepetteki bir bilet: hangi koltuk ve kampanya öncesi fiyatı.</summary>
    public sealed record SepetKalemi(int KoltukId, decimal Fiyat);

    /// <summary>
    /// Kampanya kurallarının ortak tabanı (soyut sınıf + çok biçimlilik).
    /// Her kampanya türü kendi koşulunu (KosulSaglaniyor) ve indirim hesabını (YeniFiyatlar) uygular.
    /// Yeni bir kampanya türü eklemek için yalnızca yeni bir alt sınıf yazmak yeterlidir.
    /// </summary>
    public abstract class KampanyaKurali
    {
        protected KampanyaKurali(Kampanya kampanya) => Kampanya = kampanya;

        public Kampanya Kampanya { get; }

        /// <summary>Kampanya aktif, tarih aralığında ve seans koşulunu sağlıyor mu?</summary>
        public bool GecerliMi(DateTime seansZamani)
        {
            var gun = seansZamani.Date;
            if (!Kampanya.Aktif || gun < Kampanya.BaslangicTarihi.Date)
                return false;
            if (Kampanya.BitisTarihi.HasValue && gun > Kampanya.BitisTarihi.Value.Date)
                return false;
            return KosulSaglaniyor(seansZamani);
        }

        protected abstract bool KosulSaglaniyor(DateTime seansZamani);

        /// <summary>Her koltuğun kampanya sonrası fiyatı (koltuk Id → fiyat).</summary>
        public abstract Dictionary<int, decimal> YeniFiyatlar(IReadOnlyList<SepetKalemi> kalemler);

        /// <summary>Kampanya kaydına uygun kural nesnesini üretir (fabrika metodu).</summary>
        public static KampanyaKurali Olustur(Kampanya kampanya) => kampanya.Tur switch
        {
            KampanyaTuru.GunIndirimi => new GunIndirimiKurali(kampanya),
            KampanyaTuru.MatineIndirimi => new MatineIndirimiKurali(kampanya),
            KampanyaTuru.AlOde => new AlOdeKurali(kampanya),
            _ => throw new NotSupportedException($"Bilinmeyen kampanya türü: {kampanya.Tur}")
        };

        protected static decimal Yuvarla(decimal tutar) => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Bütün biletlere aynı yüzde indirimi uygulayan kuralların ortak tabanı.</summary>
    public abstract class YuzdeIndirimKurali : KampanyaKurali
    {
        protected YuzdeIndirimKurali(Kampanya kampanya) : base(kampanya) { }

        public override Dictionary<int, decimal> YeniFiyatlar(IReadOnlyList<SepetKalemi> kalemler) =>
            kalemler.ToDictionary(k => k.KoltukId, k => Yuvarla(k.Fiyat * (100 - Kampanya.IndirimYuzde) / 100m));
    }

    /// <summary>Haftanın belirli günü indirim (ör. Salı %30).</summary>
    public sealed class GunIndirimiKurali : YuzdeIndirimKurali
    {
        public GunIndirimiKurali(Kampanya kampanya) : base(kampanya) { }

        protected override bool KosulSaglaniyor(DateTime seansZamani) =>
            Kampanya.Gun.HasValue && seansZamani.DayOfWeek == Kampanya.Gun.Value;
    }

    /// <summary>Erken seans indirimi (ör. 14:00'ten önce başlayan seanslar %20).</summary>
    public sealed class MatineIndirimiKurali : YuzdeIndirimKurali
    {
        public MatineIndirimiKurali(Kampanya kampanya) : base(kampanya) { }

        protected override bool KosulSaglaniyor(DateTime seansZamani) =>
            Kampanya.SaatOncesi.HasValue && seansZamani.Hour < Kampanya.SaatOncesi.Value;
    }

    /// <summary>
    /// X al Y öde (ör. 4 al 3 öde): biletler pahalıdan ucuza sıralanır, her X biletlik grupta
    /// en ucuz (X − Y) bilet ücretsiz olur. Grubu tamamlamayan biletler tam fiyattır.
    /// </summary>
    public sealed class AlOdeKurali : KampanyaKurali
    {
        public AlOdeKurali(Kampanya kampanya) : base(kampanya) { }

        protected override bool KosulSaglaniyor(DateTime seansZamani) => true;

        public override Dictionary<int, decimal> YeniFiyatlar(IReadOnlyList<SepetKalemi> kalemler)
        {
            var sonuc = kalemler.ToDictionary(k => k.KoltukId, k => k.Fiyat);
            int al = Kampanya.AlAdet, ode = Kampanya.OdeAdet;
            if (al < 2 || ode < 1 || ode >= al)
                return sonuc;

            var sirali = kalemler.OrderByDescending(k => k.Fiyat).ToList();
            for (int grup = 0; grup + al <= sirali.Count; grup += al)
            {
                // Grubun son (al - ode) bileti, yani en ucuzları ücretsiz
                for (int i = grup + ode; i < grup + al; i++)
                    sonuc[sirali[i].KoltukId] = 0m;
            }
            return sonuc;
        }
    }
}
