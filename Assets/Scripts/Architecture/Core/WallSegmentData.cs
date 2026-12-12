using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    public enum WallOrientation
    {
        AlongX, // Wall extends horizontally along X axis at a fixed Z
        AlongZ  // Wall extends depth-wise along Z axis at a fixed X
    }

    /// <summary>
    /// Pure C# data contract representing a structural or partition wall.
    /// Stores discrete grid bounds and openings to eliminate floating-point gaps.
    /// </summary>
    public sealed class WallSegmentData
    {
        public string Name { get; }
        public WallOrientation Orientation { get; }
        public float FixedCoord { get; }
        public float StartCoord { get; }
        public float EndCoord { get; }
        public float Thickness { get; }
        public float Height { get; }
        public IReadOnlyList<OpeningData> Openings { get; }

        public WallSegmentData(string name, WallOrientation orientation, float fixedCoord,
            float startCoord, float endCoord, float thickness, float height,
            IEnumerable<OpeningData> openings = null)
        {
            Name = name;
            Orientation = orientation;
            FixedCoord = BuildingGrid.Snap(fixedCoord);
            var (sMin, sMax) = BuildingGrid.SnapInterval(startCoord, endCoord);
            StartCoord = sMin;
            EndCoord = sMax;
            Thickness = BuildingGrid.Snap(thickness);
            Height = BuildingGrid.Snap(height);
            Openings = openings != null ? new List<OpeningData>(openings) : new List<OpeningData>();
        }

        public float Length => EndCoord - StartCoord;
    }
}
