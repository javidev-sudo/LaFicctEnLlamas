using System;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Discrete 10cm grid system inspired by glb-buildings-skill and ProceduralToolkit.
    /// Eliminates floating-point discrepancies, wall overlaps, and z-fighting
    /// by snapping all coordinates and openings to discrete grid increments.
    /// </summary>
    public static class BuildingGrid
    {
        public const float DefaultGridSize = 0.10f; // 10 cm modular grid

        public static float Snap(float value, float gridSize = DefaultGridSize)
        {
            if (gridSize <= 0f) return value;
            return (float)Math.Round(value / gridSize, MidpointRounding.AwayFromZero) * gridSize;
        }

        public static Vector2 Snap(Vector2 point, float gridSize = DefaultGridSize)
        {
            return new Vector2(Snap(point.x, gridSize), Snap(point.y, gridSize));
        }

        public static Vector3 Snap(Vector3 point, float gridSize = DefaultGridSize)
        {
            return new Vector3(Snap(point.x, gridSize), Snap(point.y, gridSize), Snap(point.z, gridSize));
        }

        public static (float min, float max) SnapInterval(float min, float max, float gridSize = DefaultGridSize)
        {
            float sMin = Snap(min, gridSize);
            float sMax = Snap(max, gridSize);
            if (sMax <= sMin) sMax = sMin + gridSize;
            return (sMin, sMax);
        }

        public static Rect SnapRect(Rect rect, float gridSize = DefaultGridSize)
        {
            float x = Snap(rect.x, gridSize);
            float y = Snap(rect.y, gridSize);
            float w = Math.Max(gridSize, Snap(rect.width, gridSize));
            float h = Math.Max(gridSize, Snap(rect.height, gridSize));
            return new Rect(x, y, w, h);
        }

        public static int CellCount(float start, float end, float gridSize = DefaultGridSize)
        {
            return (int)Math.Round(Math.Abs(end - start) / gridSize);
        }
    }
}
