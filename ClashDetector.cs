using Autodesk.Revit.DB;

using System.Collections.Generic;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    public class ClashDetector
    {
        private readonly ClashSettings _settings;

        public ClashDetector(ClashSettings settings)
        {
            _settings = settings;
        }

        public ClashReport Run(MEPCollectionData data)
        {
            var report = new ClashReport();
            int index = 1;

            if (_settings.RunPipeDuct)
                CheckPairs(data.Pipes, data.Ducts,
                           ClashType.PipeVsDuct,
                           BoundingBoxHelper.MmToFeet(_settings.TolPipeDuct),
                           report, ref index);

            if (_settings.RunPipeTray)
                CheckPairs(data.Pipes, data.CableTrays,
                           ClashType.PipeVsCableTray,
                           BoundingBoxHelper.MmToFeet(_settings.TolPipeTray),
                           report, ref index);

            if (_settings.RunDuctBeam)
                CheckPairs(data.Ducts, data.Beams,
                           ClashType.DuctVsBeam,
                           BoundingBoxHelper.MmToFeet(_settings.TolDuctBeam),
                           report, ref index);

            if (_settings.RunTrayBeam)
                CheckPairs(data.CableTrays, data.Beams,
                           ClashType.CableTrayVsBeam,
                           BoundingBoxHelper.MmToFeet(_settings.TolTrayBeam),
                           report, ref index);

            return report;
        }

        private void CheckPairs(
            List<ElementWithTransform> groupA,
            List<ElementWithTransform> groupB,
            ClashType type,
            double toleranceFeet,
            ClashReport report,
            ref int index)
        {
            foreach (var a in groupA)
            {
                BoundingBoxXYZ bbA = a.GetTransformedBoundingBox();
                if (bbA == null) continue;

                var outline = new Outline(
                    new XYZ(bbA.Min.X - toleranceFeet,
                            bbA.Min.Y - toleranceFeet,
                            bbA.Min.Z - toleranceFeet),
                    new XYZ(bbA.Max.X + toleranceFeet,
                            bbA.Max.Y + toleranceFeet,
                            bbA.Max.Z + toleranceFeet));

                foreach (var b in groupB)
                {
                    BoundingBoxXYZ bbB = b.GetTransformedBoundingBox();
                    if (bbB == null) continue;

                    if (!BoundingBoxHelper.Intersects(bbA, bbB, toleranceFeet)) continue;

                    report.Items.Add(new ClashItem
                    {
                        Index = index++,
                        Type = type,

                        // ✅ Element ID
                        ElementA = a.Element.Id,
                        ElementB = b.Element.Id,

                        // ✅ Lưu LinkInstanceId — null nếu từ host
                        LinkInstanceIdA = a.IsFromLink ? a.LinkInstanceId : null,
                        LinkInstanceIdB = b.IsFromLink ? b.LinkInstanceId : null,

                        // ✅ Tên hiển thị kèm [LNK]
                        NameA = $"{a.Element.Category?.Name ?? "?"} [{a.Element.Id.Value}]"
                                + (a.IsFromLink ? " [LNK]" : ""),
                        NameB = $"{b.Element.Category?.Name ?? "?"} [{b.Element.Id.Value}]"
                                + (b.IsFromLink ? " [LNK]" : ""),

                        Location = BoundingBoxHelper.GetIntersectionCenter(bbA, bbB),
                        Overlap = BoundingBoxHelper.GetOverlapZ(bbA, bbB)
                    });
                }
            }
        }
    }

    public class ClashSettings
    {
        public double TolPipeDuct { get; set; } = 50.0;
        public double TolPipeTray { get; set; } = 100.0;
        public double TolDuctBeam { get; set; } = 0.0;
        public double TolTrayBeam { get; set; } = 0.0;
        public bool RunPipeDuct { get; set; } = true;
        public bool RunPipeTray { get; set; } = true;
        public bool RunDuctBeam { get; set; } = true;
        public bool RunTrayBeam { get; set; } = true;
    }
}