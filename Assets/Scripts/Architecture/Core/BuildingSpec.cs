using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Centralized architectural dimensions, elevation heights, and room identifiers
    /// for Módulo 236 (FICCT - UAGRM, Santa Cruz de la Sierra, Bolivia).
    /// </summary>
    public static class BuildingSpec
    {
        // Primary structural grid (1 Unity unit = 1 meter)
        public const int FloorCount = 5;           // Floors 0 (PB) .. 4 (Labs)
        public const float FloorHeight = 3.7f;
        public const float SlabThickness = 0.24f;
        public const float WallThickness = 0.18f;
        public const float ColumnWidth = 0.40f;

        // X-axis (width, front short facade)
        public const float BuildingWidth = 20.4f;
        public const float HalfWidth = BuildingWidth * 0.5f;         // 10.2m
        public const float OuterWindowPlaneX = 9.45f;                  // Upper floors outer wall
        public const float GroundColonnadeWallX = 7.45f;               // Ground floor recessed wall
        public const float CorridorHalfWidth = 1.70f;                  // 3.4m wide central hallway
        public const float PorticoColumnX = 2.35f;                     // Double-height front pillars
        public const float FinDepth = 0.75f;                           // Side brise-soleil fin depth

        // Z-axis (length, 13 structural bays along long facades)
        public const int BayCount = 13;
        public const float BayLength = 3.8f;
        public const float BuildingLength = BayCount * BayLength;      // 49.4m

        // Functional Z zones
        public const float FrontExtensionZ = 3.8f;                     // Front structural bay extension (-3.8m .. 0.0m) for expanded balcony and auditorium
        public const float FrontZMin = -FrontExtensionZ;              // -3.8m
        public const float BalconyDepthZ = 7.6f;                       // Front bays (-3.8m .. 3.8m = 2 full structural bays)
        public const float CoreStartZ = 3.8f;                          // Bays 1..2 (elevators + main stairs)
        public const float CoreEndZ = 11.4f;
        public const float ClassZoneStartZ = 11.4f;                    // Bays 3..11 (3 rooms per side)
        public const float ClassZoneEndZ = 41.8f;
        public const float RearZoneStartZ = 41.8f;                     // Bays 11..12 (bathrooms + rear stairs)
        public const float RearZoneEndZ = BuildingLength;              // 49.4m

        // Classroom boundaries (3 classrooms/labs per side per floor)
        public static readonly float[] RoomBoundsZ = { 11.4f, 21.6f, 31.8f, 41.8f };

        // Door & corridor detailing
        public const float DoorWidth = 1.15f;
        public const float DoorHeight = 2.25f;
        public const float AlcoveDepth = 0.55f;

        // Elevator core (right side of circulation core, recessed to X = 3.45m, Z = 5.80..11.30m, clear of ClassZoneStartZ = 11.4m)
        public const float ElevatorWallX = 3.45f;
        public const float ElevatorShaftDepth = 2.15f;
        public const float ElevatorDoorWidth = 1.10f;
        public const float ElevatorDoorHeight = 2.20f;
        public static readonly float[] ElevatorCentersZ = { 7.25f, 9.85f };

        // Main & rear stairwells (main stairs on left side aligned with trimmed elevator block Z = 5.80..11.30m)
        public const float MainStairMinX = -7.45f;
        public const float MainStairMaxX = -2.65f;
        public const float MainStairMinZ = 5.80f;
        public const float MainStairMaxZ = 11.30f;

        public const float RearStairMinX = -1.55f;
        public const float RearStairMaxX = 1.55f;
        public const float RearStairMinZ = 43.00f;
        public const float RearStairMaxZ = 48.60f;

        // Exterior frame & roof
        public const float RedFrameWidth = 0.85f;
        public const float RedFrameDepth = 0.90f;
        public const float ParapetTopY = FloorCount * FloorHeight + 1.10f; // 19.6m
        public const float RoofEaveY = FloorCount * FloorHeight + 0.15f;
        public const float RoofPeakY = FloorCount * FloorHeight + 2.05f;

        // Site layout coordinates (X < 0: Plaza side, X > 0: Parking & street side)
        public const float PlazaMinX = -30.0f;
        public const float PlazaMaxX = -10.2f;
        public const float ParkingMinX = 10.2f;
        public const float ParkingMaxX = 26.0f;
        public const float RoadMinX = 26.0f;
        public const float RoadMaxX = 35.0f;

        public static float FloorY(int floor) => floor * FloorHeight;

        public static string GetRoomCode(int floor, bool leftSide, int indexZeroBased)
        {
            // Even rooms (2, 4, 6) on the left; odd rooms (1, 3, 5) on the right; never 10/20/30/40
            int num = leftSide ? (indexZeroBased + 1) * 2 : (indexZeroBased * 2 + 1);
            if (floor == 4)
                return num == 2 ? "236-42" : $"LAB-4{num}";
            return $"236-{floor}{num}";
        }
    }
}
