using System;
using Autodesk.Revit.DB;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    /// <summary>
    /// AABB — Axis-Aligned Bounding Box helpers
    /// Revit dùng đơn vị feet nội bộ — MmToFeet để convert
    /// </summary>
    public static class BoundingBoxHelper
    {
        public static double MmToFeet(double mm) => mm / 304.8;

        /// <summary>
        /// Kiểm tra 2 BoundingBox có giao nhau không
        /// tolerance tính bằng feet
        /// </summary>
        public static bool Intersects(BoundingBoxXYZ a, BoundingBoxXYZ b, double toleranceFeet = 0.0)
        {
            if (a == null || b == null) return false;

            XYZ minA = new XYZ(a.Min.X - toleranceFeet,
                               a.Min.Y - toleranceFeet,
                               a.Min.Z - toleranceFeet);
            XYZ maxA = new XYZ(a.Max.X + toleranceFeet,
                               a.Max.Y + toleranceFeet,
                               a.Max.Z + toleranceFeet);
            return minA.X <= b.Max.X && maxA.X >= b.Min.X &&
        minA.Y <= b.Max.Y && maxA.Y >= b.Min.Y &&
        minA.Z <= b.Max.Z && maxA.Z >= b.Min.Z;
        }

        /// <summary>Tính độ xuyên thấu (overlap) theo trục Z — đơn vị feet</summary>
        public static double GetOverlapZ(BoundingBoxXYZ a, BoundingBoxXYZ b)
        {
            double overlapZ = Math.Min(a.Max.Z, b.Max.Z) - Math.Max(a.Min.Z, b.Min.Z);
            return Math.Max(0, overlapZ);
        }

        /// <summary>Tâm của vùng giao nhau</summary>
        public static XYZ GetIntersectionCenter(BoundingBoxXYZ a, BoundingBoxXYZ b)
        {
            double cx = (Math.Max(a.Min.X, b.Min.X) + Math.Min(a.Max.X, b.Max.X)) / 2;
            double cy = (Math.Max(a.Min.Y, b.Min.Y) + Math.Min(a.Max.Y, b.Max.Y)) / 2;
            double cz = (Math.Max(a.Min.Z, b.Min.Z) + Math.Min(a.Max.Z, b.Max.Z)) / 2;
            return new XYZ(cx, cy, cz);
        }
    }
}