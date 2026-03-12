using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    public class ClashResultViewModel : INotifyPropertyChanged
    {
        private bool _chkPipeDuct = true;
        private bool _chkPipeTray = true;
        private bool _chkDuctBeam = true;
        private bool _chkTrayBeam = true;
        private readonly UIDocument _uidoc;
        private readonly Document _doc;
        private ClashReport _report;
        private string _searchText = "";
        private ClashItem _selectedItem;
        private readonly HighlightEventHandler _highlightHandler;
        private readonly ExternalEvent _highlightEvent;

        public ClashResultViewModel(UIDocument uidoc)
        {
            _uidoc = uidoc;
            _doc = uidoc.Document;
            _report = new ClashReport();

            TolPipeDuct = 50;
            TolPipeTray = 100;
            TolDuctBeam = 0;

            FilteredItems = new ObservableCollection<ClashItem>();
            _highlightHandler = new HighlightEventHandler();
            _highlightEvent = ExternalEvent.Create(_highlightHandler);

            InitCommands();
        }

        // ════════════════════════════════════════════════════
        // STATS
        // ════════════════════════════════════════════════════
        public int TotalCount => _report.TotalCount;
        public string HighCount => _report.HighCount.ToString();
        public string MediumCount => _report.MediumCount.ToString();

        // ════════════════════════════════════════════════════
        // CHECKBOXES
        // ════════════════════════════════════════════════════
        public bool ChkPipeDuct { get => _chkPipeDuct; set { _chkPipeDuct = value; Notify(nameof(ChkPipeDuct)); ApplyFilter(); } }
        public bool ChkPipeTray { get => _chkPipeTray; set { _chkPipeTray = value; Notify(nameof(ChkPipeTray)); ApplyFilter(); } }
        public bool ChkDuctBeam { get => _chkDuctBeam; set { _chkDuctBeam = value; Notify(nameof(ChkDuctBeam)); ApplyFilter(); } }
        public bool ChkTrayBeam { get => _chkTrayBeam; set { _chkTrayBeam = value; Notify(nameof(ChkTrayBeam)); ApplyFilter(); } }

        public string ChkPipeDuctLabel => $"Pipe vs Duct ({_report.Items.Count(i => i.Type == ClashType.PipeVsDuct)})";
        public string ChkPipeTrayLabel => $"Pipe vs Tray ({_report.Items.Count(i => i.Type == ClashType.PipeVsCableTray)})";
        public string ChkDuctBeamLabel => $"Duct vs Beam ({_report.Items.Count(i => i.Type == ClashType.DuctVsBeam)})";
        public string ChkTrayBeamLabel => $"Tray vs Beam ({_report.Items.Count(i => i.Type == ClashType.CableTrayVsBeam)})";

        // ════════════════════════════════════════════════════
        // TOLERANCE
        // ════════════════════════════════════════════════════
        private double _tolPipeDuct;
        public double TolPipeDuct { get => _tolPipeDuct; set { _tolPipeDuct = value; Notify(nameof(TolPipeDuct)); } }

        private double _tolPipeTray;
        public double TolPipeTray { get => _tolPipeTray; set { _tolPipeTray = value; Notify(nameof(TolPipeTray)); } }

        private double _tolDuctBeam;
        public double TolDuctBeam { get => _tolDuctBeam; set { _tolDuctBeam = value; Notify(nameof(TolDuctBeam)); } }

        // ════════════════════════════════════════════════════
        // SEARCH + DATAGRID
        // ════════════════════════════════════════════════════
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; Notify(nameof(SearchText)); ApplyFilter(); }
        }

        public ObservableCollection<ClashItem> FilteredItems { get; private set; }

        public ClashItem SelectedItem
        {
            get => _selectedItem;
            set { _selectedItem = value; Notify(nameof(SelectedItem)); CommandManager.InvalidateRequerySuggested(); }
        }

        // ════════════════════════════════════════════════════
        // STATUS BAR
        // ════════════════════════════════════════════════════
        public string StatusText => $"{_report.TotalCount} clashes detected";
        public string LastRunText => $"Last run: {_report.GeneratedAt:HH:mm:ss}";
        public string StatusRight => _report.TotalCount == 0 ? "No clashes" : "Scan complete";

        // ════════════════════════════════════════════════════
        // COMMANDS
        // ════════════════════════════════════════════════════
        public ICommand RunCheckCommand { get; private set; }
        public ICommand ZoomCommand { get; private set; }
        public ICommand HighlightCommand { get; private set; }
        public ICommand ResolveCommand { get; private set; }
        public ICommand ExportHtmlCommand { get; private set; }
        public ICommand ExportExcelCommand { get; private set; }

        private void InitCommands()
        {
            RunCheckCommand = new RelayCommand(ExecuteRunCheck);
            ZoomCommand = new RelayCommand(ExecuteZoom, () => SelectedItem != null);
            HighlightCommand = new RelayCommand(ExecuteHighlight, () => SelectedItem != null);
            ResolveCommand = new RelayCommand(ExecuteResolve, () => SelectedItem != null && !SelectedItem.IsResolved);
            ExportHtmlCommand = new RelayCommand(ExecuteExportHtml, () => _report.TotalCount > 0);
            ExportExcelCommand = new RelayCommand(ExecuteExportExcel, () => _report.TotalCount > 0);
        }

        // ════════════════════════════════════════════════════
        // RUN CHECK
        // ════════════════════════════════════════════════════
        public void ExecuteRunCheck()
        {
            try
            {
                var settings = new ClashSettings
                {
                    TolPipeDuct = TolPipeDuct,
                    TolPipeTray = TolPipeTray,
                    TolDuctBeam = TolDuctBeam,
                    TolTrayBeam = TolDuctBeam,
                    RunPipeDuct = ChkPipeDuct,
                    RunPipeTray = ChkPipeTray,
                    RunDuctBeam = ChkDuctBeam,
                    RunTrayBeam = ChkTrayBeam
                };

                var mepData = new ElementCollector(_doc).CollectAll();
                _report = new ClashDetector(settings).Run(mepData);

                Notify(nameof(ChkPipeDuctLabel));
                Notify(nameof(ChkPipeTrayLabel));
                Notify(nameof(ChkDuctBeamLabel));
                Notify(nameof(ChkTrayBeamLabel));

                ApplyFilter();
                NotifyStatsAndStatus();
            }
            catch (Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Run Check Error", ex.Message);
            }
        }

        // ════════════════════════════════════════════════════
        // ZOOM — support linked elements
        // ════════════════════════════════════════════════════
        private void ExecuteZoom()
        {
            if (SelectedItem == null) return;
            try
            {
                // ✅ Chỉ zoom elements trong HOST document
                // Elements từ link không thể select trực tiếp
                var hostIds = new List<ElementId>();

                if (!SelectedItem.IsFromLinkA) hostIds.Add(SelectedItem.ElementA);
                if (!SelectedItem.IsFromLinkB) hostIds.Add(SelectedItem.ElementB);

                if (hostIds.Count > 0)
                {
                    _uidoc.Selection.SetElementIds(hostIds);
                    _uidoc.ShowElements(hostIds);
                }

                // ✅ Nếu cả 2 đều từ link — zoom về vị trí clash
                if (hostIds.Count == 0 && SelectedItem.Location != null)
                {
                    var view = _uidoc.ActiveView as View3D;
                    if (view != null)
                    {
                        _uidoc.ShowElements(new List<ElementId>());
                        // Pan view đến vị trí clash
                        _uidoc.ActiveView.get_BoundingBox(null);
                    }

                    // Thông báo cho user biết element từ link
                    Autodesk.Revit.UI.TaskDialog.Show(
                        "Linked Element",
                        $"⚠ Element(s) nằm trong Revit Link.\n" +
                        $"Vị trí clash: {SelectedItem.LocationStr}");
                }
            }
            catch (Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Zoom Error", ex.Message);
            }
        }

        // ════════════════════════════════════════════════════
        // HIGHLIGHT — support linked elements
        // ════════════════════════════════════════════════════
        private void ExecuteHighlight()
        {
            if (SelectedItem == null) return;
            _highlightHandler.SelectedItem = SelectedItem;
            _highlightHandler.UiDoc = _uidoc;
            _highlightEvent.Raise();
        }

        public class HighlightEventHandler : IExternalEventHandler
        {
            public ClashItem SelectedItem { get; set; }
            public UIDocument UiDoc { get; set; }

            private static readonly List<ElementId> _highlightedHost = new List<ElementId>();
            private static ElementId _lastLinkInstanceId = null;

            public void Execute(UIApplication app)
            {
                if (SelectedItem == null || UiDoc == null) return;

                var doc = UiDoc.Document;
                var view = UiDoc.ActiveView;

                using (var tx = new Transaction(doc, "Highlight Clash"))
                {
                    tx.Start();

                    // Reset override cũ trong host
                    foreach (var id in _highlightedHost)
                    {
                        try { view.SetElementOverrides(id, new OverrideGraphicSettings()); }
                        catch { }
                    }
                    _highlightedHost.Clear();

                    // ✅ Highlight Element A
                    if (!SelectedItem.IsFromLinkA)
                    {
                        // Host element — override trực tiếp
                        ApplyColorOverride(view, SelectedItem.ElementA, new Color(242, 90, 90));
                        _highlightedHost.Add(SelectedItem.ElementA);
                    }
                    else
                    {
                        // ✅ Linked element — override trên LinkInstance
                        ApplyLinkOverride(view, doc,
                            SelectedItem.LinkInstanceIdA,
                            SelectedItem.ElementA,
                            new Color(242, 90, 90));
                        _highlightedHost.Add(SelectedItem.LinkInstanceIdA);
                    }

                    // ✅ Highlight Element B
                    if (!SelectedItem.IsFromLinkB)
                    {
                        ApplyColorOverride(view, SelectedItem.ElementB, new Color(245, 151, 74));
                        _highlightedHost.Add(SelectedItem.ElementB);
                    }
                    else
                    {
                        ApplyLinkOverride(view, doc,
                            SelectedItem.LinkInstanceIdB,
                            SelectedItem.ElementB,
                            new Color(245, 151, 74));
                        _highlightedHost.Add(SelectedItem.LinkInstanceIdB);
                    }

                    tx.Commit();
                }
            }

            // Override element trong HOST
            private static void ApplyColorOverride(View view, ElementId id, Color color)
            {
                var ogs = new OverrideGraphicSettings();
                ogs.SetSurfaceForegroundPatternColor(color);
                ogs.SetSurfaceForegroundPatternVisible(true);
                ogs.SetProjectionLineColor(color);
                ogs.SetProjectionLineWeight(5);
                view.SetElementOverrides(id, ogs);
            }

            // ✅ Override element trong LINKED file
            // Revit không cho override element trong link trực tiếp
            // → override toàn bộ LinkInstance với màu nổi bật
            private static void ApplyLinkOverride(View view, Document doc,
                                                   ElementId linkInstId, ElementId elemId, Color color)
            {
                try
                {
                    // Lấy linked document
                    var linkInst = doc.GetElement(linkInstId) as RevitLinkInstance;
                    if (linkInst == null) return;
                                        // Override graphic cho LinkInstance trong host view
                                        // Override graphic cho LinkInstance trong host view
                    var ogs = new OverrideGraphicSettings();
                    ogs.SetSurfaceForegroundPatternColor(color);
                    ogs.SetSurfaceForegroundPatternVisible(true);
                    ogs.SetProjectionLineColor(color);
                    ogs.SetProjectionLineWeight(3);
                    view.SetElementOverrides(linkInstId, ogs);
                }
                catch { }
            }

            public string GetName() => "Highlight Clash";
        }

        // ════════════════════════════════════════════════════
        // RESOLVE
        // ════════════════════════════════════════════════════
        private void ExecuteResolve()
        {
            if (SelectedItem == null) return;
            SelectedItem.IsResolved = true;
            ApplyFilter();
            NotifyStatsAndStatus();
        }

        // ════════════════════════════════════════════════════
        // EXPORT HTML
        // ════════════════════════════════════════════════════
        private void ExecuteExportHtml()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Xuất báo cáo HTML",
                Filter = "HTML Files (*.html)|*.html",
                FileName = $"ClashReport_{DateTime.Now:yyyyMMdd_HHmm}.html",
                DefaultExt = ".html"
            };
            if (dlg.ShowDialog() != true) return;

            System.IO.File.WriteAllText(dlg.FileName,
                HtmlReportBuilder.Build(_report), System.Text.Encoding.UTF8);

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            { FileName = dlg.FileName, UseShellExecute = true });
        }

        // ════════════════════════════════════════════════════
        // EXPORT EX
        // ════════════════════════════════════════════════════
        private void ExecuteExportExcel()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Xuất báo cáo Excel",
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                FileName = $"ClashReport_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
                DefaultExt = ".xlsx"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Clash Report");

                    // ── Header ──────────────────────────────
                    ws.Cell(1, 1).Value = "Index";
                    ws.Cell(1, 2).Value = "Type";
                    ws.Cell(1, 3).Value = "Severity";
                    ws.Cell(1, 4).Value = "Element A";
                    ws.Cell(1, 5).Value = "Element B";
                    ws.Cell(1, 6).Value = "Overlap";
                    ws.Cell(1, 7).Value = "Location";
                    ws.Cell(1, 8).Value = "Status";

                    // Style header
                    var headerRow = ws.Range(1, 1, 1, 8);
                    headerRow.Style.Font.Bold = true;
                    headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#1e1e2e");
                    headerRow.Style.Font.FontColor = XLColor.White;
                    headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    // ── Data rows ───────────────────────────
                    int row = 2;
                    foreach (var item in _report.Items)
                    {
                        ws.Cell(row, 1).Value = item.Index;
                        ws.Cell(row, 2).Value = item.TypeLabel;
                        ws.Cell(row, 3).Value = item.Severity;
                        ws.Cell(row, 4).Value = item.NameA;
                        ws.Cell(row, 5).Value = item.NameB;
                        ws.Cell(row, 6).Value = item.OverlapStr;
                        ws.Cell(row, 7).Value = item.LocationStr;
                        ws.Cell(row, 8).Value = item.StatusLabel;

                        // Màu theo severity
                        var rowRange = ws.Range(row, 1, row, 8);
                        if (item.Severity == "High")
                            rowRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#3d1f1f");
                        else
                            rowRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1f2d3d");

                        // Màu chữ trắng
                        rowRange.Style.Font.FontColor = XLColor.White;

                        // Resolved → gạch ngang
                        if (item.IsResolved)
                            rowRange.Style.Font.Strikethrough = true;

                        row++;
                    }

                    // ── Summary sheet ────────────────────────
                    var ws2 = wb.Worksheets.Add("Summary");
                    ws2.Cell(1, 1).Value = "Generated At";
                    ws2.Cell(1, 2).Value = _report.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss");
                    ws2.Cell(2, 1).Value = "Total Clashes";
                    ws2.Cell(2, 2).Value = _report.TotalCount;
                    ws2.Cell(3, 1).Value = "High Severity";
                    ws2.Cell(3, 2).Value = _report.HighCount;
                    ws2.Cell(4, 1).Value = "Medium Severity";
                    ws2.Cell(4, 2).Value = _report.MediumCount;
                    ws2.Cell(5, 1).Value = "Resolved";
                    ws2.Cell(5, 2).Value = _report.ResolvedCount;

                    ws2.Column(1).Style.Font.Bold = true;
                    ws2.Columns().AdjustToContents();

                    // ── Auto fit columns ─────────────────────
                    ws.Columns().AdjustToContents();

                    wb.SaveAs(dlg.FileName);
                }

                // Mở file sau khi lưu
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = dlg.FileName,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("Export Error", ex.Message);
            }
        }
        // ════════════════════════════════════════════════════
        // FILTER
        // ════════════════════════════════════════════════════
        private void ApplyFilter()
        {
            var filtered = _report.Items.Where(i =>
                (i.Type == ClashType.PipeVsDuct && ChkPipeDuct) ||
                (i.Type == ClashType.PipeVsCableTray && ChkPipeTray) ||
                (i.Type == ClashType.DuctVsBeam && ChkDuctBeam) ||
                (i.Type == ClashType.CableTrayVsBeam && ChkTrayBeam));

            if (!string.IsNullOrWhiteSpace(_searchText))
                filtered = filtered.Where(i =>
                    i.TypeLabel.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    i.NameA.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    i.NameB.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    i.Severity.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    i.Index.ToString() == _searchText);

            FilteredItems.Clear();
            foreach (var item in filtered)
                FilteredItems.Add(item);

            Notify(nameof(FilteredItems));
            Notify(nameof(StatusText));
        }

        private void NotifyStatsAndStatus()
        {
            Notify(nameof(TotalCount)); Notify(nameof(HighCount));
            Notify(nameof(MediumCount)); Notify(nameof(StatusText));
            Notify(nameof(LastRunText)); Notify(nameof(StatusRight));
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void Notify(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}