using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SinemaBiletSistemi.Entities;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// Açılır listelerde (ComboBox) bir değeri Türkçe adıyla göstermek için küçük yardımcı sınıf.
    /// </summary>
    public sealed class Secenek<T>
    {
        public T Deger { get; }
        public string Ad { get; }

        public Secenek(T deger, string ad)
        {
            Deger = deger;
            Ad = ad;
        }

        public override string ToString() => Ad;
    }

    public static class Secenekler
    {
        public static IEnumerable<Secenek<FilmTuru>> FilmTurleri =>
            Enum.GetValues<FilmTuru>().Select(t => new Secenek<FilmTuru>(t, t.Metin()));

        public static IEnumerable<Secenek<YasSiniri>> YasSinirlari =>
            Enum.GetValues<YasSiniri>().Select(y => new Secenek<YasSiniri>(y, y.Metin()));

        public static IEnumerable<Secenek<SalonTipi>> SalonTipleri =>
            Enum.GetValues<SalonTipi>().Select(t => new Secenek<SalonTipi>(t, t.Metin()));

        public static IEnumerable<Secenek<KampanyaTuru>> KampanyaTurleri =>
            Enum.GetValues<KampanyaTuru>().Select(t => new Secenek<KampanyaTuru>(t, t.Metin()));

        /// <summary>Pazartesiden başlayarak haftanın günleri.</summary>
        public static IEnumerable<Secenek<DayOfWeek>> Gunler =>
            new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                    DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }
                .Select(g => new Secenek<DayOfWeek>(g, g.Metin()));

        public static IEnumerable<Secenek<KullaniciRolu>> Roller =>
            Enum.GetValues<KullaniciRolu>().Select(r => new Secenek<KullaniciRolu>(r, r.Metin()));

        /// <summary>Açılır listeyi seçeneklerle doldurur ve verilen değeri seçili yapar.</summary>
        public static void Doldur<T>(ComboBoxEdit kutu, IEnumerable<Secenek<T>> secenekler, T secili)
        {
            kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            kutu.Properties.Items.Clear();
            foreach (var s in secenekler)
            {
                kutu.Properties.Items.Add(s);
                if (EqualityComparer<T>.Default.Equals(s.Deger, secili))
                    kutu.SelectedItem = s;
            }
        }

        /// <summary>Açılır listede seçili seçeneğin değerini döndürür.</summary>
        public static T Deger<T>(ComboBoxEdit kutu, T varsayilan) =>
            kutu.SelectedItem is Secenek<T> s ? s.Deger : varsayilan;
    }
}
