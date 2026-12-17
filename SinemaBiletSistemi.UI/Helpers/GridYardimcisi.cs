using System.Diagnostics;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace SinemaBiletSistemi.UI.Helpers
{
    /// <summary>
    /// DevExpress GridControl tablolarını bütün ekranlarda aynı görünüm ve davranışla hazırlar.
    /// </summary>
    public static class GridYardimcisi
    {
        public static (GridControl Grid, GridView View) Olustur(bool aramaPaneli = true)
        {
            var grid = new GridControl { Dock = DockStyle.Fill };
            var view = new GridView(grid);
            grid.MainView = view;

            view.OptionsBehavior.Editable = false;
            view.OptionsBehavior.ReadOnly = true;
            view.OptionsView.ShowGroupPanel = false;
            view.OptionsView.ShowIndicator = false;
            view.OptionsView.EnableAppearanceEvenRow = true;
            view.OptionsView.ColumnAutoWidth = true;
            view.OptionsSelection.EnableAppearanceFocusedCell = false;
            view.OptionsDetail.EnableMasterViewMode = false;
            view.OptionsFind.AlwaysVisible = aramaPaneli;
            view.OptionsFind.FindNullPrompt = "Aramak için yazın...";
            view.RowHeight = 30;

            return (grid, view);
        }

        public static GridColumn Kolon(GridView view, string alan, string baslik, int genislik = 0)
        {
            var kolon = view.Columns.AddVisible(alan, baslik);
            kolon.OptionsColumn.AllowEdit = false;
            if (genislik > 0)
                kolon.Width = genislik;
            return kolon;
        }

        public static GridColumn ParaKolonu(GridView view, string alan, string baslik, int genislik = 0)
        {
            var kolon = Kolon(view, alan, baslik, genislik);
            kolon.DisplayFormat.FormatType = FormatType.Numeric;
            kolon.DisplayFormat.FormatString = "c2";
            kolon.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
            return kolon;
        }

        public static GridColumn SayiKolonu(GridView view, string alan, string baslik, int genislik = 0, string bicim = "n0")
        {
            var kolon = Kolon(view, alan, baslik, genislik);
            kolon.DisplayFormat.FormatType = FormatType.Numeric;
            kolon.DisplayFormat.FormatString = bicim;
            kolon.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
            return kolon;
        }

        public static GridColumn TarihKolonu(GridView view, string alan, string baslik, int genislik = 0, string bicim = "dd.MM.yyyy")
        {
            var kolon = Kolon(view, alan, baslik, genislik);
            kolon.DisplayFormat.FormatType = FormatType.DateTime;
            kolon.DisplayFormat.FormatString = bicim;
            return kolon;
        }

        /// <summary>0–100 arası değeri ilerleme çubuğu olarak gösteren sütun (doluluk oranı için).</summary>
        public static GridColumn YuzdeKolonu(GridControl grid, GridView view, string alan, string baslik, int genislik = 0)
        {
            var cubuk = new RepositoryItemProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                ShowTitle = true,
                PercentView = true
            };
            grid.RepositoryItems.Add(cubuk);

            var kolon = Kolon(view, alan, baslik, genislik);
            kolon.ColumnEdit = cubuk;
            return kolon;
        }

        public static void AltToplam(GridView view, GridColumn kolon, SummaryItemType tip, string bicim)
        {
            view.OptionsView.ShowFooter = true;
            kolon.Summary.Add(tip, kolon.FieldName, bicim);
        }

        public static T? SeciliSatir<T>(GridView view) where T : class => view.GetFocusedRow() as T;

        /// <summary>Koşula uyan ilk satırı seçili hale getirir (yenilemeden sonra seçimi korumak için).</summary>
        public static void SatiraGit<T>(GridView view, Func<T, bool> kosul) where T : class
        {
            for (int i = 0; i < view.DataRowCount; i++)
            {
                if (view.GetRow(i) is T satir && kosul(satir))
                {
                    view.FocusedRowHandle = i;
                    return;
                }
            }
        }

        /// <summary>Tabloyu Excel ya da PDF dosyası olarak kaydeder.</summary>
        public static void DisaAktar(GridControl grid, string dosyaAdi, bool excel)
        {
            string uzanti = excel ? "xlsx" : "pdf";
            using var dialog = new SaveFileDialog
            {
                Title = excel ? "Excel'e Aktar" : "PDF'e Aktar",
                Filter = excel ? "Excel Dosyası (*.xlsx)|*.xlsx" : "PDF Dosyası (*.pdf)|*.pdf",
                FileName = $"{dosyaAdi}_{DateTime.Now:yyyyMMdd_HHmm}.{uzanti}"
            };
            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            if (excel)
                grid.ExportToXlsx(dialog.FileName);
            else
                grid.ExportToPdf(dialog.FileName);

            if (Mesaj.Onay($"Dosya kaydedildi:\n{dialog.FileName}\n\nŞimdi açmak ister misiniz?", "Dışa Aktarma"))
                Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
        }
    }
}
