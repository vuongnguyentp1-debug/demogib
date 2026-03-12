using Autodesk.Revit.DB;
using System.Collections.Generic;
using System.Linq;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    // ═══════════════════════════════════════════════════
    // MEPCollectionData
    // ═══════════════════════════════════════════════════
    public class MEPCollectionData
    {
        public List<ElementWithTransform> Pipes { get; set; } = new List<ElementWithTransform>();
        public List<ElementWithTransform> Ducts { get; set; } = new List<ElementWithTransform>();
        public List<ElementWithTransform> CableTrays { get; set; } = new List<ElementWithTransform>();
        public List<ElementWithTransform> Beams { get; set; } = new List<ElementWithTransform>();
    }

    // ═══════════════════════════════════════════════════
    // ElementWithTransform
    // ═══════════════════════════════════════════════════
    public class ElementWithTransform
    {
        public Element Element { get; }
        public Transform Transform { get; }
        public ElementId LinkInstanceId { get; }  // ✅ null = host

        public bool IsFromLink => LinkInstanceId != null;

        // Constructor cho HOST element
        public ElementWithTransform(Element element)
        {
            Element = element;
            Transform = Transform.Identity;
            LinkInstanceId = null;
        }

        // Constructor cho LINKED element
        public ElementWithTransform(Element element, Transform transform, ElementId linkInstanceId)
        {
            Element = element;
            Transform = transform;
            LinkInstanceId = linkInstanceId;
        }

        /// <summary>BoundingBox đã convert về host coordinates</summary>
        public BoundingBoxXYZ GetTransformedBoundingBox()
        {
            var bb = Element.get_BoundingBox(null);
            if (bb == null) return null;
            if (Transform.IsIdentity) return bb;
            var corners = new[]
            {
                new XYZ(bb.Min.X, bb.Min.Y, bb.Min.Z),
                new XYZ(bb.Max.X, bb.Min.Y, bb.Min.Z),
                new XYZ(bb.Min.X, bb.Max.Y, bb.Min.Z),
                new XYZ(bb.Max.X, bb.Max.Y, bb.Min.Z),
                new XYZ(bb.Min.X, bb.Min.Y, bb.Max.Z),
                new XYZ(bb.Max.X, bb.Min.Y, bb.Max.Z),
                new XYZ(bb.Min.X, bb.Max.Y, bb.Max.Z),
                new XYZ(bb.Max.X, bb.Max.Y, bb.Max.Z),
            }.Select(p => Transform.OfPoint(p)).ToList();

            return new BoundingBoxXYZ
            {
                Min = new XYZ(corners.Min(p => p.X), corners.Min(p => p.Y), corners.Min(p => p.Z)),
                Max = new XYZ(corners.Max(p => p.X), corners.Max(p => p.Y), corners.Max(p => p.Z))
            };
        }
    }

    // ═══════════════════════════════════════════════════
    // ElementCollector
    // ═══════════════════════════════════════════════════
    public class ElementCollector
    {
        private readonly Document _doc;

        public ElementCollector(Document doc) => _doc = doc;

        public MEPCollectionData CollectAll()
        {
            var data = new MEPCollectionData();

            // 1. Host document
            CollectFromHost(data);

            // 2. Linked documents
            var links = new FilteredElementCollector(_doc)
                .OfClass(typeof(RevitLinkInstance))
                .Cast<RevitLinkInstance>()
                .ToList();

            foreach (var link in links)
            {
                var linkedDoc = link.GetLinkDocument();
                if (linkedDoc == null) continue;
                CollectFromLink(linkedDoc, link.GetTotalTransform(), link.Id, data);
            }

            return data;
        }

        // ── Host: dùng constructor không có linkInstanceId ──
        private void CollectFromHost(MEPCollectionData data)
        {
            data.Pipes.AddRange(CollectHost(BuiltInCategory.OST_PipeCurves));
            data.Ducts.AddRange(CollectHost(BuiltInCategory.OST_DuctCurves));
            data.CableTrays.AddRange(CollectHost(BuiltInCategory.OST_CableTray));
            data.Beams.AddRange(CollectHost(BuiltInCategory.OST_StructuralFraming));
        }

        private List<ElementWithTransform> CollectHost(BuiltInCategory cat)
        {
            return new FilteredElementCollector(_doc)
                .OfCategory(cat)
                .WhereElementIsNotElementType()
                .ToElements()
                .Select(e => new ElementWithTransform(e))  // ✅ host constructor
                .ToList();
        }

        // ── Link: dùng constructor có transform + linkInstanceId ──
        private void CollectFromLink(Document linkedDoc, Transform transform,
                                     ElementId linkInstanceId, MEPCollectionData data)
        {
            data.Pipes.AddRange(CollectLink(linkedDoc, BuiltInCategory.OST_PipeCurves, transform, linkInstanceId));
            data.Ducts.AddRange(CollectLink(linkedDoc, BuiltInCategory.OST_DuctCurves, transform, linkInstanceId));
            data.CableTrays.AddRange(CollectLink(linkedDoc, BuiltInCategory.OST_CableTray, transform, linkInstanceId));
            data.Beams.AddRange(CollectLink(linkedDoc, BuiltInCategory.OST_StructuralFraming, transform, linkInstanceId));
        }

        private List<ElementWithTransform> CollectLink(Document linkedDoc, BuiltInCategory cat,
                                                        Transform transform, ElementId linkInstanceId)
        {
            return new FilteredElementCollector(linkedDoc)
                .OfCategory(cat)
                .WhereElementIsNotElementType()
                .ToElements()
                .Select(e => new ElementWithTransform(e, transform, linkInstanceId))  // ✅ link constructor
                .ToList();
        }
    }
}