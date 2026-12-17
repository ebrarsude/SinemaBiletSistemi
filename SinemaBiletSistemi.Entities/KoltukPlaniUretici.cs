namespace SinemaBiletSistemi.Entities
{
    /// <summary>
    /// Bir salonun sıra ve koltuk sayısına göre koltuk planını üretir.
    /// Kurallar:
    ///  • VIP salonlarda bütün koltuklar VIP'tir.
    ///  • Diğer salonlarda en arka sıra VIP'tir (salonda en az 4 sıra varsa).
    ///  • İlk sıranın iki uç koltuğu engelli koltuğudur.
    /// </summary>
    public static class KoltukPlaniUretici
    {
        public const int EnFazlaSira = 20;   // A – T
        public const int EnFazlaKoltuk = 30;

        public static string SiraHarfi(int siraIndeksi) => ((char)('A' + siraIndeksi)).ToString();

        public static List<Koltuk> Uret(Salon salon)
        {
            var koltuklar = new List<Koltuk>();

            for (int sira = 0; sira < salon.SiraSayisi; sira++)
            {
                for (int no = 1; no <= salon.SiraBasinaKoltuk; no++)
                {
                    koltuklar.Add(new Koltuk
                    {
                        SalonId = salon.Id,
                        Salon = salon.Id == 0 ? salon : null,
                        SiraHarfi = SiraHarfi(sira),
                        Numara = no,
                        Tip = TipBelirle(salon, sira, no)
                    });
                }
            }

            return koltuklar;
        }

        private static KoltukTipi TipBelirle(Salon salon, int sira, int no)
        {
            if (salon.Tip == SalonTipi.VIP)
                return KoltukTipi.VIP;

            bool sonSira = sira == salon.SiraSayisi - 1;
            if (sonSira && salon.SiraSayisi >= 4)
                return KoltukTipi.VIP;

            bool ilkSiraUc = sira == 0 && (no == 1 || no == salon.SiraBasinaKoltuk);
            if (ilkSiraUc && salon.SiraBasinaKoltuk >= 4)
                return KoltukTipi.Engelli;

            return KoltukTipi.Normal;
        }
    }
}
