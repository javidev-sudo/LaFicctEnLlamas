using UnityEngine;

namespace FicctModulo236.Architecture
{
    public enum OpeningType
    {
        StandardDoor,
        DoubleDoor,
        ServiceWindow,
        Archway,
        Passage,
        GlazedPartition
    }

    /// <summary>
    /// Pure C# data contract representing an opening (door, window, arch) within a wall.
    /// </summary>
    public sealed class OpeningData
    {
        public OpeningType Type { get; }
        public float CenterCoord { get; }  // Coordinate along wall axis (X or Z)
        public float Width { get; }
        public float Height { get; }
        public float SillHeight { get; }

        public OpeningData(OpeningType type, float centerCoord, float width, float height, float sillHeight = 0f)
        {
            Type = type;
            CenterCoord = BuildingGrid.Snap(centerCoord);
            Width = BuildingGrid.Snap(width);
            Height = BuildingGrid.Snap(height);
            SillHeight = BuildingGrid.Snap(sillHeight);
        }

        public float MinCoord => CenterCoord - Width * 0.5f;
        public float MaxCoord => CenterCoord + Width * 0.5f;
    }
}
