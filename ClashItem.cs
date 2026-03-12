using System.ComponentModel;
using Autodesk.Revit.DB;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    public enum ClashType
    {
        PipeVsDuct,
        PipeVsCableTray,
        DuctVsBeam,
        CableTrayVsBeam
    }

    public class ClashItem : INotifyPropertyChanged
    {
        public int Index { get; set; }
        public ClashType Type { get; set; }
        public ElementId ElementA { get; set; }
        public ElementId ElementB { get; set; }
        public string NameA { get; set; }
        public string NameB { get; set; }
        public XYZ Location { get; set; }
        public double Overlap { get; set; }

        // ✅ Link support
        public ElementId LinkInstanceIdA { get; set; } = null;
        public ElementId LinkInstanceIdB { get; set; } = null;
        public bool IsFromLinkA => LinkInstanceIdA != null;
        public bool IsFromLinkB => LinkInstanceIdB != null;

        public string TypeLabel => Type switch
        {
            ClashType.PipeVsDuct => "Pipe vs Duct",
            ClashType.PipeVsCableTray => "Pipe vs Tray",
            ClashType.DuctVsBeam => "Duct vs Beam",
            ClashType.CableTrayVsBeam => "Tray vs Beam",
            _ => Type.ToString()
        };

        public string Severity => Type == ClashType.PipeVsDuct ||
                                      Type == ClashType.PipeVsCableTray
                                      ? "High" : "Medium";
        public string OverlapStr => $"{Overlap * 304.8:F0} mm";
        public string LocationStr => Location != null
            ? $"X:{Location.X * 304.8:F0}  Y:{Location.Y * 304.8:F0}  Z:{Location.Z * 304.8:F0} mm"
            : "—";

        private bool _isResolved;
        public bool IsResolved
        {
            get => _isResolved;
            set
            {
                if (_isResolved == value) return;
                _isResolved = value;
                OnPropertyChanged(nameof(IsResolved));
                OnPropertyChanged(nameof(StatusLabel));
            }
        }

        public string StatusLabel => IsResolved ? "✅ Resolved" : "⚠ Open";

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}