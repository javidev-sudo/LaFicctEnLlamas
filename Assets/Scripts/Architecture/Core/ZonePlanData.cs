using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure C# data contract representing a discrete architectural zone / room in a floor plan.
    /// All dimensions are guaranteed snapped to the 10cm discrete BuildingGrid.
    /// </summary>
    public sealed class ZonePlanData
    {
        public string Id { get; }
        public string Title { get; }
        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }
        public bool IsOpenExterior { get; }
        public Func<MaterialLibrary, Material> FloorMaterialSelector { get; }
        public IReadOnlyList<OpeningData> AssociatedOpenings { get; }

        public ZonePlanData(string id, string title, float minX, float maxX, float minZ, float maxZ,
            Func<MaterialLibrary, Material> floorMaterialSelector,
            bool isOpenExterior = false,
            IEnumerable<OpeningData> openings = null)
        {
            Id = id;
            Title = title;
            var (sMinX, sMaxX) = BuildingGrid.SnapInterval(minX, maxX);
            var (sMinZ, sMaxZ) = BuildingGrid.SnapInterval(minZ, maxZ);
            MinX = sMinX;
            MaxX = sMaxX;
            MinZ = sMinZ;
            MaxZ = sMaxZ;
            IsOpenExterior = isOpenExterior;
            FloorMaterialSelector = floorMaterialSelector ?? (m => m.TileFloor);
            AssociatedOpenings = openings != null ? new List<OpeningData>(openings) : new List<OpeningData>();
        }

        public float Width => MaxX - MinX;
        public float Length => MaxZ - MinZ;
        public float CenterX => (MinX + MaxX) * 0.5f;
        public float CenterZ => (MinZ + MaxZ) * 0.5f;
    }
}
