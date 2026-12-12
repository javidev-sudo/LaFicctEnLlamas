using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure C# data contract representing the complete plan of a floor level.
    /// Entirely decoupled from Unity GameObject instantiations.
    /// </summary>
    public sealed class FloorPlanData
    {
        public int FloorIndex { get; }
        public float ElevationY { get; }
        public float ClearHeight { get; }
        public float WallLimitX { get; }
        public IReadOnlyList<ZonePlanData> Zones { get; }
        public IReadOnlyList<WallSegmentData> Walls { get; }

        public FloorPlanData(int floorIndex, float elevationY, float clearHeight, float wallLimitX,
            IEnumerable<ZonePlanData> zones, IEnumerable<WallSegmentData> walls = null)
        {
            FloorIndex = floorIndex;
            ElevationY = elevationY;
            ClearHeight = clearHeight;
            WallLimitX = BuildingGrid.Snap(wallLimitX);
            Zones = zones != null ? new List<ZonePlanData>(zones) : new List<ZonePlanData>();
            Walls = walls != null ? new List<WallSegmentData>(walls) : new List<WallSegmentData>();
        }

        public ZonePlanData FindZone(string id)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                if (string.Equals(Zones[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return Zones[i];
            }
            return null;
        }
    }
}
