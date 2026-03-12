using Autodesk.Revit.UI;
using System;
using System.Windows;
using System.Windows.Input;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    public partial class ClashResultWindow : Window
    {
        private readonly ClashResultViewModel _vm;

        public ClashResultWindow(UIDocument uidoc)
        {
            InitializeComponent();
            _vm = new ClashResultViewModel(uidoc);
            DataContext = _vm;
        }

        // ── DataGrid double-click → Zoom ─────────────────────
        private void DataGrid_MouseDoubleClick(object sender,
            MouseButtonEventArgs e)
        {
            if (_vm.SelectedItem != null)
            {
                _vm.ZoomCommand.Execute(null);
                this.Hide();
            }
        }

        // ── Zoom to Clash ─────────────────────────────────────
        private void BtnZoom_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.ZoomCommand.CanExecute(null))
                _vm.ZoomCommand.Execute(null);
        }

        // ── Highlight Elements ────────────────────────────────
        private void BtnHighlight_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.HighlightCommand.CanExecute(null))
                _vm.HighlightCommand.Execute(null);
        }

        // ── Mark Resolved ─────────────────────────────────────
        private void BtnResolve_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.ResolveCommand.CanExecute(null))
                _vm.ResolveCommand.Execute(null);
        }

        // ── Export HTML ───────────────────────────────────────
        private void BtnExportHtml_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.ExportHtmlCommand.CanExecute(null))
                _vm.ExportHtmlCommand.Execute(null);
        }

        // ── Export Excel ──────────────────────────────────────
        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.ExportExcelCommand.CanExecute(null))
                _vm.ExportExcelCommand.Execute(null);
        }

        // ── Run Check ─────────────────────────────────────────
        
        private void BtnRunCheck_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _vm.ExecuteRunCheck();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message + "\n\n" + ex.StackTrace, "Lỗi Run Check");
            }
        }

        private void DataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {

        }
    }
}