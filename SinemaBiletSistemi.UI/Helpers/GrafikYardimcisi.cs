using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// DevExpress ChartControl grafiklerini hazır ayarlarla oluşturur.
    /// </summary>
    public static class GrafikYardimcisi
    {
        /// <summary>Sütun grafiği (ör. günlere göre ciro).</summary>
        public static ChartControl SutunGrafigi(string baslik, string argumanAlani, string degerAlani, string seriAdi, string etiketDeseni)
        {
            var grafik = TemelGrafik(baslik);

            var seri = new Series(seriAdi, ViewType.Bar)
            {
                ArgumentDataMember = argumanAlani,
                ArgumentScaleType = ScaleType.Qualitative,
                LabelsVisibility = DefaultBoolean.True
            };
            seri.ValueDataMembers.AddRange(new[] { degerAlani });
            seri.Label.TextPattern = etiketDeseni;

            grafik.Series.Add(seri);
            grafik.Legend.Visibility = DefaultBoolean.False;
            return grafik;
        }

        /// <summary>Halka (pasta) grafiği (ör. filmlere göre ciro payı).</summary>
        public static ChartControl HalkaGrafigi(string baslik, string argumanAlani, string degerAlani, string seriAdi)
        {
            var grafik = TemelGrafik(baslik);

            var seri = new Series(seriAdi, ViewType.Doughnut)
            {
                ArgumentDataMember = argumanAlani,
                ArgumentScaleType = ScaleType.Qualitative,
                LabelsVisibility = DefaultBoolean.True
            };
            seri.ValueDataMembers.AddRange(new[] { degerAlani });
            seri.Label.TextPattern = "{VP:p0}";

            grafik.Series.Add(seri);
            grafik.Legend.Visibility = DefaultBoolean.True;
            grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
            return grafik;
        }

        public static void VeriBagla(ChartControl grafik, object? kaynak) => grafik.DataSource = kaynak;

        private static ChartControl TemelGrafik(string baslik)
        {
            var grafik = new ChartControl { Dock = DockStyle.Fill };
            grafik.Titles.Add(new ChartTitle { Text = baslik });
            grafik.BorderOptions.Visibility = DefaultBoolean.False;
            return grafik;
        }
    }
}
