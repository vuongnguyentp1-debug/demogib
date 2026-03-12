
using System;
using System.Collections.Generic;
using System.Linq;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    public class ClashReport
    {
        public DateTime GeneratedAt { get; } = DateTime.Now;
        public List<ClashItem> Items { get; set; } = new List<ClashItem>();

        // Thống kê — dùng cho ViewModel bindings
        public int TotalCount => Items.Count;
        public int HighCount => Items.Count(i => i.Severity == "High");
        public int MediumCount => Items.Count(i => i.Severity == "Medium");
        public int ResolvedCount => Items.Count(i => i.IsResolved);
    }

    /// <summary>Dữ liệu trung gian giữa ElementCollector và ClashDetector</summary>
    
}