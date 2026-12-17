using DevExpress.Images;
using DevExpress.Utils.Svg;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// DevExpress'in hazır SVG ikon kütüphanesinden ikon yükler.
    /// İkon bulunamazsa uygulama hata vermez, sadece ikonsuz devam eder.
    /// </summary>
    public static class Ikonlar
    {
        public const string Film = "svgimages/icon builder/electronics_video.svg";
        public const string Salon = "svgimages/icon builder/business_home.svg";
        public const string Seans = "svgimages/icon builder/business_calendar.svg";
        public const string Bilet = "svgimages/icon builder/shopping_cart.svg";
        public const string Musteri = "svgimages/business objects/bo_customer.svg";
        public const string Rapor = "svgimages/business objects/bo_report.svg";
        public const string Asistan = "svgimages/icon builder/actions_question.svg";
        public const string AnaSayfa = "svgimages/icon builder/actions_home.svg";

        public static SvgImage? Getir(string yol)
        {
            try
            {
                return ImageResourceCache.Default.GetSvgImage(yol);
            }
            catch
            {
                return null;
            }
        }
    }
}
